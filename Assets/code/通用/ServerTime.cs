using System.Collections.Generic;
using System.Threading.Tasks;
using GameNetWork;//共享协议库
using UnityEngine;

/// <summary>
/// 客户端侧的"服务器时间"。
/// <para>连接建立后：先用简单时间访问拿一个初始基准，再做 3 轮复杂精准校准，
/// 之后每 2 秒做一轮校准修正漂移。</para>
/// <para>所有对外的时间都是"服务器从启动到现在的微秒数"，和服务器端的 ServerTimeUs 是同一个量。</para>
/// </summary>
public class ServerTime : MonoBehaviour
{
    public static ServerTime Instance;/**/
    private static readonly byte[] EmptyBody = new byte[0];

    [Header("简单时间访问（拿初始基准）")]
    public int SimpleProbeCount = 5;        //连发几个包
    public int SimpleProbeIntervalMs = 20;  //包间隔
    public int SimpleTimeoutMs = 2000;      //等回包超时

    [Header("复杂时间精准校准")]
    public int InitialRounds = 3;           //初始校准轮数
    public int ProbesPerRound = 5;          //每轮探测次数
    public int ProbeTimeoutMs = 1000;       //单次探测超时
    public int AdjustIntervalMs = 2000;     //稳定之后每隔多久校准一次

    private NetworkManager net;/*记录当前网络管理器*/

    /* ===== 当前服务器时间 =====
       用"基准值 + 之后流逝的本地时长"推出来：
         serverTimeBaseUs 是某个时刻的服务器时间，
         localUsAtBase    是取那个基准时的本地单调时钟。
       这样每次纠正只改基准，不动本地时钟，读起来永远是单调递增的。 */
    private long serverTimeBaseUs;/*客户端接收的服务器基准时间*/
    private long localUsAtBase;

    private long lastMeanIntervalUs;//简单访问测到的相邻包平均间隔，留作观测用
    private bool syncing;/*时间同步锁*/

    public bool IsReady { get; private set; }/*时间同步是否已经完成*/
    public long LastMeanIntervalUs { get { return lastMeanIntervalUs; } }

    /// <summary>当前服务器时间(微秒)。未同步完之前是粗略值</summary>
    public long CurrentServerTimeUs
    {
        get { return serverTimeBaseUs + (MicroClock.NowUs() - localUsAtBase); }
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        net = NetworkManager.networkManager;
        if (net == null)
        {
            Debug.LogError("ServerTime: 场景里没有 NetworkManager");
            return;
        }

        net.OnConnected += OnNetConnected;/*网络服务器的时间同步订阅*/
        if (net.IsConnected) OnNetConnected();//NetworkManager 的 Start 可能比这里早跑完,(为了避免出现时间同步不到为的情况进行同步)
    }

    private void OnDestroy()
    {
        if (net != null) net.OnConnected -= OnNetConnected;/*清除时取消订阅*/
    }

    private void OnNetConnected()/*服务器时间同步*/
    {
        if (syncing) return;/*加锁判断防止在时间同步被多次调用*/
        syncing = true;
        _ = SyncLoop();
    }

    /* ===== 同步主流程 ===== */
    private async Task SyncLoop()/*时间同步:初始先通过简单时间同步协议获取时间，再执行3次精准时间同步,最后每隔2秒进行一次精准时间同步*/
    {
        //1. 简单时间访问：拿初始基准
        if (await SimpleProbeAsync() == false)
        {
            Debug.LogError("服务器时间同步失败：拿不到初始基准");
            syncing = false;
            return;
        }

        //2. 连续 3 轮精准校准
        for (int r = 1; r <= InitialRounds; r++)
        {
            if (net.IsConnected == false) { syncing = false; return; }/*网络连接已断开*/
            await PreciseRoundAsync("初始校准第" + r + "轮");
            await Task.Delay(50);/*每隔50ms*/
        }

        IsReady = true;/*时间同步完成*/
        Debug.Log("服务器时间同步完成，当前服务器时间 = " + CurrentServerTimeUs + "us");

        //3. 之后每 2 秒校准一轮，修正时钟漂移
        while (net.IsConnected)
        {
            await Task.Delay(AdjustIntervalMs);
            if (net.IsConnected == false) break;
            await PreciseRoundAsync("周期校准");
        }

        syncing = false;
    }

