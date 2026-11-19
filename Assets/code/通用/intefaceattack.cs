using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface intefaceattack
{
    // Start is called before the first frame update
    public void setitem(GameObject owner, float damage,bool leftdriction, LayerMask friend, LayerMask dir, float animspeed, int comboIndex);//设置攻击的信息
}
