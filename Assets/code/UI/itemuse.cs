using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Windowing.EmbeddedLinux;

public class itemuse : MonoBehaviour
{
    //道具使用按钮
    // Start is called before the first frame update
    Button button;
   public string usefan;//"使用","购买","卸下"
    public Selectitem selectitem;
    private void Awake()
    {
        button = GetComponent<Button>();//获取当前组件
        button.onClick.AddListener(onclick);//点击触发
        colseNavigation();//关闭按钮导航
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
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    void onclick()
    {
        //点击使用

        if (selectitem == null || selectitem.selectnum == -1)//防止空调用
            {
                print("无道具");
                return;
            }
        if (usefan == "使用")
        {
          
            selectitem.itemusefan();//当前选中物体被使用，调用使用函数
        }
        else if(usefan=="购买")
        {
            selectitem.itembuyfan();
        }
        else if(usefan=="卸下")
        {
            selectitem.itemUnequip();
        }
        else
        {
            print("没写点击方法");
        }

    }
}
