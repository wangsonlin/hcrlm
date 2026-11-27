using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
//当前角色控制 wasd  j  k i
public class role : roleator
{
    
    private void OnDrawGizmos()//可视化检测范围
    {
        Vector2 center = transform.position;//中心位置
        
        Vector2 size = new Vector2(w, h);//大小

        float angle = 0;//旋转角度
        Gizmos.color = Color.black;//边跨颜色
        Gizmos.matrix = Matrix4x4.TRS(center,Quaternion.Euler(0,0,angle),Vector3.one);//将属性设置给边框(位置,旋转角度,缩放)
        Gizmos.DrawWireCube(Vector3.zero,size);
    }

    public override void  addAttackEffect() //攻击后续会做多段，远程英雄的使用调用方法都不一样
    {
        Debug.Log("addAttackEffect 被调用！\n" + System.Environment.StackTrace);
        //攻击特效产生方向
        Vector3 spawnpos = transform.position;

        /*本次攻击的击退：方向 + 力大小，按攻击段手动配置，方便后续按段扩展*/
        Vector3 hitforcedir = Vector3.zero;
        float hitforce = 0f;
        switch (attackcount)
        {
            case 1://第一段：不击退
                hitforcedir = Vector3.zero;
                hitforce = 0f;
                break;
            case 2://第二段：顺着角色朝向往前推
                hitforcedir = leftdirection ? Vector3.left : Vector3.right;
                hitforce = 8f;
                Buff stun = Buff.CreateControlTemplate(BuffEndType.TimeLimit, 2f, ControlFlag.Action);
                stun.buffname = "眩晕";
                pendingHitBuffs.Add(stun);
                break;
            case 3://第三段：向上挑飞
                hitforcedir = Vector3.up;
                hitforce = 4f;
                break;
            case 4://第四段：向下砸
                hitforcedir = Vector3.down;
                hitforce = 5f;
                break;
        }

        GameObject effect;
             effect = EffectManager.Instance.effectinstan(attackEffectPrefab,gameObject,spawnpos,leftdirection
                 ,Attack,friend,dir,1+AttackspeedBonus,attackcount
                 ,pendingHitBuffs,hitforcedir,hitforce);//把本次攻击的buff和击退一起交给特效
    }
    public override void addattackjineng1()//技能1产生，伤害设置，目标单位，右方单位，技能1已经写过销毁方法
    {
        print("技能1");
        Vector3 spawnpos = transform.position + new Vector3(leftdirection ? -0.5f : 0.5f, 0, 0);
        /* 技能命中附带数据：buff列表 / 击退方向 / 击退力。后续各技能按自己的效果往里填 */
        List<Buff> jinengHitBuffs = new List<Buff>();
        Vector3 jinengHitForceDir = Vector3.zero;
        float jinengHitForce = 0f;

        GameObject effect = EffectManager.Instance.effectinstan(attackjinengPrefab, gameObject, spawnpos, leftdirection
                 , 50 + 1.5f * Attack, friend, dir, 1 + AttackspeedBonus, attackcount
                 , jinengHitBuffs, jinengHitForceDir, jinengHitForce);//把命中附带数据交给特效
        
    }

    //协程,简单说明需要等待什么时间后继续函数里的代码，由unity后台记录
    Vector3 rolepos;
    bool hasRolePos=false;
    public override void setroleanimspos(int n)//角色技能参数修改,目前只有普工2和普攻3有位移效果;
    {

        List<Vector3> posoffest = new List<Vector3> { new Vector3(6f, 0, 0), new Vector3(0, 3f, 0) };//普工2和普工3的位移
        switch (n)
        {
            case 0: 
                attackpos2(posoffest[n]);break;
            case 1:
                attackpos3(posoffest[n]);break;
            case 2:
                StartGroundSlam();break;//如果是第四段重击
        }
    }
    public void attackpos2(Vector3 posoffest)
    {
        if (roleator.activerole == null)
        {
            return;
        }
        if (hasRolePos == false)
        {
            rolepos = activerole.transform.position;
            hasRolePos = true;
        }
        if (leftdirection==true)posoffest=new Vector3(-6f,0,0) ;
        Vector3 targetPos = transform.position + posoffest;
        StartDash(targetPos, 0.08f/animator.speed);
     
        return;
    }
    public void attackpos3(Vector3 posoffest)
    {
        if (roleator.activerole == null)
        {
            return;
        }
        if (hasRolePos == false)
        {
            rolepos = activerole.transform.position;
            hasRolePos = true;
        }
        Vector3 targetPos = transform.position + posoffest;
        StartDash(targetPos,0.15f/animator.speed);
    }
    public override void Resetroleanimpos()//重置角色动画移动,只有角色使用第二段攻击时才会有hasRolePos==true
    {
        if (hasRolePos == false || roleator.activerole == null)
            return;

        //roleator.activerole.transform.position = rolepos;        
        hasRolePos = false;
        rolepos = Vector3.zero;//重新付空
    }
    public void StartGroundSlam()//计算从空中到落地点的距离和时间规定；让角色动画速度调整，确保攻击落地后，刚好属于动画事件调用攻击特效产生时间
    {
        Vector3 origin = boxCollider.bounds.center;
        Vector2 boxsize = new Vector2(boxCollider.bounds.size.x*0.95f,0.1f);
        LayerMask layer = groundLayer | qingtiLayer;
        RaycastHit2D hit =Physics2D.BoxCast(origin,boxsize,0f,Vector2.down,50f,layer);
        if (hit.collider == null) return;//没有地面
       
        float targetY = origin.y-hit.distance+boxCollider.bounds.extents.y;//起始点y坐标-距离+碰撞体的宽度
        float distance = transform.position.y - targetY;//距离检测
        if (distance <= 0.1f) return;//贴地
        float timetohitframe = 0.25f/animator.speed;//攻击产生时间动画时间(考虑受到攻速影响)
        float slamduration =distance/15f;//15f每秒,计算下落时间
       
        if (slamduration > 0.6f) slamduration = 0.6f;//防止太慢，玩家等待太久
        float targetanimspeed = timetohitframe/slamduration;//同步动画播放速度
         animator.speed = animator.speed*targetanimspeed;
        if (dashCoroutine != null) StopCoroutine(dashCoroutine);//停止原来协程
        dashCoroutine = StartCoroutine(SlamAccelerationRoutine(new Vector3(origin.x, targetY, origin.z), slamduration));

    }
    public void StartDash(Vector3 targetPos, float duration)//攻击2和攻击3的调用
    {
        // 1. 如果已经在冲刺中，防止重复触发叠加速度
        if (isDashing) return;

        Vector3 startPos=transform.position;
        Vector2 dirction=(targetPos-startPos).normalized;//获取起点往目标点的单位移动方向
        float AllDistance = Vector3.Distance(startPos, targetPos);
        LayerMask layer = qingtiLayer | groundLayer;
        Vector2 boxsize =boxCollider.bounds.size;
        RaycastHit2D raycastHit = Physics2D.BoxCast(startPos, boxsize * 0.99f, 0, dirction, AllDistance,layer);
        if(raycastHit.collider!=null)
        {

            float saferdistance =Mathf.Max(0f,raycastHit.distance-0.05f);//留一小段距离
                targetPos = startPos + (Vector3)(dirction * saferdistance);
            
        }
        // 2. 如果之前有没跑完的冲刺协程，先强行停掉
        if (dashCoroutine != null) StopCoroutine(dashCoroutine);

        // 3. 开启新的冲刺协程

        dashCoroutine = StartCoroutine(SmoothDashRoutine(targetPos, duration));
    }

