using GameNetWork;//共享协议库(Assets/Plugins/Sharecode/GameNetWork.dll)
using System;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class NetworkManager : MonoBehaviour
{
    public static NetworkManager networkManager;

    [Header("服务器地址")]
    public string serverIp = "127.0.0.1";
    public int serverPort = 8888;

    private TcpClient client;
    private NetworkStream stream;

    public int RoomId=-1;/*当前所属房间号*/
    public int EntityId=-1;/*服务器分配的实体号:进游戏成功后由 EnterGameRes 回下来,收到 SyncPos 时靠它认出自己*/

    /* 普通业务包：后台线程收到后入队，等 Update 在主线程消费 */
    private ConcurrentQueue<NetPacket> serverMessages = new ConcurrentQueue<NetPacket>();

    /* 请求-响应配对表：时间同步这类"发出去再等回包"的走这里。
       接收线程收到包时直接把等待者唤醒，不进队列，避免多等一帧。 */
    private ConcurrentDictionary<Opcode, TaskCompletionSource<NetPacket>> pending =
        new ConcurrentDictionary<Opcode, TaskCompletionSource<NetPacket>>();

    private volatile bool isConnected = false;//连接是否还活着
    public bool IsConnected { get { return isConnected; } }

    /// <summary>连接建立时触发（ServerTime 订阅它来启动时间同步）</summary>
    public event Action OnConnected;

    private void Awake()
    {
        if (networkManager == null)
        {
            networkManager = this;
            DontDestroyOnLoad(gameObject);//设置为跨场景物体
        }
        else
        {
            Destroy(gameObject);
        }

        //没手动挂 ServerTime 就自动补一个，省得忘了挂导致时间同步一直不启动
        if (GetComponent<ServerTime>() == null) gameObject.AddComponent<ServerTime>();/*挂上服务器时间脚本*/
    }
    void Start()
    {
        ConnectToServer();//连接到服务器
    }
    async void ConnectToServer()/*打上async标记，允许内部写await*/
    {
        try
        {
            client = new TcpClient();
            client.NoDelay = true;//关掉 Nagle：小包立刻发出去，时间同步测的到达间隔才有意义
            await client.ConnectAsync(serverIp, serverPort);//可等待的联机处理，不影响主线程正常渲染
            stream = client.GetStream();//获取网络数据流
            isConnected = true;
            Debug.Log("客户端已连接到服务器");

            _ = ReceiveLoop();//先把接收循环跑起来，再通知别人连接好了，避免回包没人收

            if (OnConnected != null) OnConnected();/*发现已经订阅,同步服务器时间*/
        }
        catch (System.Exception e)
        {
            Debug.LogError("连接失败: " + e.Message);
        }
    }
    private void Update()
    {
        //把后台线程收到的普通业务包拿到主线程消费：Unity 的 API 只能在主线程碰
        while (serverMessages.TryDequeue(out NetPacket packet))
        {
            Messageclasscheck(packet);
        }
    }

    /* ===== 发送 ===== */
    /// <summary>发送一个包。返回 false 表示没发出去(未连接/异常)</summary>
    private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);/*发送函数处理锁,创建一个许可,最多只能有1个许可可用*/
    public async Task<bool> SendAsync(Opcode opcode, byte[] bytebody)
    {
        NetworkStream s = stream;
        if (s == null || isConnected == false) return false;
       await sendLock.WaitAsync();/*等待空闲*/
        try
        {
            await PacketHelper.SendPacketAsync(s, opcode, bytebody);/*使用打包发送函数*/
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("发送失败: " + e.Message);
            isConnected = false;
            return false;
        }
        finally
        {
            sendLock.Release();/*释放占用锁*/
        }
    }

    /* ===== 请求-响应配对 ===== */
    /// <summary>
    /// 登记"等一下会收到某个响应包"。
    /// 必须**先登记再发包**，否则回包比登记还快时会被当成普通包丢进队列。
    /// </summary>
    public TaskCompletionSource<NetPacket> Expect(Opcode resOpcode)/*登记要等待服务器的任务*/
    {
        TaskCompletionSource<NetPacket> tcs =
            new TaskCompletionSource<NetPacket>(TaskCreationOptions.RunContinuationsAsynchronously);
        /*Task:任务,如果这个任务的答复是在主线程执行返回的,context!=null;如果是在线程池context=null;
         * 一个await 只有一份continuation;await Task时根据Task的context
         * 内联:两个线程,在线程池里有各自排列,假设有a处和线程b。线程a里等待一个答复,线程b里回复了;如果Task的context=null那么
         * TaskCreationOptions.RunContinuationsAsynchronously:当任务被完成时，不内联，将continuation放在空闲线程里执行
         ,且*/
        pending[resOpcode] = tcs;
        return tcs;
    }

    /// <summary>撤销登记，超时或放弃等待时调用</summary>
    public void CancelExpect(Opcode resOpcode, TaskCompletionSource<NetPacket> tcs)/*取消登记*/
    {
        TaskCompletionSource<NetPacket> cur;
        if (pending.TryGetValue(resOpcode, out cur) && cur == tcs)/*获取这个协议的登记信息，且任务是等于登记任务*/
        {
            pending.TryRemove(resOpcode, out _);
        }
    }

    /// <summary>发一个请求并等它的响应，超时返回 null</summary>
    public async Task<NetPacket> RequestAsync(Opcode reqOpcode, Opcode resOpcode, byte[] bytebody, int timeoutMs)/*客户端向服务器发请求
            (发送协议，登记协议(需要等代的协议),协议主体,超时时间)                                                                                                      */
    {
        TaskCompletionSource<NetPacket> tcs = Expect(resOpcode);/*登记来自服务器的答复*/
        try
        {
            if (await SendAsync(reqOpcode, bytebody) == false) return null;/*发送协议,数据主体*/

            Task done = await Task.WhenAny(tcs.Task, Task.Delay(timeoutMs));/*等待任务完成*/
            if (done != tcs.Task) return null;//超时返回null包
            return tcs.Task.Result;
        }
        finally
        {
            CancelExpect(resOpcode, tcs);/*当执行完取消登记*/
        }
    }

    /* ===== 接收循环：只管分发，不碰 Unity API ===== */
    private async Task ReceiveLoop()
    {
        try
        {
            while (client != null && client.Connected)
            {
                NetPacket packet = await PacketHelper.ReceiveNetPacket(stream).ConfigureAwait(false);/*.ConfigureAwait(false)将后续的continuation放在线程池里跑
                 放在主线程异步处理还是会有性能消耗,子线程空着也是空着,接收函数也没有调用API接口,正常使用                                                                                     */
                if (packet == null) break;//已经断开连接

                TaskCompletionSource<NetPacket> tcs;
                if (pending.TryRemove(packet.opcode, out tcs))/*查看当前消息的协议是否是一个被人等待的状态*/
                {
                    tcs.TrySetResult(packet);//有人在等这个响应，直接交出去
                }
                else
                {
                    serverMessages.Enqueue(packet);//普通业务包进队列，等主线程处理
                }
            }
        }
        catch (System.Exception e)
        {
           // Debug.LogWarning("接收循环结束: " + e.Message);
        }
        finally
        {
            isConnected = false;
        }
    }

    void Messageclasscheck(NetPacket packet)/*处理包传输进来的信息,进行具体处理*/
    {
        if (packet == null) return;

        switch (packet.opcode)
        {
            case Opcode.LoginRes:
                Debug.Log("收到登录响应: " + Encoding.UTF8.GetString(packet.Body));
                break;
            case Opcode.SyncPos:
                Debug.Log("收到坐标同步，数据 " + packet.Body.Length + " 字节");
                break;
            case Opcode.SyncHP:
                Debug.Log("收到血量同步，数据 " + packet.Body.Length + " 字节");
                break;
            default:
                Debug.Log("收到暂未处理的包: " + packet.opcode);
                break;
        }
    }
    void OnDestroy()
    {
        if (this == networkManager)
        {
            stream?.Close();
            client?.Close();
            networkManager = null;/*将自身也设置位null*/
        }
    }

}