using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface intefaceattack
{
    // Start is called before the first frame update
    //设置攻击的信息：命中附带buff列表 / 击退方向 / 击退力，一并交给特效，由特效在清理旧数据后立即装配
    public void setitem(GameObject owner, float damage, bool leftdriction, LayerMask friend, LayerMask dir, float animspeed, int comboIndex,
        List<Buff> hitBuffs, Vector3 hitForceDir, float hitForce);
}
