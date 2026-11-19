//using Microsoft.Unity.VisualStudio.Editor;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;
//简单填充效果图
public class TP : MonoBehaviour
{
    // Start is called before the first frame update
    public UnityEngine.UI.Image image;
    public float Maxtp=100f;
    public float tp;
   
   
    Textcode textcode;
     public bool front=true;//字显示
    public bool numsort=true; //正向数字输出,从小到大,反向从大到小    技能类反向,能量类正向,默认正向
    void Start()
    {
        image = GetComponent<UnityEngine.UI.Image>();
        textcode = GetComponentInChildren<Textcode>();//找到子物体的Textcode代码组件
        if (textcode)
        {
            tp = Maxtp;
            textcode.setname(tp.ToString("F1"));//将tp取整
        } //role=
    }

    // Update is called once per frame
    void Update()
    {

    }
   public void addfan(float tpnum)//如果是数字从小到大输出,请确保传递的数值是从小到大,且设置numsort=true;不是则反之
      {
        tp = tpnum;
        if (tp < 0) tp = 0;
        else if (tp > Maxtp) tp = Maxtp;
        if (textcode != null)
        {
            float num =tp;
            if (numsort == false)//判断是否是反向数字输出
            {
                num = Maxtp - tp;
                
                 
               
               
            }
            if (front==true)
            {
                textcode.setname(tp.ToString("F1"));//将tp保留一位小数,如果没有子物体
            }
            else
            {
                textcode.setname("");
            }
                image.fillAmount = num / Maxtp;//填充变化
        }
        else
        {
            print("没有子物体,textcode获取失败");
        }
            
    
    }
    public void setcolor(Color c)//设置颜色
    {
        image.color = c;
    }
    public void setimage(Sprite sprite)//改变图像,hud管理器主动调用获取,
    {
        if (image == null)
        {
            print("没有设置iamge组件");
            return;
        }
        if(sprite==null)
        {
            print("头像框是空的");//不返回return ,方便在实际游戏开发过程中确认哪个图片没有加
        }
        image.sprite = sprite;
    }
}