    /* ===== 简单时间访问 =====
       连发 5 个包，服务器收满 5 个后回一个包(服务器当前时间 + 相邻包平均间隔)。 */
    private async Task<bool> SimpleProbeAsync()/**/
    {
        TaskCompletionSource<NetPacket> exp = net.Expect(Opcode.TimeSimpleRes);//先登记再发包
        try
        {
            for (int i = 0; i < SimpleProbeCount; i++)/*发送5个包*/
            {
                if (await net.SendAsync(Opcode.TimeSimpleReq, EmptyBody) == false)
                {
                    Debug.LogWarning("简单时间访问：发送失败");
                    return false;
                }
                if (i < SimpleProbeCount - 1) await Task.Delay(SimpleProbeIntervalMs);/*每发送完包后等待20ms再发,第五个包除外*/
            }

            Task done = await Task.WhenAny(exp.Task, Task.Delay(SimpleTimeoutMs));/*Task.WhenAny(A,B)等待最先返回的任务*/
            if (done != exp.Task)
            {
                Debug.LogWarning("简单时间访问：等回包超时");
                return false;
            }

            long serverUs;
            long meanIntervalUs;
            if (TimeSyncCodec.UnpackSimpleRes(exp.Task.Result.Body, out serverUs, out meanIntervalUs) == false)
            {
                Debug.LogWarning("简单时间访问：回包格式不对");
                return false;
            }

            SetBase(serverUs);/*会和服务器有一个网络传输的时间延迟*/
            lastMeanIntervalUs = meanIntervalUs;/*20ms延迟*/
            Debug.Log("简单时间访问成功：基准=" + serverUs + "us 相邻包平均间隔=" + meanIntervalUs + "us");
            return true;
        }
        finally
        {
            net.CancelExpect(Opcode.TimeSimpleRes, exp);
        }
    }

    /* ===== 一轮精准校准 =====
       每轮发 5 次，每次：T1 发 → 服务器 T2 收 / T3 回 → 客户端 T4 收。
       算完剔除 Offset > RTT*2 的离群样本，剩下的取均值加到基准上。 */
    private async Task PreciseRoundAsync(string tag)
    {
        List<TimeProbe> probes = new List<TimeProbe>(ProbesPerRound);

        for (int i = 0; i < ProbesPerRound; i++)
        {
            long t1 = CurrentServerTimeUs;//发包时刻(客户发送端到服务器接收端时间)
            NetPacket res = await net.RequestAsync(Opcode.TimePreciseReq, Opcode.TimePreciseRes,
                                                   TimeSyncCodec.PackPreciseReq(t1), ProbeTimeoutMs);
            long t4 = CurrentServerTimeUs;//收包时刻(服务器发送端到客户接收端)

            if (res == null)/*收包超时*/
            {
                Debug.LogWarning(tag + " 第" + (i + 1) + "次探测超时");
                continue;
            }

            long t2;
            long t3;
            if (TimeSyncCodec.UnpackPreciseRes(res.Body, out t2, out t3) == false) continue;

            probes.Add(TimeProbe.Compute(t1, t2, t3, t4));/*记录时间*/
        }

        if (probes.Count == 0)
        {
            Debug.LogWarning(tag + " 本轮全部失败，跳过");
            return;
        }

        /* 剔除离群：网络抖得厉害的那几次，Offset 会明显大于 RTT 的量级。
           注意这里只剔除正向离群(Offset > RTT*2)，负向的不动，按设计来的。 */
        long rttSum = 0;/*总网络延迟*/
        long keptSum = 0;/*总单向延迟*/
        int keptCount = 0;/*合理的次数*/

        for (int i = 0; i < probes.Count; i++)
        {
            TimeProbe p = probes[i];
            rttSum += p.RttUs;
            if (p.OffsetUs > p.RttUs * 2) continue;
            keptSum += p.OffsetUs;
            keptCount++;
        }
        long meanRttUs = rttSum / probes.Count;

        //全被剔掉说明这一轮环境太差，退回用全部样本，免得白跑一轮
        if (keptCount == 0)
        {
            for (int i = 0; i < probes.Count; i++) keptSum += probes[i].OffsetUs;
            keptCount = probes.Count;
        }

        long offsetUs = keptSum / keptCount;/*平均单向延迟*/
        ApplyOffset(offsetUs);/*服务器当前时间加上平均单向延迟*/

        Debug.Log(tag + "：样本" + probes.Count + " 保留" + keptCount
                  + " 平均RTT=" + meanRttUs + "us 修正=" + offsetUs
                  + "us 当前服务器时间=" + CurrentServerTimeUs + "us");
    }

    /// <summary>把基准挪到当前时刻，本地时钟不动</summary>
    private void SetBase(long serverUs)
    {
        serverTimeBaseUs = serverUs;
        localUsAtBase = MicroClock.NowUs();
    }

    /// <summary>按校准结果修正基准</summary>
    private void ApplyOffset(long offsetUs)
    {
        serverTimeBaseUs += offsetUs;
    }
}