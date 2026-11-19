using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoleFactory : MonoBehaviour
{
    // Start is called before the first frame update
    public static RoleFactory rolefactory;//代码引用
   public  GameObject[] rolePrefabs;
    int countrole;
    public  void Awake()
    {
        if (rolefactory == null) rolefactory = this;//这个场景第一次加载，rolefactory为空
        else//
        {

            Destroy(gameObject);//延迟到帧末持行
        }
          
    }
    private void OnDestroy()
    {
        if (ReferenceEquals(rolefactory, this))//判断静态实例与当前实例是否相同,防止自身多创建后,销毁了原来 
            rolefactory = null;
    }
    void Start()
    {
        if(roleator.activerole!=null)//角色可能出现回到休息房，不需要创建角色
        {
            return;
        }
        if (GameData.gamedata.getdata == false)//
        {
            if (GameData.gamedata.roleselectnum < 0)
                print("无角色");
            else creatrole(GameData.gamedata.roleselectnum, new Vector3(0,0,0),"group1", "group2");//调用默认存档

        }
        else CreatHostoryRole();//使用历史存档
    }
    public bool CreatHostoryRole()//创建存档数据英雄
    {
        Roledata data = GameData.gamedata.readroledata();
        if (data == null)
        {
            print("不存在角色数据");
            return false;
        }
        GameObject role = Instantiate(rolePrefabs[data.rolenum],new Vector3(0,0,0),Quaternion.identity);//默认不旋转,因为是从复活房创建直接默认0,0,0
        role.name = rolePrefabs[data.rolenum].name;
        print("读取时friend:" + data.laskfriend);
        role.layer = LayerMask.NameToLayer(data.laskfriend);//设置所属图层,字符串
        print("角色layer:"+role.layer);
        roleator rolecode = role.GetComponent<roleator>();//获取代码里的组件
        rolecode.PassAllScene = data.PassAllScene;
        rolecode.Scenenum = data.Scenenum;//记录角色当前地图
        rolecode.SceneLevel = data.SceneLevel;//记录角色当前关卡数

        rolecode.rolenum = data.rolenum;//角色编号
        rolecode.Level = data.roleLevel;//设置等级
        rolecode.MaxLevel = data.MaxroleLevel;//最大角色等级
        rolecode.Levelexp = data.Levelexp;
        rolecode.MaxLevelexp = data.MaxLevelexp;
        // rolecode.MAX_HP *= data.roleLevel;//
        // rolecode.MAX_TP *= data.roleLevel;//

        
        rolecode.Gold = data.Gold;//金币

       //属性
        rolecode.HP = data.HP;
        rolecode.TP = data.TP;
        rolecode.ActualMAX_HP = data.MAX_HP;
        rolecode.ActualMAX_TP = data.MAX_TP;
        rolecode.ActualAttack = data.Attack;
        rolecode.ActualDefense = data.Defense;
       rolecode.ActualmoveSpeed = data.moveSpeed;//移动速度,自行设置
        rolecode.ActualjumpForce = data.jumpForce; ;//跳跃速度,单次触发
    rolecode.ActualArmorBreak = data.ArmorBreak;
        rolecode.ActualRestorehp = data.Restorehp;
        rolecode.ActualRestoretp = data.Restoretp;

        rolecode.ArmorBreakBonus = data.ArmorBreakBonus;
        rolecode.AttackBonus = data.AttackBonus;
        rolecode.AttackspeedBonus = data.AttackspeedBonus;
        rolecode.MovespeedBonus = data.MovespeedBonus;
        rolecode.MaxhpBonus = data.MaxhpBonus;
        rolecode.MaxtpBonus = data.MaxtpBonus;
        rolecode.CritRateBonus = data.CritRateBonus;
        rolecode.DefenseBonus = data.DefenseBonus;
        rolecode.CD = data.CD;
        rolecode.RestorehpBonus = data.RestorehpBonus;
        rolecode.RestoretpBonus = data.RestoretpBonus;
        rolecode.RestoretimeBonus = data.RestoretimeBonus;
        rolecode.LS = data.LS;

        roleator.activerole.CountUID = data.CountUID;
        rolecode.packge = data.packge;
        rolecode.EquipmentStats = data.EquipmentStats;
        print("datahp:"+rolecode.HP);
        rolecode.friend = LayerMask.GetMask(data.laskfriend);
        rolecode.dir = LayerMask.GetMask(data.laskdir);

        print("存档英雄创建成功");
        return true;
    }
    public int creatrole(int rolenum,Vector3 pos,string friend,string dir)
    {
        if (rolenum < 0 || rolenum >= rolePrefabs.Length)
        {
            print("角色值未正常");
            return 0;
        }
        if (rolePrefabs[rolenum]==null)
        {
            print("英雄预制体丢失");
            return 0;
        }
        GameObject role = Instantiate(rolePrefabs[rolenum], pos, Quaternion.identity);//(预制体,位置，不旋转)
      
        role.name = rolePrefabs[rolenum].name;
        //图层设置
        role.layer = LayerMask.NameToLayer(friend);
        print("角色layer:" + role.layer);
        roleator rolecode = role.GetComponent<roleator>();
        rolecode.rolenum = rolenum;//角色编号
        rolecode.friend = LayerMask.GetMask(friend);
        rolecode.dir = LayerMask.GetMask(dir);
        
        setrolestats(role.GetComponent<roleator>());//设置角色参数
        countrole++;//测试创建的角色数量
        print("创建角色:" + countrole);
        return 1;
    }
    public  void setrolestats(roleator role)
    {

    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
