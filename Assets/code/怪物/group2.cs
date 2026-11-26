using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class group2 : guaitor, interfacedamagehp
{
    // Start is called before the first frame update
   
    
    
    

    // Update is called once per frame


 
    public override bool attackcheck()//检测是否在攻击范围,是在就产生攻击或者子弹(攻击暂时未作)
    {
        //攻击检测框，包含自身
        float boxwidth =2f;
        float boxheifht = sprite.bounds.size.y;
        float sizeoffest = 0f;
        Vector2 centert = new Vector2(transform.position.x, transform.position.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(centert, new Vector2(boxwidth, boxheifht), sizeoffest, dir);
        if (hits.Length == 0) return false;

        
        //产生攻击，设置攻击时间



        return true;

       
    }
    
  
   
    public override void addAttackEffect()//1.6f,0.05f
    {

        //攻击特效产生方向
        Vector3 spawnpos = transform.position + new Vector3(leftdirection ? -1.6f : 1.6f, 0.05f, 0f);
        //实例化特效
        GameObject effect = EffectManager.Instance.effectinstan(attackprefab,gameObject,spawnpos,leftdirection,
            Attack,friend,dir,1,0);// Quaternion.identity:初始旋转状态

        AttackEffect hiteffect = effect == null ? null : effect.GetComponent<AttackEffect>();
        if (hiteffect != null) hiteffect.SetHitBuffList(pendingHitBuffs);//把本次攻击攒下的buff交给特效

        // attackcode.check();//调用攻击特效检测
       
      
    }
    public void changedirection()
    {

    }
      public void delectplant()
    {
        Destroy(gameObject,dietime);//死亡动画播放完后删除自己
    }

    public override void setroleanimspos(int n)
    {


    }
    public override void Resetroleanimpos()//重置角色动画移动
    {

    }

}
