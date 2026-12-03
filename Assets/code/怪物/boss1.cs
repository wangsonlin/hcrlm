using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class boss1 : guaitor
{
    // Start is called before the first frame update

    public override bool attackcheck()//检测是否在攻击范围,是在就产生攻击或者子弹(攻击暂时未作)
    {
        //攻击检测框，包含自身
        float boxwidth = 2f;
        float boxheifht = GetVisualHeight();
        float sizeoffest = 0f;
        Vector2 centert = new Vector2(transform.position.x, transform.position.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(centert, new Vector2(boxwidth, boxheifht), sizeoffest, dir);
        if (hits.Length == 0) return false;

        return true;
    }
    public override void addAttackEffect()//1.6f,0.05f
    {
        if (attackprefab == null) return;
        //攻击特效产生方向
        Vector3 spawnpos = transform.position + new Vector3(leftdirection ? -1.6f : 1.6f, 0.05f, 0f);
        //实例化特效
        GameObject effect = EffectManager.Instance.effectinstan(attackprefab, gameObject, spawnpos, leftdirection,
            Attack, friend, dir, 1+AttackspeedBonus, combocount
            , pendingHitBuffs, Vector3.zero, 0f);//把本次攻击攒下的buff交给特效(怪物攻击暂不带击退)

        // attackcode.check();//调用攻击特效检测


    }
    public void changedirection()
    {

    }
    public void delectplant()
    {
        Destroy(gameObject, dietime);//死亡动画播放完后删除自己
    }

    public override void setroleanimspos(int n)
    {


    }
    public override void Resetroleanimpos()//重置角色动画移动
    {

    }

}
