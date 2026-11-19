using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.UIElements.UxmlAttributeDescription;

public class rolestatsplane : MonoBehaviour
{
    // Start is called before the first frame update
    public Textcode Maxhp;
    public Textcode Maxtp;
    public Textcode Level;
    public Textcode attack;
    public Textcode Defense;
    public Textcode ArmorBreak;//破甲,攻击时无视部分护甲值
    public Textcode Restorehp;//每秒恢复血量
    public Textcode Restoretp;//每秒恢复能量
    public Textcode moveSpeed;//移动速度,自行设置
    public Textcode jumpForce;//跳跃速度,单次触发
    public Textcode AttackspeedBonus;
    public Textcode CD;//技能冷却
    public Textcode LS;//吸血
    public Textcode CritRateBonus;//暴击
    public List<GameObject> equip;//装备组件,
    public Selectitem selectitem;//选择框
    public float newtime;//2秒刷新一次
    public float counttime;
    void Start()
    {
       
    }

    // Update is called once per frame
    private void OnEnable()
    {
        newstats();
    }
    public void newstats()//更新面板属性,角色器调用(目前调用时间:角色新键刷新,角色使用/卸下装备)
    {
        if (roleator.activerole == null) return;//角色已经死亡不在更新
        Maxhp.setname("maxhp:"+roleator.activerole.MAX_HP.ToString("F1"));
        Maxtp.setname("maxtp"+roleator.activerole.MAX_TP.ToString("F1"));
        Level.setname("等级:"+roleator.activerole.Level.ToString());
        attack.setname("攻击力:"+roleator.activerole.Attack.ToString("F1"));
        Defense.setname("防御力:"+roleator.activerole.Defense.ToString("F1"));
        ArmorBreak.setname("破甲值:"+ roleator.activerole.ArmorBreak.ToString("F1"));
        Restorehp.setname("单次回血:" + roleator.activerole.Restorehp.ToString("F1"));
        Restoretp.setname("单次回能:" + roleator.activerole.Restoretp.ToString("F1"));
        moveSpeed.setname("移速:" + roleator.activerole.moveSpeed.ToString("F1"));
        jumpForce.setname("跳跃:" + roleator.activerole.jumpForce.ToString("F1"));
        AttackspeedBonus.setname("功速:"+(100*roleator.activerole.AttackspeedBonus).ToString("F1")+"%");
        CD.setname("冷却:"+(100*roleator.activerole.CD).ToString("F1")+"%");
        LS.setname("吸血:" + (100*roleator.activerole.LS).ToString("F1")+"%");
        CritRateBonus.setname("暴击:"+(100*roleator.activerole.CritRateBonus).ToString("F1")+"%");
        setitem(roleator.activerole.EquipmentStats);//
    }
    public bool setitem(List<ItemUID> EquipmentStats)//实际创建物体可以直接将物体名字给角色装备,再由角色调用此函数,暂时不做全局静态,后续多角色会单例冲突
    {
        int i=0;
        for(;i<6;i++)
        {
            
            GameObject equipObject =equip[i];

            if(equipObject==null)
            {
                print("装备栏位置不够,请重新添加(装备栏问题)");
                return false;
            }
            item itemcode = equipObject.GetComponent<item>();//面板装备栏组件(本质一个null的itemmodel预制体)
            if (itemcode == null)
            {
                print("装备栏里获取不到组件item(装备栏问题)");
                return false;
            }



            
            Sprite sprite = EquipmentFactor.equipmentfactor.FindSprite(EquipmentStats[i].itemname);//通过物体名查找sprite组件

            if (EquipmentStats[i].itemclass == null || EquipmentStats[i].itemname=="")//角色当前装备栏是null
            {
                itemcode.clearitem();//清理物体

                continue;
            }
            else if(sprite==null)//在有角色装备的情况下
            {
                print("(程度:2)该装备在装备库里未添加组件:");
                return false;
            }
            if (itemcode.itemimage == null)//物体没有激活时，变量为null的情况
            {
                itemcode.itemimage = itemcode.GetComponent<Image>();  //自动添加物品的image组件
            }
            itemcode.itemimage.sprite=sprite;
            itemcode.SetItemUID(EquipmentStats[i]);
            itemcode.selectitem = selectitem;//将选中框付给物体方便调用
        }
        return true;
    }
}
