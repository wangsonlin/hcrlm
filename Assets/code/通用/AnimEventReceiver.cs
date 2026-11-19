using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimEventReceiver : MonoBehaviour
{
    // Start is called before the first frame update
    public GameObject owner;
    interfacedamagehp interfacedamagehp;//接口调用
    public void Awake()
    {
      
     interfacedamagehp= GetComponentInParent<interfacedamagehp>();

    }
    public void Start()
    {
        if(interfacedamagehp==null)
        {
            interfacedamagehp = GetComponentInParent<interfacedamagehp>();//防止因为子类awake比父类快导致没实列化到
        }
    }
    public  void setroleanimspos(int n)//角色技能参数修改,,
    {
        interfacedamagehp.setroleanimspos(n);
    }
    public  void Resetroleanimpos()//重置角色动画移动,只有角色使用第二段攻击时才会有hasRolePos==true
    {
        interfacedamagehp.Resetroleanimpos();
    }
    public void addAttackEffect()
    {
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
}
