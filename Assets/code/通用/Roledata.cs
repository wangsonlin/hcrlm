
using System;
using System.Collections.Generic;
[System.Serializable]
public class Roledata
{
  
    


   public int PassAllScene;//游戏通关
    public int Scenenum = 0;//通关的场景号
    public int SceneLevel = 0;//场景关卡编号


        public int rolenum;//角色编号
        public int roleLevel;//角色等级
        public int MaxroleLevel;//最大可提升等级
        public int MaxLevelexp;//经验上限,突破上限提升等级
        public int Levelexp ;//经验
        public float posx;//位置x
        public float posy;//位置y
        public float posz;//位置z
        public string laskfriend;//友方图层
        public string laskdir;//敌方图层
        public int Gold;

        public float HP;//血量处理
        public float TP;//能量处理
 
                              //
    public float MAX_HP;//最大生命值
        public float MAX_TP;//最大能量值
        public float Attack;//基本攻击力
        public float Defense;//防御力
    public float moveSpeed = 5f;//移动速度,自行设置
    public float jumpForce = 8f;//跳跃速度,单次触发
    public float ArmorBreak = 0f;//破甲,攻击时无视部分护甲值
    public float Restorehp = 0f;//每秒恢复血量
    public float Restoretp = 0f;//每秒恢复能量
    //系数加成,特殊装备里才有加成
    public float ArmorBreakBonus = 0f;//破除百分比护甲值
    public float AttackBonus = 0f;//伤害系数
    public float AttackspeedBonus = 0f;
    public float MovespeedBonus = 0f;//
    public float MaxhpBonus = 0f;//
    public float MaxtpBonus = 0f;
    public float CritRateBonus = 0f;//暴击
    public float DefenseBonus = 0f;//防御加成
    public float CD = 0f;//技能冷却
    public float RestorehpBonus = 0f;//每次恢复血量
    public float RestoretpBonus = 0f;//每次恢复能量
    public float RestoretimeBonus = 0f;//触发触发时间
    public float LS = 0f;//吸血
    public int CountUID = 20;//装备编号
    public List<ItemUID> packge;
    public List<ItemUID> EquipmentStats;

}
