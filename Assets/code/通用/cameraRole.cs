using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
//using UnityEngine.Windows;

public class cameraRole : MonoBehaviour
{
    // Start is called before the first frame update
    public static cameraRole rolecamera;
    public float cameraw;//宽
    public float camerah;//高
    public Transform target;
    public Vector3 careamoffset = new Vector3(0, 0, -10); // 摄像机偏移量
    public float smoothSpeed = 3f;  // 跟随平滑度（数值越大，跟随越快）
    public float Min_x=0f;//最小x轴坐标
    public float Min_y=0f;//最小y轴坐标
    public float Max_x=19f;//最大可移动坐标x
    public float Max_Y=10f;//最大可移动坐标y
    public float X;
    public float Y;
    public GameObject bg;//远景，几乎不动；始终跟着物体
    public GameObject  bgcenter;//中景物体
    RectTransform rt;
    public float bgCentermovesizex;//记录中景下的最大可移动x距离
    public float bgCentermovesizey;//记录中景下的最大可移动y距离

    private Vector3 bgStartPos;
    Camera cam;
    private float camStartX;
    private float camStartY;
    private void Awake()
    {
        if (rolecamera == null) rolecamera = this;
        else
        {
            Destroy(rolecamera);
        }
    }
    void Start()
    {
        cam = GetComponent<Camera>();
        if(roleator.activerole!=null)//场景每次切换后重新，
        settarget(roleator.activerole.transform);
         
        
        
    }
    void startbgcenterpos()
    {
        Vector3 centercamera=new Vector3((Max_x+Min_x)/2,(Max_Y+Min_y)/2,0);//计算相机的可移动坐标的中点,z轴不考虑
        Vector3 offset=centercamera-transform.position;//中点减去当前相机的点位,得到一个偏移值(起始点向中点方向)
        print("相机初始位置为(x,y):"+(transform.position.x)+","+transform.position.y);
        float xnum = (Max_x - Min_x) > 0.001f ? offset.x / (Max_x - Min_x) : 0f;
        float ynum = (Max_Y - Min_y) > 0.001f ? offset.y / (Max_Y - Min_y) : 0f;

        //初始化中景物体中心位置
        Vector3 bgcenteroffest = new Vector3(xnum* bgCentermovesizex,ynum* bgCentermovesizey, 0);//记录相对中景的偏移量并*-1
        bgcenter.transform.position =  new Vector3(transform.position.x,transform.position.y,bgcenter.transform.position.z)+ bgcenteroffest;//相机位置加上偏差
    }
    void OnDestroy()
    {
        // 记得在销毁时取消注册，防止内存泄漏
        rolecamera = null;//删除时设为空
    }
    // Update is called once per frame
    void Update()
    {
        
    }
    private void LateUpdate()//在一个很小的时间内调用
    {
        if (target == null) return; // 如果没有绑定目标，不执行
        // 更新摄像机位置
        // 1. 算出摄像机想要去的位置（目标位置 + 偏移量）
        Vector3 targetPos = target.position + careamoffset;//角色位置
        float clampedX = Mathf.Clamp(targetPos.x, Min_x, Max_x);//记录实际上可移动的距离
        float clampedY = Mathf.Clamp(targetPos.y, Min_y, Max_Y);
        Vector3 finalPos = new Vector3(clampedX, clampedY, targetPos.z);//目标位置
        // 4. 平滑移动过去
        transform.position = Vector3.Lerp(transform.position, finalPos, smoothSpeed * Time.deltaTime);
        if (bg != null)
        {
            bg.transform.position = new Vector3(transform.position.x, transform.position.y, bg.transform.position.z);

        }//世界背景跟随
        if (bgcenter != null)
        {

            Vector3 offest = new Vector3(transform.position.x - camStartX, transform.position.y - camStartY,0);//计算位移值

            // 【修改】：如果场景长度/高度被误设为0，直接用0兜底，防止游戏崩溃
            float xnum = (Max_x - Min_x) > 0.001f ? offest.x / (Max_x - Min_x) : 0f;
            float ynum = (Max_Y - Min_y) > 0.001f ? offest.y / (Max_Y - Min_y) : 0f;

            Vector3 bgoffest = new Vector3(-1*xnum*bgCentermovesizex,-1*ynum*bgCentermovesizey);//计算相对比例下中景接下的位移,因为是中景移动所以要进行相反位移
            Vector3 bgTargetPos = bgStartPos  + bgoffest+offest;

            // 让中景移动到固定的目标位置
            bgcenter.transform.position = bgTargetPos;
        }
    }
  
    public void settarget(Transform target)
    {
        this.target = target;
        Vector3 targetPos = target.position + careamoffset;
        float clampedX = Mathf.Clamp(targetPos.x, Min_x, Max_x);
        float clampedY = Mathf.Clamp(targetPos.y, Min_y, Max_Y);
        transform.position = new Vector3(clampedX, clampedY, targetPos.z);
        camStartX = transform.position.x;//记录开始位置
        camStartY = transform.position.y;

        if (cam != null)
        {
            // 实时获取摄像机的真实视野宽高
            // 1. 找出屏幕左下角在世界里的真实坐标
            Vector3 bottomLeft = cam.ViewportToWorldPoint(new Vector3(0, 0, 10f));

            // 2. 找出屏幕右上角在世界里的真实坐标
            Vector3 topRight = cam.ViewportToWorldPoint(new Vector3(1, 1, 10f));
            cameraw = topRight.x - bottomLeft.x;
            camerah = topRight.y - bottomLeft.y;
        }
        // 【核心】：记录相机和背景在开局时的绝对起点坐标
        if (bgcenter != null)
        {
            rt = bgcenter.GetComponent<RectTransform>();

            // 局部变量：计算原始的物理距离
            float physicsMoveX = rt.rect.width * rt.lossyScale.x - cameraw;
            float physicsMoveY = rt.rect.height * rt.lossyScale.y - camerah;

            // 将距离限制在 0 到 相机总行程 之间，彻底杜绝反向
            bgCentermovesizex = Mathf.Clamp(physicsMoveX, 0f, Max_x - Min_x);
            bgCentermovesizey = Mathf.Clamp(physicsMoveY, 0f, Max_Y - Min_y);
            print("中景可movex:" + bgCentermovesizex + "中景可移动movey" + bgCentermovesizey);
            startbgcenterpos();//初始化中景物体坐标
            bgStartPos = bgcenter.transform.position;//记录初始坐标
        }
    }
    
}
