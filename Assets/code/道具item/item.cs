using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class item : MonoBehaviour
{
    // Start is called before the first frame update

   [System.NonSerialized] public ItemUID itemUID=null;   // 运行时字段：不参与序列化，避免预制体 override 报 Unsupported type
    public int  UID;//检查是否是商店物品,,默认空物体
    public Image itemimage;
    public string itemclass;//类名
    public string itemname;//检查名字
    public Textcode Gold;
    Button button;
    ItemDefinition equipcode=null;
    public Selectitem selectitem;//商店需要手动创建的拖动,背包活动创建的不用处理

    private void Awake()
    {
        
        itemimage = GetComponent<Image>();
        if (itemimage == null)print("item没有image组件");
       button = GetComponent<Button>();
        button.onClick.AddListener(onclick);
        // itemUID 是运行时字段（不序列化），Awake 时通常为 null，这里只做安全初始化
    }
    private void Start()
    {
        if (UID==-1)//如果标识为商品
        {
           this.itemUID = new ItemUID {itemname=this.itemname,itemclass=this.itemclass,UID=this.UID};
            RefreshEquipcode();//刷新装备代码
            setgold();
        }
        //setgold();
        colseNavigation();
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
    public void onclick()//点击触发
    {
        print("点击了");
        if (selectitem == null)
        {
            print("没有选择框");
            return;
        }
        if (itemUID == null)
        {
            print("这件物品还没有绑定数据(itemUID == null)");
            return;
        }
        //  onclick = true;

        selectitem.transform.position = transform.position;//移动选择框位置
        
        selectitem.selectnum =itemnum();//将自己这个道具,在道具工厂里的下标付给select;
        selectitem.selectobject =gameObject;//把自己这个对象给
        selectitem.itemUID = itemUID;//将自己的身份码给它
    selectitem.itemOnclickfan();//调用物体选中函数
       
    }
    /// <summary>运行时设置物品身份（背包/装备栏刷新时调用），同时刷新装备模板与售价</summary>
    public void SetItemUID(ItemUID uid)
    {
        itemUID = uid;
        RefreshEquipcode();
       // setgold();//显示售价
    }

    void RefreshEquipcode()//刷新物体在装备系统的组件
    {
        equipcode = null;
        if (itemUID == null || string.IsNullOrEmpty(itemUID.itemname)) return;//检查标识是否为null或者空字符串或者空格字符串
        if (EquipmentFactor.equipmentfactor == null) return;//如果装备系统不存在
        equipcode = EquipmentFactor.equipmentfactor.findcodeusename(itemUID.itemname);
    }

    public void setimage(Sprite sprite)
    {
        if (itemimage == null) itemimage = GetComponent<Image>();
        if (itemimage == null) { Debug.LogError("[item] 缺 Image 组件: " + name, this); return; }
        itemimage.sprite = sprite;
    }
    public void selectfan()
    {

    }
    public int itemnum ()//返回物体在装备库系统里的编号
    {
        if (itemUID == null || string.IsNullOrEmpty(itemUID.itemname)) return -1;
        if(itemUID.itemclass=="装备")//是装备
        {
            if(equipcode==null)
            {
                RefreshEquipcode();//刷新装备组件
            }
            int index =equipcode.num;
         
            return index;

        }
        return -1;
    }
    public void clearitem()//清空物体
    {
        if (itemimage != null) itemimage.sprite = null;
        itemUID = null;
        equipcode= null;
     
    }
   public void mydestroy()//被角色丢下,装备到装备栏，销毁,出售
    {
        Destroy(gameObject);
    }
    public void setgold()
    {
        if (Gold != null && equipcode != null)
        {
            Gold.setname("售价:" + equipcode.buygold.ToString());
        }
    }
}
