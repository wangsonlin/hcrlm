using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Net;
using System.Text;
using System.Net.Sockets;
using System.Threading.Tasks;
using System;
using Unity.VisualScripting;//异步处理(子线程)

public class NetworkManager : MonoBehaviour
{
    // Start is called before the first frame update
    public static NetworkManager networkManager;
    private TcpClient client;
    private NetworkStream stream;
    private byte[] bytes=new byte[1024];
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
            await client.ConnectAsync("127.0.0.1",8888);//一个可等待的联机处理，不影响主线程正常渲染,在等待期间让出控制权
            /*当ConnectAsync成功后会返回一个Task给await,当await接受后就说明已经完成，然后接着往下走*/
            stream = client.GetStream();//获取网络数据流
            Debug.Log("客户端已连接到服务器");
           _= Task.Run(ReceiveMessage);//接收信息放在后续处理
        }
        catch(System.Exception e)
        {
            Debug.LogError("连接失败: " + e.Message);
        }
    }
    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.Space))
        {
            SendMessageToSever();//按下空格传送消息给服务器
        }
    }
    void SendMessageToSever()
    {
        if (stream == null) return;
        byte[] Replymessage =Encoding.UTF8.GetBytes("玩家按下空格");
        stream.Write(Replymessage, 0, Replymessage.Length);
        Debug.Log("客户端:发送消息");
    }
    void ReceiveMessage()//接收信息处理
    {
        while(client!=null&&client.Connected)
        {
            try
            {
                int bytecount = stream.Read(bytes,0,bytes.Length);
                if (bytecount == 0) break;//已经断开连接

                string message =Encoding.UTF8.GetString(bytes,0,bytecount);
               // Debug.Log("【客户端】收到服务器回复: " + message);
            }
            catch
            {
              //  Debug.Log("接收出错");break;
            }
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
