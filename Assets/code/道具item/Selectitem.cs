using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Selectitem : MonoBehaviour
{
    // Start is called before the first frame update
    
    [System.NonSerialized] public ItemUID itemUID;   // 运行时字段：不序列化，避免预制体 override 报 Unsupported type
    public int selectnum=-1;//选择的物体在系统里的下标的值
    public GameObject selectobject;
    public GameObject Panel;//介绍面板
    public bool itemuse=false;//物体是否被使用
    public int itemgold;
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        
    }
   public void itemOnclickfan()//物体点击函数
    {
        print("调用了");
        string itemname="";//付空字符串防止c#报错
        string Introduction="";
        string stat="";

        //  onclick = true;
        if(itemUID==null)
        {
            print("没有itemUID");
            return;
        }
        Panel.SetActive(true);
        if (selectnum == -1) return;

         if(itemUID.itemclass=="装备")//获取这个物体的信息(名字，介绍，属性详情)
        {
            ItemDefinition  itemcode= EquipmentFactor.equipmentfactor.equipdatabase.items[selectnum];
            itemname = itemcode.equipname;
            Introduction= itemcode.intro;
            stat=itemcode.statText;
        }
        Overview overviewcode = Panel.GetComponent<Overview>();//获取这个面板的代码
        overviewcode.itemuse.selectitem = this;
        print("selectitem成功赋值");
        overviewcode.setitemDetail(itemname,Introduction,stat);
        
    }
    public void colsePanel()
    {
        Panel.SetActive(false);
    }

    public bool itemusefan()//物体被使用,当点击使用按钮时调用
    {
        if(selectobject==null)
        {
            print("物体不存在,请不要空使用");
            return false;
        }
        if(itemUID==null)
        {
            print("空使用");
            return false;
        }
        if (itemUID.itemclass == "装备")
        {
           bool useresult= roleator.activerole.addEquipmengtstatfan(itemUID);//调用角色添加属性函数,包含增加到装备栏
            if(!useresult)
            {
                Debug.Log("使用失败");
                return false;
            }
           if( roleator.activerole.delpackge(itemUID)==false)print("删除失败");//清除原来背包里的物体,
            destoryselect();//只需要直接清除选中的物品,清除在背包面板的物体
            Panel.SetActive(false);//关闭该显示面板
        }
        return true;
    }
    public bool itembuyfan()//物体被使用,当点击使用按钮时调用,商店物体为UID为-1
    {
        if (selectobject == null)
        {
            print("物体不存在,请不要空使用");
            return false;
        }

        ItemDefinition equipcode = EquipmentFactor.equipmentfactor.findcodeusename(itemUID.itemname);//
        if(equipcode==null)
        {
            print("没有装备代码组件");
            return false;
        }
        if (roleator.activerole.Gold < equipcode.buygold)
        {
            print("金币不足");
            return false;
        }
        if(roleator.activerole.addpackge(itemUID.itemname, itemUID.itemclass,null)==false)//只传名字和类型名,UID付空代表是第一次添加
        {
            return false;
        }
                   ;
       roleator.activerole.Gold -= equipcode.buygold;//减去金币
        HUDmange.hud.manageplane.shopstroeplane.Gold.setname(roleator.activerole.Gold.ToString());
        
        return true;
    }
    public bool itemUnequip()//卸下装备
    {
        if(selectobject==null)
        {
            return false;
        }
        
        if(roleator.activerole.addpackge(itemUID.itemname,itemUID.itemclass,itemUID)==false)//先添加装备，防止空间不足
        {
            print("背包空间已经满了,请卸下一些物品吧");
            return false;
        }
       if(roleator.activerole.delEquipmengtstatfan(itemUID)==false)//删除装备栏属性,包含删除在装备栏的位置
        {
            print("选中物体卸下失败");
            return false;
        }

        print("你已卸下装备:");
        clearselect();
        //清理装备
        return true;
    }
    public void clearselect()//只清除装备栏中的装备的装备图片
    {
        itemUID = null;
        selectnum = -1;//重设下标
        selectobject.GetComponent<item>().clearitem();//调用选中物体清空代码
        Panel.SetActive(false);//关闭该显示面板
    }
    public void destoryselect()//清空选择物体,此格子物品已经全部被用完或已经销毁
    {
        itemUID = null;
        selectnum = -1;//重设下标
        Destroy(selectobject);//删除选中项目
        
    }
}   
