using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class roleanimset : MonoBehaviour
{
    public static Vector3 rolepos;//记录原位置
    // Start is called before the first frame update
    public void setrolepos(int x,int y,int z)
    {
        if(roleator.activerole==null)
        {
            return;
        }
            Vector3 posoffest;
            if (roleator.activerole.leftdirection == true)
            {
                posoffest = new Vector3(-1 * x, y, z);//x轴反
            }
            else posoffest = new Vector3(x, y, z);
        if (rolepos == Vector3.zero)
        {
            rolepos = new Vector3(roleator.activerole.transform.position.x, roleator.activerole.transform.position.y, roleator.activerole.transform.position.z);
        }
        else
        {
            Resetrolepos();
        }
            roleator.activerole.transform.position += posoffest;
        
    }
    public void Resetrolepos()
    {
        if(rolepos!=Vector3.zero)
        {
            roleator.activerole.transform.position = new Vector3(rolepos.x, rolepos.y, rolepos.z);
        }
    }
    public void addeffect()//调用roleator角色方法
    {

    }
}
