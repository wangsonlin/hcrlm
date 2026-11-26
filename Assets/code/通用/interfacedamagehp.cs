using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public  interface  interfacedamagehp
{
    // Start is called before the first frame update


    float TakeDamage(float damage,float ArmorBreak, GameObject attacker);//造成伤害值,破甲值,造成伤害的物体
    float DamageLS(float finalDamage);//在被攻击者的接口TakeDamage函数里 调用 主动攻击者的接口DamgeLs函数
    void addLevelexp(int num,int Level);//造成者的经验增加
    void addgold(int gold);//造成者金币增加
    float findArmorBreak();//破甲查找
    void ResetAttack();//重置攻击
    void setroleanimspos(int n);//位置偏移
    void Resetroleanimpos();//清空位置偏移
    void addAttackEffect();//攻击产生
    //效果函数,(基础:速度调整(减速,加速),持续(恢复，掉值),霸体控制,)(进阶:灼烧，寒冰)
    void addbuff(Buff newbuff);//减速
    void Knockback(Vector3 direction, float force);//击退：先清掉目标自身速度，再按方向施加力速度

}
