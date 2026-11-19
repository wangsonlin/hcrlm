using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class rolemode : MonoBehaviour
{
    // Start is called before the first frame update
   
    public string[] rolename;//角色名字
    public  GameObject[] rolemodel;
    public  int numselect;


    public bool activecreat=false;//是否活动创建角色
    //活动选择角色值
    public bool[] rolebool;//确认角色值是否创建//
    public GameObject lastrole;//上一个选择值
    
    bool ifkeydown;//是否按下确认键
    public Textcode textcode;
    void Start()
    {
        if (activecreat == true)
        {
        numselect = 0;
        ifkeydown = false;
        lastrole = creatrole(rolemodel[numselect]);
        textcode.setname(rolename[numselect]);
        }
        else
        {
            numselect = GameData.gamedata.roleselectnum;//获取角色创建后的值
            staticrole(rolemodel[numselect], this.transform.position);
            textcode.setname(rolename[numselect]);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (activecreat == true)
        {
            if (Input.GetKeyDown(KeyCode.A)) { numselect--; ifkeydown = true; }
            else if (Input.GetKeyDown(KeyCode.D)) { numselect++; ifkeydown = true; }

            if (numselect < 0) numselect = 0;
            else if (numselect >= rolemodel.Length) numselect = rolemodel.Length - 1;


            if (ifkeydown)
            {
                Destroy(lastrole);
                lastrole = creatrole(rolemodel[numselect]);
                textcode.setname(rolename[numselect]);
            }

            ifkeydown = false;
        }
    }
    GameObject creatrole(GameObject role)//创建角色模型
    {
        if (role == null) { print("角色值为空");   return null; }
        GameObject effect = Instantiate(role,transform);
        effect.name = role.name;

        return effect;
    }
    void staticrole(GameObject role,Vector3 pos)//创建静态模型,静态模型始终要求保持创建在父元素下
    {
        GameObject effect = Instantiate(role,this.transform);//创建在父类元素里(物体,父节点)
        effect.name = role.name;
        
    }
}
