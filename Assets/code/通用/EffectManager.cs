using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EffectManager : MonoBehaviour
{
    // Start is called before the first frame update
    public static EffectManager Instance=null;

    public Dictionary<string,List<GameObject>> effectpool=new Dictionary<string,List<GameObject>>();//特效产生的实列

    private void Awake()
    {
        if(Instance==null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public GameObject effectinstan(GameObject prefab,GameObject own
        , Vector3 pos, bool leftdirection, float damage, LayerMask friend, LayerMask dir, float animspeed, int comboIndex
        , List<Buff> hitBuffs, Vector3 hitForceDir, float hitForce)//特效产生处理：把命中附带buff与击退一起交给特效
    {
        GameObject effectitem = effectinstan(prefab,pos);//获取不用调用组件的
        intefaceattack inattack = effectitem.GetComponent<intefaceattack>();
        if (inattack != null)
            inattack.setitem(own, damage, leftdirection, friend, dir, animspeed, comboIndex,
                hitBuffs, hitForceDir, hitForce);//调用组件的
        else print("没有接口setitem");
            return effectitem;
    }
    public GameObject effectinstan(GameObject prefab,Vector3 pos)//(预制体,产生位置,方向)
    {
        string key = prefab.name;
        if (effectpool.ContainsKey(key)==false)//如果找不到这个key值，说明第一次使用
        {
            effectpool[key] =new List<GameObject>();//新键变量池;内存里新建了一个名为key值的list<gameobject>变量
        }
        GameObject effectitem=null;
        
        foreach(var effect in effectpool[key])
        {
             if(effect!=null&&effect.activeSelf==false)
            {
                effectitem = effect;
                break;
            }
        }
        if(effectitem==null)
        {
            effectitem = Instantiate(prefab, pos,Quaternion.identity);
         
            effectpool[key].Add(effectitem);//记录这个新建的
            print("新建了一个物体对象池"+key);
        }
        effectitem.SetActive(true);//激活物体状态
        effectitem.transform.position = pos;//设置位置

        return effectitem;
    }
    public void closeEffectpool()
    {
        foreach(var effectnum in effectpool.Values)
        {
            foreach(GameObject effect in effectnum)
            {
                Destroy(effect);
            }
        }
        effectpool.Clear();//清空索引
    }
    private void OnDestroy()
    {
        if(Instance!=null&&Instance==this)
        Instance = null;

    }
    public void wheather()//天气效果
    {

    }
}
