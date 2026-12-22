using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
//一个用于激活物体的按钮代码,关闭按扭,打开按钮,双向开关按钮
public class Setbuttongame : MonoBehaviour
{
    // Start is called before the first frame update
  public  Button button;

   // bool onclick=false;//判断按钮是否打开
   public GameObject Panel;//面板
   public bool ifset=false;//默认指定使用双向开关,当为真的时候为单向按钮
   public bool ifnum;//=ture只用作打开按钮，=flase,只用作关闭按扭
    void Start()
    {
        button = GetComponent<Button>();

        if (button == null)
        {
            print("物体没有装载按钮组件");
            return;
        }
        if(Panel==null)
        {
            print("没有指定物体");
            return;
        }
        colseNavigation();//关闭按钮导航
       
        if (ifset == false)
        {
            button.onClick.AddListener(onClick);
        }
        else if (ifnum)
            {
            button.onClick.AddListener(openClick);
            }
            else
           {
            button.onClick.AddListener(CloseClick);
            }
    }
  public void colseNavigation()//关闭按妞导航,防止出现空格打开按钮的情况
    {
 // 第一步：取出按钮的导航设置（复制一份给 nav）
        Navigation nav = button.navigation;//button.navigation在右侧调用了get方法,将获取的副本给了nav

        // 第二步：修改副本，把模式改成 None（关闭导航）
        nav.mode = Navigation.Mode.None;

        // 第三步：把修改后的副本，重新赋值给按钮
        button.navigation = nav;//button.navigation在左侧调用了set方法，将副本nav赋值给按钮
    }

    void onClick()//双向开关
    {
        
        bool num = Panel.activeInHierarchy;
      //  onclick = true;
        Panel.SetActive(!num);
        
    }
    void openClick()
    {
        bool num = Panel.activeInHierarchy;
        if(num==true)
        {
            print("物体已经激活,请不要重复点击");
            return;
        }

        if(HUDmange.hud!=null)
        HUDmange.hud.manageplane.closeactiveplane();//关闭活动面板
        Panel.SetActive(!num);//打开按钮
        if(HUDmange.hud!=null)
        HUDmange.hud.manageplane.activeplane = Panel;//重新设置活动面板
    }
    void CloseClick()
    {
        bool num = Panel.activeInHierarchy;
        if (num == false)
        {
            print("物体已经关闭,请不要重复点击");
            return;
        }
        Panel.SetActive(!num);//关闭按钮
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
