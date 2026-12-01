using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimEventReceiver : MonoBehaviour
{
    // Start is called before the first frame update
    public GameObject owner;
    interfacedamagehp interfacedamagehp;//接口调用
    AnimController controller;//统一动画控制器，有它就走统一事件入口
    public void Awake()
    {
      
     interfacedamagehp= GetComponentInParent<interfacedamagehp>();
     controller = GetComponentInParent<AnimController>();

    }
    public void Start()
    {
        if(interfacedamagehp==null)
        {
            interfacedamagehp = GetComponentInParent<interfacedamagehp>();//防止因为子类awake比父类快导致没实列化到
        }
        if(controller==null)
        {
            controller = GetComponentInParent<AnimController>();
        }
    }
    public void SetController(AnimController c)//由 AnimController.AddAnimListener 调用
    {
        controller = c;
    }
    public void setroleanimspos(int n)//角色技能参数修改,,
    {
        if (controller != null) { controller.DispatchAnimEvent(AnimEventNames.RoleAnimPos, n); return; }
        interfacedamagehp.setroleanimspos(n);//此句执行代表controller为null
    }
    public void Resetroleanimpos()//重置角色动画移动,只有角色使用第二段攻击时才会有hasRolePos==true
    {
        if (controller != null) { controller.DispatchAnimEvent(AnimEventNames.RoleAnimPosReset); return; }
        interfacedamagehp.Resetroleanimpos();
    }
    public void addAttackEffect()
    {
        if (controller != null) { controller.DispatchAnimEvent(AnimEventNames.AttackEffect); return; }
        interfacedamagehp.addAttackEffect();
    }
    public void Resetattack()
    {
        if (owner != null)
        {
            interfacedamagehp interfaceowner = owner.GetComponent<interfacedamagehp>();
            if (interfaceowner != null)
            {
                interfaceowner.ResetAttack();//重新设置攻击状态
            }
        }
    }
    /* 直接按事件名触发：clip 上写 OnAnimEvent("attackeffect") 即可，不用再一个事件一个函数 */
    public void OnAnimEvent(string evtName)
    {
        if (controller != null) controller.DispatchAnimEvent(evtName);
    }
}