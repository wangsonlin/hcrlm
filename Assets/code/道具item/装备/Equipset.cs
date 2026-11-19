using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Equipset : MonoBehaviour
{
    // Start is called before the first frame update
    public string equipname;//装备名称,装备基于基本数值提升加成
    public int num;//装备在工厂的编号

    public int Level;//装备等级,6-1,  从高到低道天地玄黄凡
    public int buygold;//售价

    //基础加成
    public float ArmorBreak = 0f;//破甲,攻击时无视部分护甲值
    public float Attack= 0f;//伤害系数
    public float Movespeed =0f;//
    public float MAX_HP = 0f;//
    public float MAX_TP = 0f;//
    public float Defense = 0f;//防御加成
    public float Restorehp=0f;//每秒恢复血量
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
    public float CD;//技能冷却
    public float RestorehpBonus = 0f;//每次恢复血量
    public float RestoretpBonus = 0f;//每次恢复能量
    public float RestoretimeBonus = 0f;//触发触发时间
    public float LS=0f;//吸血
    //
    public void Awake()
    {
        
    }
    
    public virtual void Trait()//虚函数，装备天赋
        {

        }

    // Update is called once per frame
   
}
