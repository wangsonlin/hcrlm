using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class GameData : MonoBehaviour
{
    // Start is called before the first frame update
    public static GameData gamedata;//如果可以最好在物体被删除时，清空静态变量
    public int roleselectnum = 0;
    public GameObject nextLevelobject;
    public bool getdata;//是否获取历史英雄数据进入游戏
    public string CreatScene = "GameScene";//角色复活房间
    public string CurrectScenename = "Selectrole";//当前场景名
    public string NextScenename;//下一场景
    public int Scenenum = -1;//场景索引,锁定
    public int SceneLevel = -1;//场景关卡
    public int guaitorsnum=0;//记录怪物的数量,当前场景
    public LevelSceneData LevelsceneData;//场景数据
    private string DataFolder => Path.Combine(Application.persistentDataPath, "data");//// Application.persistentDataPath跨平台存档根目录在系统,数据文件夹
    private string RoleFilePath => Path.Combine(DataFolder, "role.json");//角色文件
    private void Awake()
    {
        if (gamedata == null)
        {
            gamedata = this;
            roleselectnum = 0;
            getdata = false;
            DontDestroyOnLoad(gameObject);  // ← 让整个物体跨场景保留,游戏数据物体是跨场景保存,在整个游戏运行周期存活
        }
        else
        {
            Destroy(gameObject);//代表这个物体已经在场景里存在是一个跨场景保存物体,删除新的物体
        }
        Debug.Log("游戏数据存档路径(前提是你已经创建)：" + DataFolder);
    }
    private void OnDestroy()
    {
//当自己是全局单例时，删除自己时,也要对静态变量进行付空防止空掉用。如果自己不是全局单例，代表此时自己是多余的，只删自己
        if (ReferenceEquals(gamedata, this))
            gamedata = null;
    }
    public void saveroledata(Roledata data)//保存角色数据文件
    {
        if (!Directory.Exists(DataFolder))//如果文件夹不存在，创造文件夹
        {
            Directory.CreateDirectory(DataFolder);
        }
        string json = JsonUtility.ToJson(data, true);//将数据data文件转成json字符串形式
        File.WriteAllText(RoleFilePath, json);

        print("数据已经存储");
    }
    public Roledata readroledata()//获取角色数据文件
    {
        if (!File.Exists(RoleFilePath))
        {
            print("文件读取失败");
            return null;

        }
        string json = File.ReadAllText(RoleFilePath);
        Roledata data = JsonUtility.FromJson<Roledata>(json);
        print("文件已经读取");
        return data;

    }

    void Start()
    {

    }
    void Roledatasave()
    {
        if (roleator.activerole == null)
        {
            print("角色不存在");
            return;
        }

        Roledata data = new Roledata();
        data.PassAllScene = roleator.activerole.PassAllScene;
        data.rolenum = roleator.activerole.rolenum;
        data.roleLevel = roleator.activerole.Level;
        data.MaxroleLevel = roleator.activerole.MaxLevel;
        data.Levelexp = roleator.activerole.Levelexp;
        data.MaxLevelexp = roleator.activerole.MaxLevelexp;
        int friendIndex = (int)Mathf.Log(roleator.activerole.friend.value, 2);
        data.laskfriend = LayerMask.LayerToName(friendIndex);
        print("存储时friend:" + data.laskfriend);
        int dirIndex = (int)Mathf.Log(roleator.activerole.dir.value, 2);
        data.laskdir = LayerMask.LayerToName(dirIndex);
        data.posx = roleator.activerole.transform.position.x;
        data.posy = roleator.activerole.transform.position.y;
        data.posz = roleator.activerole.transform.position.z;
        data.Gold = roleator.activerole.Gold;//金币
        data.HP = roleator.activerole.HP;
        data.TP = roleator.activerole.TP;
        data.MAX_HP = roleator.activerole.ActualMAX_HP;
        data.MAX_TP = roleator.activerole.ActualMAX_TP;
        data.Attack = roleator.activerole.ActualAttack;
        data.Defense = roleator.activerole.ActualDefense;
        data.moveSpeed = roleator.activerole.ActualmoveSpeed;//移动速度,自行设置
        data.jumpForce = roleator.activerole.ActualmoveSpeed;//跳跃速度,单次触发
        data.ArmorBreak = roleator.activerole.ArmorBreak;
        data.Restorehp = roleator.activerole.ActualRestorehp;
        data.Restoretp = roleator.activerole.ActualRestoretp;

        data.ArmorBreakBonus = roleator.activerole.ArmorBreakBonus;
        data.AttackBonus = roleator.activerole.AttackBonus;
        data.AttackspeedBonus = roleator.activerole.AttackspeedBonus;
        data.MovespeedBonus = roleator.activerole.MovespeedBonus;
        data.MaxhpBonus = roleator.activerole.MaxhpBonus;
        data.MaxtpBonus = roleator.activerole.MaxtpBonus;
        data.CritRateBonus = roleator.activerole.CritRateBonus;
        data.DefenseBonus = roleator.activerole.DefenseBonus;
        data.CD = roleator.activerole.CD;
        data.RestorehpBonus = roleator.activerole.RestorehpBonus;
        data.RestoretpBonus = roleator.activerole.RestoretpBonus;
        data.RestoretimeBonus = roleator.activerole.RestoretimeBonus;
        data.LS = roleator.activerole.LS;
        data.CountUID = roleator.activerole.CountUID;
        data.packge = roleator.activerole.packge;
        data.EquipmentStats = roleator.activerole.EquipmentStats;//将角色已经有的装备进行读取
        data.Scenenum = roleator.activerole.Scenenum;
        data.SceneLevel = roleator.activerole.SceneLevel;
        saveroledata(data);
    }
    public void CreatSceneLevel()//角色激活后调用场景切换
    {
        CurrectScenename = CreatScene;//当前场景为复活房
        Scenenum = roleator.activerole.Scenenum;
        SceneLevel = roleator.activerole.SceneLevel;
        NextScenename = LevelsceneData.scenesets[Scenenum].Scenename;
    }
    public void NextLevel()
    {
        if (CurrectScenename != CreatScene && SceneLevel >= 0)
            SceneLevel++;//关卡索引+1
        if (CurrectScenename == CreatScene)//当目前场景是复活房时
        {
            
            StartCoroutine(LoadLevelAsync(NextScenename));//下一关
        }
        else {
            //
            if (SceneLevel >= LevelsceneData.scenesets[Scenenum].levelsets.Count)//当关卡索引通过最后一关时
            {
                Scenenum++;//场景索引+1
                SceneLevel = 0;//关卡归零
                if (Scenenum >= LevelsceneData.scenesets.Count)//通过所有关卡
                {
                    Scenenum = 1;//场景重新指向场景1

                    print("成就:世界黎明之时");
                    roleator.activerole.PassAllScene++;//游戏完成次数
                    roleator.activerole.transform.position=new Vector3(0,0,0);
                    //可以播放部分动画

                }
                roleator.activerole.Scenenum = Scenenum;//记录场景索引
                NextScenename = LevelsceneData.scenesets[Scenenum].Scenename;//记录当前场景通关后,下一次要进入敌人关卡
                
                StartCoroutine(LoadLevelAsync(CreatScene));//回到复活房
            }
            else //不切换场景，刷新怪物
            {
                
                clearScene();
                CreatEnemy();
              
            }
           
        }
        print("当前关卡:"+SceneLevel+",场景:"+CurrectScenename);
        nextLevelobject.SetActive(false);
        roleator.activerole.SceneLevel = SceneLevel;//记录当前场景的关卡索引
        roleator.activerole.HP = roleator.activerole.MAX_HP;
        roleator.activerole.TP = roleator.activerole.MAX_TP;
        Roledatasave();//保存角色数据
        getdata=true;
    }
    public void clearguaitor()//当怪物死亡时调用
    {
        guaitorsnum--;
        if(guaitorsnum<=0)
        {
            setnextLevel();
            print("当前关卡已经通过，传送门已经激活");
            guaitorsnum = 0;
        }
    }
    public void setnextLevel()
    {
        if(nextLevelobject!=null)
    nextLevelobject.SetActive(true);//开启为活动状态
    }
    public void clearScene()//清除场景物体
    {
        EffectManager.Instance.closeEffectpool();
    }
    public void CreatEnemy()
    {
        Levelset levelset = LevelsceneData.scenesets[Scenenum].levelsets[SceneLevel];//获取当前关卡索引
       if( roleator.activerole==null||CurrectScenename==CreatScene)
        {
            return;
        }
        roleator.activerole.transform.position = levelset.rolespawn;//角色产生到出生点
        foreach(EnemySpawn enemy in levelset.enemySpawns)
        {
            Vector3 offerset = new Vector3(2f,0,0);//如果该有多个怪物产生防止重合添加偏移量
            for (int i=0;i<levelset.Enemynum;i++)
            {
                GameObject root = Instantiate(enemy.gameObject, enemy.spawn+offerset*i, Quaternion.identity);//(预制体,位置，不旋转)
                root.name = enemy.gameObject.name;
                root.layer = LayerMask.NameToLayer("group2");
                guaitor code = root.GetComponent<guaitor>();
                code.friend = LayerMask.GetMask("group2");
                code.dir = LayerMask.GetMask("group1");
            }
        }
    }
   public IEnumerator delrole()
    {
        yield return new WaitForSeconds(2f);//等待2f秒后删除
        GameObject rolegame=roleator.activerole.gameObject;
        roleator.activerole = null;
        Destroy(rolegame);

        StartCoroutine(LoadLevelAsync(CreatScene));
    }
    public IEnumerator LoadLevelAsync(string sceneName)
    {
        // 1. 开始后台加载（此时游戏不会卡死）
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

        // 2. 如果你不想让它一加载完就瞬间切过去，可以设为 false
        CurrectScenename = sceneName;//更新场景后,记录活动场景名字
        operation.allowSceneActivation = true;

        // 3. 在加载期间，你可以在这里写一个 UI 进度条逻辑
        while (!operation.isDone)//重复检查是否完成
        {
            // operation.progress 是 0.0 到 0.9 的加载进度
            float progress = Mathf.Clamp01(operation.progress / 0.9f);
            // 比如把进度更新给 UI： loadingSlider.value = progress;

            Debug.Log("加载进度：" + (progress * 100) + "%");
            yield return null; // 等下一帧继续循环,交还控制权，防止死循环造成程序卡死
        }
   

        CreatEnemy();//场景做好后,创建敌人

        print("场景更新完成！所有场景物体均已经创建,当前场景:" + LevelsceneData.scenesets[Scenenum].chinesename+"第"+SceneLevel+"关");
    }
    

    // Update is called once per frame
    void Update()
    {
        
    }

}