    public System.Collections.IEnumerator SlamAccelerationRoutine(Vector3 target,float duration)//每帧计算角色移动的位置
    {
        isDashing = true;
        Vector3 startPos =transform.position;
        float startsedTime = 0f;//记录当前时间
        try
        {
             while(startsedTime < duration)
         {
             startsedTime += Time.deltaTime;
             float t = startsedTime / duration;//计算当前帧的时间运行进度
             if (t > 1f)t=1f;
             float slamT = t * t * t;//起步慢，后续极快

           rb.MovePosition(Vector3.Lerp(startPos, target, slamT));
             yield return new WaitForFixedUpdate();//等待下一帧执行,防止死循环
         }
        }
        finally
        {
        isDashing = false;
        animator.speed = 1+AttackspeedBonus;
        }
        
        
    }
    private System.Collections.IEnumerator SmoothDashRoutine(Vector3 targetPos, float duration)//在指定时间让当前物体移动到目标点(适合用于)
    {
        isDashing = true;//打开冲刺

        // 记录冲刺起点，以及当前流逝的时间
        Vector3 startPos = transform.position;
        float elapsedTime = 0f;

        // 记录上一帧角色的真实位置，用于后面判断是否撞墙卡住了
        Vector3 lastPos = transform.position;
        try
        {

        
        // 只要时间没到，就一直在循环里跑（大约每帧执行一次）
            while (elapsedTime < duration)
            {
                // 累计当前帧流逝的时间
                elapsedTime += Time.deltaTime;

                // 计算当前进度 t（0 到 1 之间）
                float t = elapsedTime / duration;//当前时间进度
                if (t > 1f) t = 1f;
                // 【手感核心】：把匀速的 t 变成缓入缓出的 S 型曲线（起步柔和，中段快，结尾稳）(看不懂)
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                // 【执行移动】：Vector3.Lerp 根据进度算出这一帧该去哪；
                // rb.MovePosition 将坐标发给物理引擎，物理引擎会在这一物理帧尝试移动，且会自动挡住墙壁。
                rb.MovePosition(Vector3.Lerp(startPos, targetPos, smoothT));//将计算的位移位置给物理引擎看移动

                // 【极其重要】：等待物理帧结算！因为 MovePosition 是请求，必须等物理引擎算完，真实坐标才会改变。
                yield return new WaitForFixedUpdate();

                // ==========================================================
                //撞墙检测机制（只看结果，不看过程）
                // ==========================================================

                // 计算上一帧的位置(lastPos) 和 物理结算后的当前位置(transform.position) 之间的直线距离
                /*对当前位置做处理防止因为物体的离散检测导致位移进墙里*/
                float movedDistance = Vector3.Distance(lastPos, transform.position);
                LayerMask layer = groundLayer | qingtiLayer;
               bool poscheck= Physics2D.OverlapBox(transform.position, new Vector2(boxCollider.bounds.size.x+0.15f, boxCollider.bounds.size.x/2), 0,layer);//位移检测是否有墙体或者台阶阻挡

                if ((movedDistance < 0.01f || poscheck)&& elapsedTime > 0.02f)//当检测到位移失败或者实时检测到墙体时退出
                {
                    Debug.Log("撞到障碍物，冲刺中断！");
                    xdistance = t;
                    rb.position = lastPos;//刚体此时实际位置调整
                    transform.position= lastPos;//刚体视觉位置调整
                    break; // 直接跳出循环，强行终止冲刺
                }

                // 记录这一帧结算后的真实位置，留给下一帧做对比
                lastPos = transform.position;
            }
        }
        finally
        {
         // 无论时间到了正常结束，还是撞墙 break 出来，都要清理状态
        isDashing = false;//关闭冲刺
        }
       
    }
}
