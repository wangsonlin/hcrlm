using System;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using GameNetWork;//共享协议库(Assets/Plugins/Sharecode/GameNetWork.dll)
using UnityEngine;

public class NetworkManager : MonoBehaviour
{
    // Start is called before the first frame update
    public static NetworkManager networkManager;
    private TcpClient client;
    private NetworkStream stream;
    /*ConcurrentQueue和普通队列的区别:避免同一时间同时对内存读写冲突，入队由操作系统分配顺序，出队按先进先出*/
    private ConcurrentQueue<NetPacket> SeverMessage = new ConcurrentQueue<NetPacket>();//服务器消息队列，等 Update 在主线程消费
    private volatile bool isConnected = false;//连接是否还活着，接收循环结束时置回 false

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
    }
    void Start()
    {
        ConnectToServer();//连接到服务器
    }
    async void ConnectToServer()/*打上async标记，允许内部写await*/
    {
        try
        {
            client = new TcpClient();//因为目前在本机测试
            await client.ConnectAsync("127.0.0.1", 8888);//可等待的联机处理，不影响主线程正常渲染
            /*当ConnectAsync成功后会返回一个Task给await,当await接受后就说明已经完成，然后接着往下走*/
            stream = client.GetStream();//获取网络数据流
            isConnected = true;
            Debug.Log("客户端已连接到服务器");
            _ = ReceiveMessage();//接收循环不等待，让它自己一直跑
        }
        catch (System.Exception e)
        {
            Debug.LogError("连接失败: " + e.Message);
        }
    }
    private void Update()
    {
        //把后台线程收到的包拿到主线程消费：Unity 的 API 只能在主线程碰
        while (SeverMessage.TryDequeue(out NetPacket packet))/*循环拿包处理*/
        {
            Messageclasscheck(packet);
        }

        if (Input.GetKeyDown(KeyCode.Space) && isConnected)//测试用：按空格发一个登录请求
        {
            _ = SendMessageToSever(Opcode.LoginReq, Encoding.UTF8.GetBytes("玩家按下空格"));
        }
    }

    async Task SendMessageToSever(Opcode opcode, byte[] bytebody)//异步发送，不阻塞主线程
    {
        if (stream == null || isConnected == false) return;
        try
        {
            await PacketHelper.SendPacketAsync(stream, opcode, bytebody);
            Debug.Log("客户端已发送: " + opcode);
        }
        catch (System.Exception e)
        {
            Debug.LogError("发送失败: " + e.Message);
        }
    }
    async Task ReceiveMessage()//接收信息处理(异步处理)
    {
        try
        {
            while (client != null && client.Connected)
            {
                /*ConfigureAwait(false)：await 之后的代码继续在线程池上跑，不回主线程，
                  所以结果必须走队列交给 Update，不能在这里直接碰 Unity 对象*/
                NetPacket packet = await PacketHelper.ReceiveNetPacket(stream).ConfigureAwait(false);/*调用已经做好的循环接受数据函数*/
                if (packet == null) break;//已经断开连接
                SeverMessage.Enqueue(packet);//进队列，由 Update 检查执行
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("接收循环结束: " + e.Message);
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
        }
       
    }

}