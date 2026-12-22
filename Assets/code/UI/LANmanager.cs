using GameNetWork;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LANmanager : MonoBehaviour
{
    // Start is called before the first frame update
    public GameObject InputroomPanel;        // 拖：房间号面板
    public TMP_InputField roomIdInput;  // 拖：InputField (TMP)
    public Button openJoinButton;       // 拖：加入房间
    public Button confirmJoinButton;    // 拖：确认加入
    public TMP_Text RoomIDText;            // 可选：提示文字
    public TMP_Text TipText;       //提示文字
    public Button CreateRoom;/*创建房间*/

    public Button ExitRoomButton;/*退出房间*/

    public const int TimeoutMs=1000;
    private void Start()
    {
        InputroomPanel.SetActive(false);

        openJoinButton.onClick.AddListener(OpenPanel);
        confirmJoinButton.onClick.AddListener(ConfirmJoin);

        CreateRoom.onClick.AddListener(OncreateRoom);
        ExitRoomButton.onClick.AddListener(ExitRoom);
        roomIdInput.onValueChanged.AddListener(OnRoomInputChanged);
    }
    private void OnRoomInputChanged(string value)
    {
        print("输入");
        TipText.text = value;
    }
    private async void ExitRoom()
    {
        if (NetworkManager.networkManager == null ||
            NetworkManager.networkManager.IsConnected == false)
        {
            if (TipText != null) TipText.text = "未连接服务器";
            return;
        }

        ExitRoomButton.interactable = false;/*禁用按钮,防止连点*/

        NetPacket res = await NetworkManager.networkManager.RequestAsync(
            Opcode.ExitRoomReq, Opcode.ExitRoomRes, new byte[0], TimeoutMs);

        ExitRoomButton.interactable = true;/*不管结果如何都要恢复*/

        if (res == null)
        {
            if (TipText != null) TipText.text = "退出超时，请重试";
            return;
        }

        byte result = 0;
        if (RoomCodec.UnpackResult(res.Body, out result) == false) return;

        if (result == RoomCodec.ResultOk && NetworkManager.networkManager != null)
        {
            /* 退出成功:服务器已经把角色从房间里摘掉了,本地这两个号一起清掉 */
            NetworkManager.networkManager.RoomId = -1;
            NetworkManager.networkManager.EntityId = -1;
        }

        if (TipText != null)
        {
            if (result == RoomCodec.ResultOk) TipText.text = "已退出房间";
            else TipText.text = "当前不在房间里";
        }
    }
    private async void OncreateRoom()
    {
        if (NetworkManager.networkManager == null ||
            NetworkManager.networkManager.IsConnected == false)
        {
            if (TipText != null) TipText.text = "未连接服务器";
            return;
        }

        CreateRoom.interactable = false;/*禁用按钮,防止连点*/

        NetPacket res = await NetworkManager.networkManager.RequestAsync(
            Opcode.CreatRoomReq, Opcode.CreatRoomRes, new byte[0], TimeoutMs);

        CreateRoom.interactable = true;/*不管结果如何都要恢复*/

        if (res == null)
        {
            if (TipText != null) TipText.text = "创建超时，请重试";
            return;
        }

        byte result = 0;
        int roomId = -1;
        if (RoomCodec.UnpackCreatRoomRes(res.Body, out result, out roomId) == false) return;

        if (result == RoomCodec.ResultOk)
        {
            if (TipText != null) TipText.text = "创建成功，房间号：" + roomId;

            if (RoomIDText != null) RoomIDText.text = "房间号：" + roomId;
            NetworkManager.networkManager.RoomId = roomId;/*记下当前房间号,角色建好后据此决定要不要发 EnterGameReq*/
        }
        else if (result == RoomCodec.ResultAlreadyInRoom)
        {
            if (TipText != null) TipText.text = "已经在房间里了";
        }
        else
        {
            if (TipText != null) TipText.text = "创建失败";
        }
    }
    private void OpenPanel()
    {
        InputroomPanel.SetActive(true);/*打开房间号输入面板*/
        roomIdInput.text = "";
        if (TipText != null) TipText.text = "";
        roomIdInput.ActivateInputField();
    }

    private async void ConfirmJoin()
    {
        string text = roomIdInput.text.Trim();/*记录输入的文字*/

        if (text.Length != 6 || int.TryParse(text, out int roomId) == false)
        {
            if (TipText != null) TipText.text = "请输入6位数字";
            return;
        }

        if (NetworkManager.networkManager == null ||
            NetworkManager.networkManager.IsConnected == false)
        {
            if (TipText != null) TipText.text = "未连接服务器";
            return;
        }

        /*先禁用，防止连点。后面不管成功、失败、超时，都要把它放回来*/
        confirmJoinButton.interactable = false;
        if (TipText != null) TipText.text = "正在加入...";

        byte[] body = RoomCodec.PackEnterRoom(roomId);
        NetPacket res = await NetworkManager.networkManager.RequestAsync(
            Opcode.EnterRoomReq, Opcode.EnterRoomRes, body, TimeoutMs);

        if (res == null)
        {
            /*超时 / 没发出去：解除禁用，让玩家能重试*/
            confirmJoinButton.interactable = true;
            if (TipText != null) TipText.text = "加入超时，请重试";
            return;
        }

        byte result = 0;
        if (RoomCodec.UnpackResult(res.Body, out result) == false)
        {
            confirmJoinButton.interactable = true;
            if (TipText != null) TipText.text = "服务器回包格式错误";
            return;
        }
        OnJoinRoomResult(result, roomId);/*房间结果处理信息*/
    }
    

    public void OnJoinRoomResult(byte result, int roomId)/*等待接收的返回结果*/
    {
        confirmJoinButton.interactable = true;

        if (result == RoomCodec.ResultOk)
        {
            if (RoomIDText != null) RoomIDText.text = "房间号：" + roomId;
            if (NetworkManager.networkManager != null) NetworkManager.networkManager.RoomId = roomId;/*记下当前房间号*/
            InputroomPanel.SetActive(false);/*关闭输入面板*/
            /* 进游戏请求EnterGameReq不在这里发:要等本地角色真的建好,由 roleator.Start 里发 */
        }
        else if (result == RoomCodec.ResultAlreadyInRoom)
        {
            if (TipText != null) TipText.text = "已经在房间里了";
        }
        else if (result == RoomCodec.ResultNoRoom)
        {
            if (TipText != null) TipText.text = "房间不存在";
        }
        else if (result == RoomCodec.ResultFull)
        {
            if (TipText != null) TipText.text = "房间已满";
        }
        else
        {
            if (TipText != null) TipText.text = "加入失败";
        }
    }
}
