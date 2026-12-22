    using System;
    using System.Collections;
    using System.Collections.Generic;
using Unity.Mathematics;
using Unity.VisualScripting;
    using UnityEngine;
    using UnityEngine.UI;
using GameNetWork;/*共享协议库:Opcode / NetPacket / EnterGameCodec*/

public class roleator : AnimController, interfacedamagehp
{
    // Start is called before the first frame update
    public int PassAllScene = 0;//游戏通关
    public int CountUID = 20;
    public int Scenenum = 1;//通关的场景号，默认第一关
    public int SceneLevel = 0;//场景关卡编号
    public Buffmanager buffmanager;//buff管理器
    [System.NonSerialized] public List<Buff> pendingHitBuffs = new List<Buff>();//本次攻击要施加给目标的buff临时列表，攻击特效产生时整体交给特效
    private bool collectingHitBuffs = false;//正在把附魔的子buff收集进 pendingHitBuffs

    /* ===== 主干线状态 =====
       AnimState 枚举定义在 AnimController 里，取值和 daiji.controller 的 int 参数 x 一致。
       播放/变速/强制/过渡/事件全部由基类统一处理，这里只回答"当前该是什么状态"。 */

    /* 过渡优先级判断：基类 UpdateAnimTransition 按 死亡>控制>技能>攻击>空中>移动>待机 逐条询问 */
    protected override bool AnimIsDead() { return live == false; }//死亡后不再切换任何动画
    protected override bool AnimIsControlled() { return buffmanager != null && buffmanager.HasTag("DisableAction"); }//受击控制中
    protected override bool AnimIsSkill() { return isCastingSkill; }//施法中
    protected override bool AnimIsAttacking() { return isattack; }//攻击中
    protected override bool AnimIsAirborne() { return isGrounded == false; }//空中优先于移动
    protected override bool AnimWantsMove() { return ismoving; }//可移动
    /* 攻击是多段动画状态：x=3 时由 attacknum 选到 attack1~4；其余状态只有 1 个动画 */
    protected override string PosParamName(AnimState s) { return s == AnimState.Attack ? "attacknum" : null; }

    /* 动画事件：AnimEventReceiver 收到 clip 上的 AnimationEvent 后转发到这里 */
    protected override void OnAttackEffectEvent() { addAttackEffect(); }//产生攻击特效
    protected override void OnRoleAnimPosEvent(int n) { setroleanimspos(n); }//角色位置偏移
    protected override void OnRoleAnimPosResetEvent() { Resetroleanimpos(); }//清空位置偏移
    public static roleator activerole;//创建全局静态,方便部分物体调访问角色数据
    public Sprite imagerolehead;//自行调整拖动   角色头像,
    public Sprite imagerolejineng1;//技能1图片
    public bool live = false;//代码自动获取
    public int MaxLevel = 6;//最大等级
    public int Level = 1;//默认等级1,最高
    public int MaxLevelexp = 100;//等级经验上限,突破上限提升等级
    public int Levelexp = 0;//当前经验0
    public int Gold = 0;//金币
    public int rolenum = 0;//自行代码设置


    public float showspeedx = 1f;
    public float showspeedy = 1f;
    public float xSpeed = 1f;//减速停止参数，速度*stopSpeed;
    public float attackanimtime = 0.5f; // 攻击时间（秒） 动画播放时间,0.5f攻击一次
    public int MaxAttackcount = 4;
    public int attackcount = 0;//攻击次数累计
    public float MaxattackcountTime = 0.3f;//攻击次数累加时间,当角色上次攻击动画结束后,如果在0.3f内又进行了攻击,那么攻击次数叠加，播放n段攻击
    public float NextattackcountTime = 0f;

    public float xdistance = 1;//记录本次实际x位移变化
    public float ydistance = 1;//记录本次实际y位移系数变化
    public float HP = 100;//生命
    public float TP = 100;//最多长时间按两秒，加速状态

    public float NextRestoreTime = 1f;//目前暂时设置所有触发效果为1秒后触发
    public bool isDashing = false;     // 是否正在进行协程（用于屏蔽玩家移动输入）
    public Coroutine dashCoroutine;    // 记录当前正在运行的协程，方便强行打断，一般情况下会是正常的退出
    //等级加成

    /*基础数值,只考虑hp,tp,attack,defense*/
    private const float HPLEVEL = 70f;
    private const float TPLEVEL = 12f;
    private const float ATTACKLEVEL = 12f;    //
    private const float DEFPERLEVEL = 4f;
    /*系数加成*/
    private const float HPBONUS_LEVEL = 0.05f;   //tp → 满级 +25%
    private const float TPBONUS_LEVEL = 0.05f;   //hp → 满级 +25%
    private const float ATKBONUS_LEVEL = 0.08f;   //攻击 → 满级 +40%
    private const float DEFBONUS_LEVEL = 0.03f;   //防御 → 满级 +15%
    private const float CRIT_LEVEL = 0.02f;   //暴击 → 满级 +10%
    private const float ASPEED_LEVEL = 0.03f;   //攻速 → 满级 +15%
    //实际数值
    public float ActualHP = 100f;       //当前实际生命
    public float ActualTP = 100f;       //当前实际能量
    public float ActualMAX_HP = 100f;       //最大生命
    public float ActualMAX_TP = 100f;       //最大能量
    public float ActualAttack = 30f;        //基本攻击力
    public float ActualDefense = 10f;       //防御力
    public float ActualArmorBreak = 0f;     //破甲,攻击时无视部分护甲值
    public float ActualRestorehp = 0f;      //每秒恢复血量
    public float ActualRestoretp = 0f;      //每秒恢复能量
    public float ActualmoveSpeed = 5f;//移动速度,自行设置
    public float ActualjumpForce = 8f;//跳跃速度,单次触发


    //系数加成,特殊装备里才有加成
    public float MaxhpBonus = 0f;//
    public float MaxtpBonus = 0f;
    public float AttackBonus = 0f;//伤害系数
    public float DefenseBonus = 0f;//防御加成
    public float ArmorBreakBonus = 0f;//破除百分比护甲值
    public float RestorehpBonus = 0f;//每次恢复血量
    public float RestoretpBonus = 0f;//每次恢复能量
    public float MovespeedBonus = 0f;//

    public float RestoretimeBonus = 0f;//触发触发时间
    public float AttackspeedBonus = 0f;//攻速        
    public float CD = 0f;//技能冷却
    public float LS = 0f;//吸血
    public float CritRateBonus = 0f;//暴击
                                    //加成后的属性
    public float MAX_HP = 100f;//最大生命
    public float MAX_TP = 100f;//最大能量
    public float Attack = 30f;//基本攻击力
    public float Defense = 10f;//防御力
    public float ArmorBreak = 0f;//破甲,攻击时无视部分护甲值
    public float Restorehp = 0f;//每秒恢复血量
    public float Restoretp = 0f;//每秒恢复能量
    public float moveSpeed = 5f;//移动速度,自行设置
    public float jumpForce = 8f;//跳跃速度,单次触发


    public TP kuangTPcode;//调用能量框代码
    public TP kuangHPcode;//血条框代码
    public TP kuangSkillonecode;//技能1框刷新代码
    public roleheadimage imageroleheadcode;//角色头像图片代码
    public float SkilloneTime = 6f;//6秒技能冷却
    public float NextRestorSkillonetime;//技能1计时器主要用于记录，使用技能后的时间剩余时间
    public float SkilloneTP = 50f;//技能1消耗能量
    public List<ItemUID> packge;//背包初始化，防止保存时报错
    public int maxpackge = 10;//最大背包容量
    public int EquipmentStatscount = 6;
    public List<ItemUID> EquipmentStats = new List<ItemUID> { null, null, null, null, null, null, null };//装备栏<鞋,头盔，身甲，护臂,宝石,攻击装备>


    /* animator 字段已上移到 AnimController，Awake 里由 AddAnimListener 自动补全 */
    public Rigidbody2D rb;               // 刚体，用于物理移动和跳跃
    /* SpriteRenderer 已上移到 AnimController，Awake 里用 GetComponentInChildren 补全 */
    public BoxCollider2D boxCollider;
    public GameObject attackEffectPrefab; // 攻击特效预制体
    public GameObject attackjinengPrefab;//技能1预制体
                                         //攻击特效预制体产生的实例子

    public bool leftdirection;//动画默认方向为向右
    public bool comdirection;//缓存角色方向
    public float h;//检测高
    public float w;//检测宽；

    public LayerMask groundLayer;          // 地面层（在Inspector中选择）
    public LayerMask qingtiLayer;           //墙体层
    public LayerMask friend;                //友方层
    public LayerMask dir;                  //敌人层
    public bool isGrounded;                //是否在地面
    public bool wasGrounded;               //上一帧是否在地面
    public bool isqiangti = false;                 //判断是否撞墙
    public bool leftqiangti = false;
    public bool rightqiangti = false;
    public bool wasqiangti;                //判断上一帧是否撞墙
    public bool Skillone = false;//确认Skillone是否到冷却时间
    [System.NonSerialized] public bool ismoving = false;//是否处于移动状态(代替原动画器 move 布尔参数，只给主干线刷新用)
    public bool isattack = false;//是否正在普通攻击状态
    public bool isCastingSkill = false; // 是否正在施法状态
    public bool comboRequested = false;//攻击是否已经记录

    public void Awake()//在实例化后立即调用
    {
        if (activerole == null)
        {
            activerole = this;
            DontDestroyOnLoad(gameObject);//设置为跨场景物体
        }
        else
        {
            Destroy(gameObject);//删除多余的物体
        }
        // 图片和动画移到了子物体上，必须用 GetComponentInChildren 才能找到子物体上的组件
        animator = GetComponentInChildren<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        //确认各组件代码已经创建
        kuangHPcode = HUDmange.hud.hpcode;
        kuangTPcode = HUDmange.hud.tpcode;
        kuangSkillonecode = HUDmange.hud.jineng1;
        imageroleheadcode = HUDmange.hud.headimage;
        //  BaseStats();//创建时立马调整基本属性，如果是使用存档,则在创建角色后设置
        if(buffmanager==null)
        buffmanager = new Buffmanager();
        AddAnimListener();//注册动画事件监听(同时补全 animator / dbanimator 引用)
    }
    private void OnDestroy()
    {
        if (ReferenceEquals(activerole, this)) activerole = null;
        RemoveAnimListener();//物体被删除时清掉动画事件监听
    }
    public virtual void Start()
    {
        GameData.gamedata.CreatSceneLevel();
        print("角色激活");
        cameraRole.rolecamera.settarget(roleator.activerole.transform);
        Actualstats();//刷新角色属性
        newpackge();//刷新背包
        NextRestoreTime = Time.time + 1f;
        live = true;//存活状态
        leftdirection = false;//初始化方向为右
        comdirection = leftdirection;//
        FlipCharacter(leftdirection);
        
        //初始化上一帧判断
        wasGrounded = false;
        wasqiangti = false;
        //
        kuangSkillonecode.setimage(imagerolejineng1);//更改技能图片
                                                     //可在role中设置角色能量，血量，技能冷却时间等参数
        NewUIHPTP();
        NextRestorSkillonetime = Time.time + SkilloneTime * (1 - CD);//基于cd减去技能1的刷新
        kuangSkillonecode.Maxtp = SkilloneTime;
        kuangSkillonecode.setcolor(new Color(1f, 1f, 1f, 0.3f));//开始技能1默认灰色
        imageroleheadcode.setimage(imagerolehead);//设置角色头像
        imageroleheadcode.textcode.setname("等级:" + Level.ToString());
        //在创建预制体后手动设置
        setworry();//角色设置报错提醒
        RefreshVisualSize();//初始化时取一次视觉宽高，之后直接读缓存
        SendEnterGame();//本地角色建好了,通知服务器一次
    }
   
    /* 本地角色创建完成:只有自己是当前活动角色、连上服务器、并且已经进了房间,才发一次进游戏请求。
       单机单人、还没进房间、或者是被 Awake 判掉的重复实例,都直接跳过。 */
    private async void SendEnterGame()
    {
        if (activerole != this) return;/*不是当前活动角色(被 Awake 判掉的重复实例):不发*/

        NetworkManager net = NetworkManager.networkManager;
        if (net == null || net.IsConnected == false) return;/*没连服务器:单机模式*/
        if (net.RoomId < 0) return;/*没进房间:服务器那边没地方放角色,发了也没人回*/

        NetPacket res = await net.RequestAsync(Opcode.EnterGameReq, Opcode.EnterGameRes, new byte[0], 1000);/*等服务器建好角色*/
        if (res == null) return;/*超时或没发出去:不提示,免得离线时刷红字*/

        int entityId;
        if (EnterGameCodec.UnpackEnterGameRes(res.Body, out entityId) == false) return;/*回包格式不对*/
        net.EntityId = entityId;/*记下自己的实体号,后面收到 SyncPos 靠它认出哪个是自己*/
        print("服务器已创建角色,实体号:" + entityId);
    }

    public void Actualstats()//获得的数值=真实数值*加成
    {
        MAX_HP = ActualMAX_HP * (MaxhpBonus + 1);
        MAX_TP = ActualMAX_TP * (MaxtpBonus + 1);
        Attack = ActualAttack * (AttackBonus + 1);
        Defense = ActualDefense * (DefenseBonus + 1);
        ArmorBreak = ActualArmorBreak * (ArmorBreakBonus + 1);
        Restorehp = ActualRestorehp * (RestorehpBonus + 1);
        Restoretp = ActualRestoretp * (RestoretpBonus + 1);
        moveSpeed = ActualmoveSpeed * (MovespeedBonus + 1);

        //刷新
        NewUIHPTP();//刷新UI的HP和TP

    }
    public void NewUIHPTP()//刷新HP和Tp
    {
        kuangHPcode.Maxtp = MAX_HP;
        kuangTPcode.Maxtp = MAX_TP;
        kuangHPcode.addfan(HP);//刷新血条
        kuangTPcode.addfan(TP);//刷新能量条
    }
    void setworry()//部分设置提醒
    {
        if (imagerolehead == null)
        {
            print("没有设置角色头像,请拖动角色头像");
        }
    }
    public void addLevelexp(int num, int Level)
    {
        if (this.Level >= MaxLevel)//等级已经是最高不可再提升
        {
            Levelexp = 0;
            return;
        }
        else if (this.Level - 1 > Level)
        {
            print("等级过高，不可再次获得经验");
            return;
        }
        else if (this.Level - 1 == Level)
        {
            print("等级较高,获得经验减半");
            num /= 2;//获取的经验减半
        }
        Levelexp += num;
        checkexp(Level);//检查经验是否溢出
    }
    public void checkexp(int Level)
    {
        if (Levelexp >= MaxLevelexp)//当经验溢出
        {
            Levelexp -= MaxLevelexp;//保存剩下的经验
            Levelimprovefan();
            addLevelexp(0, Level);//查看剩下的经验是不是够继续升级
        }
        //
    }
    public void Levelimprovefan()//等级提升，属性提升,num提升的等级(单级提升),血量,能量,攻击力自动回满
    {

        Level++;//等级加1
        imageroleheadcode.textcode.setname("等级:" + Level.ToString());//更新等级
        ActualMAX_HP += HPLEVEL;
        ActualMAX_TP += TPLEVEL;
        ActualAttack += ATTACKLEVEL;
        ActualDefense += DEFPERLEVEL;

        MaxhpBonus += HPBONUS_LEVEL;
        MaxtpBonus += TPBONUS_LEVEL;
        AttackBonus += ATKBONUS_LEVEL;
        DefenseBonus += DEFBONUS_LEVEL;
        CritRateBonus += CRIT_LEVEL;
        AttackspeedBonus += ASPEED_LEVEL;
        MaxLevelexp = Mathf.RoundToInt(100f * Mathf.Pow(1.6f, Level - 1));
        Actualstats();//获得数值转换真实数值加成
                      //showspeedx = 1f;
        HP = MAX_HP;
        TP = MAX_TP;
        NewUIHPTP();
        // showspeedy += 1f*num;y轴保持速度不变
        Buff buff = Buff.CreateStatTemplate("十秒内减速30%", BuffStatType.MoveSpeed, BuffEndType.TimeLimit, -0.3f, 1, 10f, 0, BuffModifierType.Percent);
        addbuff(buff);
        //【测试】正面buff1：攻击 +20（固定值），持续 8 秒
        Buff buffAtk = Buff.CreateStatTemplate("攻击+20", BuffStatType.Attack, BuffEndType.TimeLimit, 20f, 1, 8f);
        addbuff(buffAtk);

        //【测试】正面buff2：移速 +50%（百分比），持续 5 秒
        Buff buffSpd = Buff.CreateStatTemplate("移速+50%", BuffStatType.MoveSpeed, BuffEndType.TimeLimit, 0.5f, 1, 5f, 0f, BuffModifierType.Percent);
        addbuff(buffSpd);
    }
    public bool saveroledata()
    {
        return true;
    }
    public void AutoRestor()//自动恢复属性，效果触发,技能刷新
    {
        while (Time.time >= NextRestoreTime)//触发效果,循环加成,如果系统卡顿多出n秒，也应该加n/Restoretime秒
        {

            HP += Restorehp;
            TP += Restoretp;

            if (HP > MAX_HP) HP = MAX_HP;
            if (TP > MAX_TP) TP = MAX_TP;
            kuangHPcode.addfan(HP);//刷新血条
            kuangTPcode.addfan(TP);//刷新能量条
            NextRestoreTime += 1f;
        }
        if (Time.time >= NextRestorSkillonetime && Skillone == false)//技能到刷新时间,且上一帧是未冷却时间
        {
            kuangSkillonecode.front = false;//关闭字迹显示
            Skillone = true;
            kuangSkillonecode.addfan(0);//技能时间刷新框，小于0会自动归零
            kuangSkillonecode.setcolor(new Color(225f, 225f, 225f, 225f));/*将颜色设为不透明，可使用状态*/

        }
        else if (Skillone == false)
        {
            kuangSkillonecode.addfan(NextRestorSkillonetime - Time.time);//技能时间刷新框
        }
    }
    public virtual void Update()
    {
        if (live == false) return;
        check();//角色检测函数,触地检测
                //  print("墙体="+isqiangti);
                //    qiangtifan();
                //   isqiangti=Physics2D.o
        readbuff();//每帧读取buff,进行判断,进行无条件触发buff效果处理，buff消耗处理，buff删除处理
       
        
        TestBuffInput();//临时buff测试，正式版本请把 enableBuffTest 设为 false
        if (isGrounded != GetBoolParam("isground"))//如果当前帧与动画里的帧率不一样
        {
            SetBoolParam("isground", isGrounded);
                //  print(isGrounded);
        }

        //眩晕/受击状态同步：受击动画的退出条件要用它(眩晕没结束不能回待机)
       

        if(buffmanager.HasTag("DisableAction")==false)//如果是处于正常状态
        {
            if(buffmanager.HasTag("DisableSkill") ==false)//技能释放
            {
                if (Input.GetKey(KeyCode.I) && TP > 0f)
                {
                    TP -= Time.deltaTime / 1f * 30f;//每秒消耗30f
                    SetBoolParam("shift", true);
                    xSpeed = 2;
                //  print("shift = true");
                    kuangTPcode.addfan(TP);
    
                }
                else //释放I键时调用
                {
                    xSpeed = 1;//速度回归正常
                    SetBoolParam("shift", false);
                }
                if (Input.GetKeyDown(KeyCode.K) && usejineng1())//技能1释放
                {
                    print("技能1产生");
    
                    Skillone = false;
                    TP -= SkilloneTP;
                    xSpeed = 0.1f;
                    rb.velocity = new Vector2(rb.velocity.x * xSpeed, rb.velocity.y);//攻击触发减速停止 
                    addattackjineng1();//产生技能
                                       //  print("冷却时间缩减:"+SkilloneTime*CD);
                    NextRestorSkillonetime = Time.time + SkilloneTime * (1 - CD);//重设技能冷却
                                                                                 //  print("Skillone时间值:"+ (SkilloneTime * (1 - CD)));
                    kuangSkillonecode.front = true;//打开字迹显示 
                    kuangTPcode.addfan(TP);
                    kuangSkillonecode.setcolor(new Color(1f, 1f, 1f, 0.3f));//技能1产生后设置为不透明状态, Color32(a,b,c,d)此时取值为0-255，color(a,b,c,d)此时取值为0-1浮点型
                                                                            //跳转到技能释放动画
                }
            }
            if(buffmanager.HasTag("DisableAttack")==false)
            {
                if (Input.GetKeyDown(KeyCode.J))//攻击处理
                {
                     if (isattack == false)//处于空闲时
                     {
                         if (isGrounded && rb.velocity.y < 0.5f)//如果是在地面攻击&&没有垂直速度
                             StartAttackCombo();//立刻进入
                         else//处于空中
                         {
                             SpecialenterAttack4();
                         }
                     }
                     else if (comboRequested == false)
                     {
                         comboRequested = true;//缓存存入攻击记录
                     }
                
                 }
            }
            
            //  按下方向键初的角色模型转换
            if(buffmanager.HasTag("DisableMove")==false)
            {
                if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D))
                {
                    comboRequested = false;
                    ismoving = true;
                    if (Input.GetKeyDown(KeyCode.A) && Input.GetKey(KeyCode.D) == false)
                    {
                        leftdirection = true;
                        FlipCharacter(leftdirection);
        
                        //  print("A");
        
                    }
                    else if (Input.GetKeyDown(KeyCode.D) && Input.GetKey(KeyCode.A) == false)
                    {
                        // print("D");
                        leftdirection = false;
                        FlipCharacter(leftdirection);
                        //if (isGrounded)
                        //     animator.SetBool("move", true);//设置值为真，动画器读取move值后打开移动动
        
                    }
                }
                // ========== 长按方向键 → 移动 ==========//普通处理，播放动画，设置动画参数
                if ((Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) ||
                    Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D)))
                {
                    movefan();//之后可设置跳越时禁用
                }
                if (Input.GetKeyUp(KeyCode.A))//
                {
                    if (Input.GetKey(KeyCode.D) == false)//发现处于无移动状态,彻底松开移动键,发现右键没有被点击
                    {
        
                        ismoving = false;
                        xSpeed = 0.5f;
                        if (isattack == false)
                            rb.velocity = new Vector2(rb.velocity.x * xSpeed, rb.velocity.y);//减速停止，防止因为原来惯性导致速度转换问题
                        xSpeed = 1f;
                    }
                    else //松开左键但是右键没有松开,采用未松开的键方向
                    {
                        if (isattack == false)
                        {
                            leftdirection = false;//这里记录方向，同时将改变角色朝向
                            comdirection = leftdirection;
                            FlipCharacter(leftdirection);//图片转换
                        }
                        else
                        {
                            comdirection = false;
                        }
                    }
        
                }
                if (Input.GetKeyUp(KeyCode.D))
                {
                    if (Input.GetKey(KeyCode.A) == false)
                    {
                        ismoving = false;
                        xSpeed = 0.5f;
                        if (isattack == false)
                            rb.velocity = new Vector2(rb.velocity.x * xSpeed, rb.velocity.y);
                        xSpeed = 1f;
                    }
                    else //松开右键但是左键没有松开,采用未松开的键方向
                    {
                        if (isattack == false)
                        {
                            leftdirection = true;//这里记录方向，同时将改变角色朝向
                            comdirection = leftdirection;
                            FlipCharacter(leftdirection);//图片转换
                        }
                        else
                        {
                            comdirection = true;//记录缓存
                        }
        
                    }
                }
            }
            
            if(buffmanager.HasTag("DisableJump")==false)
            {
                if (Input.GetKeyDown(KeyCode.Space) && isGrounded && isattack == false)//如果按下空格且在地面
                {
                    // print("跳跃成功");
                    rb.velocity = new Vector2(rb.velocity.x, jumpForce);//设置向上速度
                    isGrounded = false;//改变
                    SetBoolParam("isground", false);//不在地面
                }
            }
            //跳跃检测
            
        }

        //  if(!isGrounded&&)
        // 

        //按键松开处理

        UpdateAnimTransition();//刷新主干线状态(攻击/空中/移动/待机)

        AutoRestor();//调用自动恢复属性
                     //记录这一帧的判断
        showspeedx = rb.velocity.x;
        showspeedy = rb.velocity.y;
        wasGrounded = isGrounded;//地面
        wasqiangti = isqiangti;//墙体
    }
    public void StartAttackCombo()//正常进入
    {
        //进入新一段攻击前，先清空上一次攻击遗留的临时buff列表
        pendingHitBuffs.Clear();

        //【即时型事件】攻击时：标了 effectToTarget 的附魔子buff会被收进 pendingHitBuffs
        DispatchBuffEvent(BuffTriggerType.OnAttack, 0f, gameObject);

        isattack = true;//攻击
        xSpeed = 0.1f;
        rb.velocity = new Vector2(rb.velocity.x * xSpeed, rb.velocity.y);//攻击触发减速停止 

        // 如果当前不在攻击状态，触发攻击动画
        if (Time.time <= NextattackcountTime)//如果在攻击次数累加的时间内,触发连击
        {
            attackcount++;//记录连击
            if (attackcount > MaxAttackcount) attackcount = 1;
        }
        else
        {
            attackcount = 1;//重置为第一段攻击
        }
        SetAnimSpeed(1f + AttackspeedBonus);
        ismoving = false;
        PlayAnim(AnimState.Attack, attackcount);//状态=攻击(pos 决定第几段)

    }
    public void SpecialenterAttack4()//特殊进入攻击的方式，只有空闲时
    {
        //空中进入第四段同样要清空上一次的临时列表，并分发攻击事件
        pendingHitBuffs.Clear();
        DispatchBuffEvent(BuffTriggerType.OnAttack, 0f, gameObject);

        isattack = true;//攻击

        xSpeed = 0.1f;
        rb.velocity = new Vector2(rb.velocity.x * xSpeed, rb.velocity.y * 0.1f);//攻击触发减速停止 
        attackcount = 4;
        SetAnimSpeed(1f + AttackspeedBonus);
        ismoving = false;
        PlayAnim(AnimState.Attack, attackcount);//状态=攻击(pos 决定第几段)
    }
    public virtual void movefan()
    {

        ismoving = true;
        float moveX = 0;//当两键同时按下后返回0,即速度不变
                        // float moveY=0;

        if (Input.GetKey(KeyCode.A) && Input.GetKey(KeyCode.D))//如果发现两个按键同时按下，以默认方向为准
        {
            if (leftdirection) moveX = -1;
            else moveX = 1;
        }
        else if (Input.GetKey(KeyCode.A) && !Input.GetKey(KeyCode.D))
        {
            moveX = -1;
            if (isattack == false)
            {
                leftdirection = true;
                comdirection = leftdirection;
                FlipCharacter(leftdirection);//图片转换

            }
            else
            {
                comdirection = true;
            }
        }
        else if (!Input.GetKey(KeyCode.A) && Input.GetKey(KeyCode.D))
        {
            moveX = 1;
            if (isattack == false)
            {
                leftdirection = false;
                comdirection = leftdirection;
                FlipCharacter(leftdirection);//图片转换
            }
            else
            {
                comdirection = false;
            }
        }
        if (isattack == true) return;

        //考虑墙体
        if (moveX == -1 && leftqiangti) moveX = 0;//如果左方发现墙体且,并且速度方向是左，向左的速度设置为0，
        else if (moveX == 1 && rightqiangti) moveX = 0;//如果右方发现墙体且,并且速度方向是右，向右的速度设置为0，
                                                       //当然如果两边都发现了墙体则像掉入一个坑中那么就尝试使用跳约键                                               


        float speedmultiplier = isGrounded ? 1f : 0.8f;


        //if()
        if (isDashing) return;
        rb.velocity = new Vector2(moveX * moveSpeed * speedmultiplier * xSpeed, rb.velocity.y);
        // rb.velocity = new Vector2(0, 0);
        // qiangtifan();
    }

    public void check()//地面检测，左右墙体检测
    {
        //物理检测方法圆形(检测的位置,检测范围/圆形检测的半径,检测目标)
        // isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);//每帧检测是否在地面
        //创建了一个小物体用于检测地面是否发生了碰撞
        h = boxCollider.bounds.size.y + 0.02f;
        w = boxCollider.bounds.size.x * 1.4f;
        Vector2 centert = new Vector2(transform.position.x, transform.position.y - h * 0.5f);
        isGrounded = Physics2D.OverlapBox(centert, new Vector2(w, h), 0, groundLayer);//地面检测

        float fboxw = 0.15f;//检测盒子宽
        float fboxh = GetVisualHeight() * 0.7f;//检测盒子高
        float sideoffset = GetVisualWidth() * 0.5f + 0.05f;//左右检测偏移量,物体宽大小的一半在稍微偏一点


        //左右检测是否有墙体障碍物碰撞体类型
        LayerMask layer = qingtiLayer | groundLayer;//
        Vector2 lcentert = new Vector2(transform.position.x - sideoffset, transform.position.y);//左测检测框位置
        leftqiangti = Physics2D.OverlapBox(lcentert, new Vector2(fboxw, fboxh), 0, layer);


        Vector2 rcentert = new Vector2(transform.position.x + sideoffset, transform.position.y);//右侧检测框位置
        rightqiangti = Physics2D.OverlapBox(rcentert, new Vector2(fboxw, fboxh), 0, layer);//(检测位置，检测大小，旋转角度，检测目标层)




        isqiangti = leftqiangti || rightqiangti;//墙体检测

    }
    public void offmove()
    {

    }
    public void FlipCharacter(bool direction)//人物模型反转
    {

        SetFlip(direction);//翻转：帧动画翻精灵，龙骨翻骨架


        // 如果 horizontal == 0，不改变 flipX，角色保持最后的方向
    }
    public bool usejineng1()//技能1释放条件
    {

        return TP >= SkilloneTP && Skillone == true && isGrounded;
    }

    public float Equipmentadd()
    {
        return 1;
    }


    public void addgold(int gold)//收益
    {
        this.Gold += gold;
    }
    public bool newpackge()//角色使用存档后调用
    {
        HUDmange.hud.manageplane.packgeplane.delallitemlist();//清空原有物体
        int i = 0;
        for (i = 0; i < packge.Count; i++)
        {
            string classname = packge[i].itemclass;
            string itemname = packge[i].itemname;
            Sprite sprite;
            if (classname == "装备")
            {
                sprite = EquipmentFactor.equipmentfactor.FindSprite(itemname);
                if (sprite == null)
                    return false;
            }
            else
            {
                continue;
            }
            if (sprite == null)
            {
                print("没有图片组件,背包填加失败");
                continue;
            }
            HUDmange.hud.manageplane.packgeplane.creatitem(sprite, packge[i]);
        }
        return true;
    }
    public bool addpackge(string itemname, string classname, ItemUID itemUID)//背包添加,由商店系统调用
    {

        if (itemname == null || classname == null)
        {
            print("名字错误");
            return false;
        }
        Sprite sprite = null;
        if (classname == "装备")
        {
            sprite = EquipmentFactor.equipmentfactor.FindSprite(itemname);
            if (sprite == null)
                return false;
        }
        else
        {
            return false;
        }
        if (sprite == null)
        {
            print("没有图片组件,背包填加失败");
            return false;
        }
        int index = packge.IndexOf(null);//先查找最近为空的下标,防止初始化时白占空间

        if (index == -1)
        {
            if (packge.Count >= maxpackge)
            {
                print("背包容量已经满了" + maxpackge);
                return false;
            }
            else
            {
                print("开辟新列表");
            }
            packge.Add(null);

            index = packge.Count - 1;//计算新开辟列表的总数-1，为最后一个空间的指向
        }
        //else 代表找到一个为未使用的值

        if (itemUID == null)//如果是第一次添加
        {
            packge[index] = new ItemUID { itemclass = classname, itemname = itemname, UID = CountUID++ };
        }
        else packge[index] = itemUID.Copydata();//代表是由装备栏卸下,有UID
        HUDmange.hud.manageplane.packgeplane.creatitem(sprite, packge[index]);//更新背包
        return true;

    }
    public bool delpackge(ItemUID itemUID)//
    {

        if (itemUID == null)
        {
            print("背包清除失败,itemUID=null");
            return false;
        }
        packge.Remove(itemUID);

        return true;
    }
    public bool addEquipmengtstatfan(ItemUID itemUID)//添加装备到装备栏读取伤害加成,成功返回true
    {

        if (itemUID.itemname == null)//如果名字为空
        {
            print(" addEquipmengtstatfan:名字为空");
            return false;//结束
        }


        ItemDefinition equip = EquipmentFactor.equipmentfactor.findcodeusename(itemUID.itemname);//调用 使用名字查找代码函数
        if (equip == null)
        {
            print(" addEquipmengtstatfan:装备系统找不到该装备");
            return false;
        }

        int index = EquipmentStats.FindIndex(x => x == null || x.UID == 0 || x.itemname == null || x.itemclass == null);//查找是否还有空位，有的话返回这个空闲状态的下标
        if (index == -1 || index >= EquipmentStats.Count)
        {
            print(" addEquipmengtstatfan:装备栏已满");
            return false;
        }
        // print("index:"+index);
        EquipmentStats[index] = itemUID.Copydata();
        //  print("yes");
        //  Equipmentadd
        //第一,先进行基础加成
        ActualMAX_HP += equip.MAX_HP;
        ActualMAX_TP += equip.MAX_TP;
        ActualAttack += equip.Attack;
        ActualDefense += equip.Defense;
        ActualmoveSpeed += equip.Movespeed;
        //角色跳跃只增加百分比
        ActualArmorBreak += equip.ArmorBreak;
        ActualRestorehp += equip.Restorehp;
        ActualRestoretp += equip.Restoretp;
        ArmorBreakBonus += equip.ArmorBreakBonus;
        AttackBonus += equip.AttackBonus;
        AttackspeedBonus += equip.AttackspeedBonus;
        MovespeedBonus += equip.MovespeedBonus;
        MaxhpBonus += equip.MaxhpBonus;
        MaxtpBonus += equip.MaxtpBonus;
        CritRateBonus += equip.CritRateBonus;
        DefenseBonus += equip.DefenseBonus;
        CD += equip.CD;
        RestorehpBonus += equip.RestorehpBonus;
        RestoretpBonus += equip.RestoretpBonus;
        RestoretimeBonus += equip.RestoretimeBonus;
        LS += equip.LS;
        //刷新属性
        Actualstats();//刷新角色属性

        return true;
    }
    public bool delEquipmengtstatfan(ItemUID itemUID)//清除装备属性,删除成功返回true
    {
        if (itemUID == null)//如果为空
        {
            return false;//结束
        }
        ItemDefinition equip = EquipmentFactor.equipmentfactor.findcodeusename(itemUID.itemname);//调用 使用名字查找代码函数
        if (equip == null)
        {
            return false;
        }
        int index = EquipmentStats.IndexOf(itemUID);//通过具体引用查找
        if (index < 0 || index >= EquipmentStats.Count)
        {
            print("找不到物体");
            return false;
        }
        EquipmentStats[index].itemclass = null;//置为null值
        EquipmentStats[index].itemname = null;
        EquipmentStats[index].UID = 0;

        ActualMAX_HP -= equip.MAX_HP;
        ActualMAX_TP -= equip.MAX_TP;
        ActualAttack -= equip.Attack;
        ActualDefense -= equip.Defense;
        ActualmoveSpeed -= equip.Movespeed;
        ActualArmorBreak -= equip.ArmorBreak;
        ActualRestorehp -= equip.Restorehp;
        ActualRestoretp -= equip.Restoretp;

        ArmorBreakBonus -= equip.ArmorBreakBonus;
        AttackBonus -= equip.AttackBonus;
        AttackspeedBonus -= equip.AttackspeedBonus;
        MovespeedBonus -= equip.MovespeedBonus;
        MaxhpBonus -= equip.MaxhpBonus;
        MaxtpBonus -= equip.MaxtpBonus;
        CritRateBonus -= equip.CritRateBonus;
        DefenseBonus -= equip.DefenseBonus;
        CD -= equip.CD;
        RestorehpBonus -= equip.RestorehpBonus;
        RestoretpBonus -= equip.RestoretpBonus;
        RestoretimeBonus -= equip.RestoretimeBonus;
        LS -= equip.LS;
        Actualstats();//刷新角色加成属性，包含刷新ui

        return true;
    }
    public float findhp(float hp)
    {
        return hp;
    }
    public virtual void addAttackEffect()
    {

    }
    public virtual void addattackjineng1()
    {

    }
    public void ResetAttack()//设置攻击冷却,由动画播放完后使用接口调用
    {
        NextattackcountTime = Time.time + MaxattackcountTime;//设置时间
        Resetroleanimpos();//攻击完后立刻清空原有角色位置和,(只有第二次攻击,立马进行第三次攻击时才会进行清除),其余情况无效使用
                           // 重置攻击状态
        if (comboRequested == true)//判断是否已经在上次攻击时间点击过
        {
            comboRequested = false;
            leftdirection = comdirection;
            FlipCharacter(leftdirection);//图片转换
            if (isGrounded || attackcount == 3)
            {
                StartAttackCombo();
                return;
            }
        }

        SetAnimSpeed(1f);

        isattack = false;
        xSpeed = 1;//减速系数重设为1
        UpdateAnimTransition();//攻击结束，回主干线(待机/移动/跳跃)
    }
    public void died()
    {
        StopAllCoroutines();//停止所有协程
        SetAnimSpeed(1f);//复位动画速度，否则死亡动画会按攻速快放/慢放
        ismoving = false;
        SetBoolParam("shift", false);
        ForcePlayAnim(AnimState.Die);//强制进入死亡状态，绕过过渡图

        /* 刚体和碰撞体全部保留：
           不再把速度清零、不再切成 Kinematic、不再禁用碰撞体。
           尸体保持死亡那一刻的速度，靠惯性和重力自然飞出去，
           并且继续和地面/墙碰撞；尸体也不再接收新的击退力(见 AttackEffect.check)。 */
        print("玩家死亡");
    }
    
    /*角色动画事件控制函数*/

    // Start is called before the first frame update
    public virtual void setroleanimspos(int n)
    {


    }
    public virtual void Resetroleanimpos()//重置角色动画移动
    {

    }
    public void delectplant()
    {
        //2秒后死亡


        StartCoroutine(GameData.gamedata.delrole());

    }

    //接口函数实现
    /* ===== 强制打断：停掉正在播放的动画、正在跑的协程、身上的速度；
       已经产生的攻击特效不做处理，让它自己播完 ===== */
    public void InterruptAction()
    {
        //1. 关掉正在播放的动画(受击动画必须能立刻切过去，所以不判断 animator 是否为空)
        SetAnimSpeed(1f);
        ismoving = false;
        SetBoolParam("shift", false);

        //2. 停掉协程驱动的位移/攻击处理(冲刺、落地重击)
        if (dashCoroutine != null)
        {
            StopCoroutine(dashCoroutine);
            dashCoroutine = null;
        }

        //3. 复位攻击状态，否则攻击动画被掐断后会一直卡在攻击里
        comboRequested = false;//被打断时不接续连击
        ResetAttack();//走正常收招流程，复位 isattack / attacknum / xSpeed / 位移偏移

        //4. 进入受击状态：动画机停在 hurt，等落地且眩晕结束才回待机
        ForcePlayAnim(AnimState.Hurt);
    }

    /* ===== 击退：先清掉角色自身速度，再按方向施加力速度 ===== */
    public void Knockback(Vector3 direction, float force)
    {
        if (rb == null || force == 0f) return;
        Vector2 dir = new Vector2(direction.x, direction.y);//2d游戏，z轴方向恒为0
        if (dir.sqrMagnitude < 0.000001f) return;//没有方向就不推
        rb.velocity = Vector2.zero;//先清掉自身速度，否则原有惯性会抵消掉击退
        rb.velocity = dir.normalized * force;//再施加力速度
    }

    public float TakeDamage(float damage, float ArmorBreak, GameObject attacker)
    {
        if (live == false) return 0f;//已经死亡：尸体不再受击、不再被击退

        //ArmorBreak为敌人破甲
        float Dfensenum = Defense * (1f + DefenseBonus) - ArmorBreak;
        if (Dfensenum < 0f) Dfensenum = 0f;//如果防御被减到负数，都按0处理
        damage -= Dfensenum;//伤害-= 防御*加成
        if (damage <= 0)
            damage = 1;//最低单次受到1点生命扣除

        //【即时型事件】受击：护盾等规则在此吸收或修改伤害
        BuffEventResult hurt = DispatchBuffEvent(BuffTriggerType.OnHurt, damage, attacker);//调用特殊buff的效果执行
        damage = hurt.value;
        if (hurt.intercepted)
        {
            kuangHPcode.addfan(HP);//血量不变，仅刷新显示
            return 0f;//伤害被完全吸收，攻击者不会获得吸血
        }

        if (damage >= HP)
        {
            HP = 0;

            //【即时型事件】死亡：复活类规则在此拦截死亡
            BuffEventResult death = DispatchBuffEvent(BuffTriggerType.OnDeath, 0f, attacker);
            if (death.intercepted)
            {
                HP = death.value;
                if (HP > MAX_HP) HP = MAX_HP;
                live = true;
                kuangHPcode.addfan(HP);
                return damage;
            }

            live = false;//设置生命状态 
            died();//设置死亡参数
            delectplant();//死亡动画后删除
        }
        else HP -= damage;//扣血

        kuangHPcode.addfan(HP);//刷新血条变化
        return damage;
    }
    public float DamageLS(float finalDamage)//伤害吸血,造成的实际伤害回血
    {
        print("此次吸血Ls=:" + finalDamage * LS);
        HP += finalDamage * LS;
        print("吸血触发Hp=:" + HP);
        if (HP > MAX_HP) HP = MAX_HP;
        return 0;
    }
    public float findArmorBreak()
    {
        return ArmorBreak * (1 + ArmorBreakBonus);
    }
    public void handleSpecial()//处理特殊情况buff的抵消原有buff
    {
        for(int i=buffmanager.activeBuffs.Count-1;i>=0;i--)
        {
            if (buffmanager.IsBuffResisted(buffmanager.activeBuffs[i]))//循环判断buff是否会被已经拥有的标签抵消
            {
                clearBuff(buffmanager.activeBuffs[i]);
            }
        }
    }
    public void addbuff(Buff newbuff)
    {
        if (buffmanager.IsBuffResisted(newbuff))//如果当前buff会被抵消
        {
            return;//不进行处理
        }
       if( buffmanager.AddBuff(newbuff)==true)return;//记录新buff,如果返回值为真代表重名处理成功,否则代表为新的buff且已经记录
        //【修复】初始化时间戳。NextendTime 默认 0，不设置会被判定为已过期当场清除
        newbuff.NextendTime = Time.time + newbuff.AllLiveTime;
        //瞬发类型考虑(控制类可能，特殊类也可呢),然后再更具不同类型进行考虑,立刻执行这个效果,如果是免疫的直接清除
        if (newbuff.isInstant)//如果是瞬发
        {
            if (newbuff.buffType == BuffType.Special)
            {
                handleSpecial();//进行一次循环判断该标签是否会抵消部分已经有的buff
            }
            else if(CheckTimeTrigger(newbuff))//检查触发时间
            {

                ApplyBuffEffect(newbuff);//主动使用buff效果
                if (newbuff.endType == BuffEndType.CountLimit || newbuff.endType == BuffEndType.Hybrid)//进行消耗检测
                {
                    newbuff.Tickcount--;
                }
                
            }
            /*处理完数据，需要进行消耗判断*/
            checkbuffEndtype(newbuff);
        }
    }
    // ===== 临时 buff 测试：按数字键 1~5 触发（把 enableBuffTest 设为 false 可整体关闭）=====
    public bool enableBuffTest = true;
    public void TestBuffInput()//Buff测试类型函数
    {
        if (enableBuffTest == false) return;

        // 1. 中毒：每秒扣 5 血，共 3 次（CountLimit + TickTime，验证周期触发与次数消耗）
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            Buff b = Buff.CreateStatTemplate("中毒", BuffStatType.HP, BuffEndType.CountLimit, 5f, 3, 10f, 1f);
            b.isDebuff = true;
            addbuff(b);
        }

        // 2. 眩晕 2 秒（Control + Action，验证控制标签与输入拦截）
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            Buff b = Buff.CreateControlTemplate(BuffEndType.TimeLimit, 2f, ControlFlag.Action);
            b.buffname = "眩晕";
            addbuff(b);
        }

        // 3. 名字叫"攻击+20"但数值是 +30（同名不同数值，应不合并、各自独立占一行）
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            Buff b = Buff.CreateStatTemplate("攻击+20", BuffStatType.Attack, BuffEndType.TimeLimit, 30f, 1, 6f);
            addbuff(b);
        }

        // 4. "攻击+20" 同名同数值（应合并刷新时间，不新增行）
        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            Buff b = Buff.CreateStatTemplate("攻击+20", BuffStatType.Attack, BuffEndType.TimeLimit, 20f, 1, 6f);
            addbuff(b);
        }

        // 5. 防御+15%（Defense + Percent，验证该属性分支与撤销）
        if (Input.GetKeyDown(KeyCode.Alpha5))
        {
            Buff b = Buff.CreateStatTemplate("防御+15%", BuffStatType.Defense, BuffEndType.TimeLimit, 0.15f, 1, 7f, 0f, BuffModifierType.Percent);
            addbuff(b);
        }
        // 6. 护盾：挡 3 次伤害，或 10 秒到期（混合结束，受击即时拦截）
        if (Input.GetKeyDown(KeyCode.Alpha6))
        {
            Buff b = Buff.CreateSpecialTemplate("Shield", BuffEndType.Hybrid, 10f);
            b.buffname = "护盾";
            b.Tickcount = 3;
            b.triggerType = BuffTriggerType.OnHurt;
            addbuff(b);
        }

        // 7. 复活：死亡时拦截，恢复 50% 血量（死亡即时拦截）
        if (Input.GetKeyDown(KeyCode.Alpha7))
        {
            Buff b = Buff.CreateSpecialTemplate("Revive", BuffEndType.TimeLimit, 999f);
            b.buffname = "复活";
            b.triggerType = BuffTriggerType.OnDeath;
            addbuff(b);
        }

        // 8. 迅猛：每次攻击挂一个 3 秒移速+50%（附魔类作为触发器载体）
        if (Input.GetKeyDown(KeyCode.Alpha8))
        {
            Buff speed = Buff.CreateStatTemplate("攻击加速", BuffStatType.MoveSpeed, BuffEndType.TimeLimit, 0.5f, 1, 3f, 0f, BuffModifierType.Percent);
            Buff enchant = Buff.CreateEnchantTemplate(new Buff[] { speed }, BuffEndType.TimeLimit, 999f);
            enchant.buffname = "迅猛";
            enchant.triggerType = BuffTriggerType.OnAttack;
            addbuff(enchant);
        }
        // 9. 战意：攻击 4 次触发一次加速，触发后冷却 8 秒，整体持续 2 分钟
        if (Input.GetKeyDown(KeyCode.Alpha9))
        {
            Buff speed = Buff.CreateStatTemplate("战意加速", BuffStatType.MoveSpeed, BuffEndType.TimeLimit, 0.5f, 1, 3f, 0f, BuffModifierType.Percent);
            Buff enchant = Buff.CreateEnchantTemplate(new Buff[] { speed }, BuffEndType.TimeLimit, 120f);
            enchant.buffname = "战意";
            enchant.triggerType = BuffTriggerType.OnAttack;
            enchant.requiredCount = 4;
            enchant.TickTime = 8f;
            addbuff(enchant);
        }

        // 0. 霜火：每次攻击给命中的敌人挂"减速+灼烧"(附魔类 + effectToTarget，子buff施加给目标)
        if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            Buff slow = Buff.CreateStatTemplate("减速", BuffStatType.MoveSpeed, BuffEndType.TimeLimit, -0.4f, 1, 3f, 0f, BuffModifierType.Percent);
            slow.isDebuff = true;
            Buff burn = Buff.CreateStatTemplate("灼烧", BuffStatType.HP, BuffEndType.CountLimit, 5f, 3, 10f, 1f);
            burn.isDebuff = true;
            Buff enchant = Buff.CreateEnchantTemplate(new Buff[] { slow, burn }, BuffEndType.TimeLimit, 999f);
            enchant.buffname = "霜火";
            enchant.triggerType = BuffTriggerType.OnAttack;
            enchant.effectToTarget = true;//子buff不给角色自己，而是给被命中的敌人
            addbuff(enchant);
        }

        // H. 荆棘：受到攻击时给攻击者挂减速(受击触发 + effectToTarget，子buff给打我的人)
        if (Input.GetKeyDown(KeyCode.H))
        {
            Buff thornslow = Buff.CreateStatTemplate("减速", BuffStatType.MoveSpeed, BuffEndType.TimeLimit, -0.4f, 1, 3f, 0f, BuffModifierType.Percent);
            thornslow.isDebuff = true;
            Buff thorn = Buff.CreateEnchantTemplate(new Buff[] { thornslow }, BuffEndType.TimeLimit, 999f);
            thorn.buffname = "荆棘";
            thorn.triggerType = BuffTriggerType.OnHurt;
            thorn.effectToTarget = true;//子buff给打我的人，不给自己
            addbuff(thorn);
        }

        // Y. 震击：每次攻击给命中的敌人挂 1 秒眩晕(配合击退：先把速度打断清零，再推)
        if (Input.GetKeyDown(KeyCode.Y))
        {
            Buff stun = Buff.CreateControlTemplate(BuffEndType.TimeLimit, 1f, ControlFlag.Action);
            stun.buffname = "眩晕";
            Buff shock = Buff.CreateEnchantTemplate(new Buff[] { stun }, BuffEndType.TimeLimit, 999f);
            shock.buffname = "震击";
            shock.triggerType = BuffTriggerType.OnAttack;//设置为攻击触发
            shock.effectToTarget = true;//眩晕给被命中的敌人
            addbuff(shock);
        }
    }
    public void clearBuff(Buff buff)//考虑自己在特殊情况下的清除buff
    {
        DelBuffEffect(buff);
        //绝对效果类处理
        //特殊类处理
        //控制类处理
        //数值类处理(主要,更具原先削弱的属性或者增加的属性进行一个相反的调用)
        HUDmange.hud.manageplane.buffshowPlane.RemoveBuffUI(buff);//移除buff的效果
        buffmanager.RemoveBuff(buff);//默认会处理标签
    }
    /* ===== 轮询型触发：readbuff 每帧调用，只处理 None / Time ===== */
    public void readbuff()//每帧轮询，只处理轮询型触发条件；即时型由 DispatchBuffEvent 处理
    {
        for (int i = buffmanager.activeBuffs.Count - 1; i >= 0; i--)
        {
            if (i >= buffmanager.activeBuffs.Count) continue;
            Buff b = buffmanager.activeBuffs[i];

            // 有触发条件的 buff 不参与轮询，只做结束判定

            if (b.triggerType==BuffTriggerType.None&&CheckTimeTrigger(b))/*无条件类型且到触发时间*/
            {
                ApplyBuffEffect(b);//执行效果
                // 按结束类型消耗：次数型/混合型每次触发减一次，时间型不变
                if (b.endType == BuffEndType.CountLimit || b.endType == BuffEndType.Hybrid)
                    b.Tickcount--;
            }
            if (checkbuffEndtype(b)) continue;//已结束并移除，不再刷新面板

            HUDmange.hud.manageplane.buffshowPlane.NewBuffText(b);//刷新面板
        }
        Actualstats();//数值刷新
    }

    /* 触发冷却处理*/
    /* 轮询型：本帧是否应当应用 buff 效果（只给 readbuff 用） */
    private bool CheckTimeTrigger(Buff b)
    {
        // 首次必定应用一次
        if (!b.isstart)
        {
            b.isstart = true;
            if (b.TickTime > 0f) b.NextTickTime = Time.time + b.TickTime;
            return true;
        }

        if (b.TickTime <= 0f) return false;//没配周期，只应用一次
        if (Time.time < b.NextTickTime) return false;//还没到点

        b.NextTickTime = Time.time + b.TickTime;//排下一次
        return true;
    }

    /* 即时型：冷却是否就绪。无冷却的 buff 永远就绪 */
    private bool CheckCooldown(Buff b)
    {
        if (b.TickTime <= 0f) return true;//没配冷却，随时可以触发
        return Time.time >= b.NextTickTime;
    }

    /* 即时型：触发成功后开始冷却 */
    private void StartCooldown(Buff b)
    {
        if (b.TickTime > 0f) b.NextTickTime = Time.time + b.TickTime;
    }
    /* ===== 即时型事件分发：OnAttack / OnHurt / OnDeath ===== */
    public BuffEventResult DispatchBuffEvent(BuffTriggerType evt, float value, GameObject source)//（触发类型,修改值,来源）
    {

        BuffEventResult r = new BuffEventResult();
        r.value = value;//先记录值
        r.intercepted = false;

        int matched = 0;//诊断用：本次事件匹配到的 buff 数量
        string firedNames = "";//诊断用：实际触发过的 buff 名字

        for (int i = buffmanager.activeBuffs.Count - 1; i >= 0; i--)
        {
            if (i >= buffmanager.activeBuffs.Count) continue;
            Buff b = buffmanager.activeBuffs[i];
            if (b.triggerType != evt) continue;//非此次触发类型
            if (CheckCooldown(b) == false) continue;//冷却中，本次不累加

            matched++;

            // 累计事件次数，攒够 requiredCount 才真正触发
            // 已被其它规则拦截时，跳过后续的拦截型 buff；触发型 buff 仍然继续执行
            if (r.intercepted && b.buffType == BuffType.Special) continue;

            b.currentCount++;
            if (b.currentCount < b.requiredCount) continue;//还没攒够次数，本次不触发

            /*进行buff的效果触发*/
            b.currentCount = 0;//触发后归零重新累计
            StartCooldown(b);//触发成功后开始冷却
            firedNames += "[" + b.buffname + "]";
            FireBuff(b, ref r, source, evt);//按 buff 类型执行对应效果

            // FireBuff 里可能已经移除了这个 buff，避免对已移除对象重复清理
            if (buffmanager.activeBuffs.Contains(b))
                checkbuffEndtype(b);

        }

        if (enableBuffTest) Debug.Log("[事件] " + evt + " 匹配 " + matched + " 个，触发 " + firedNames + (r.intercepted ? "（已拦截）" : ""));
        return r;
    }

    /* ===== 统一执行入口：按 buff 类型决定怎么"做事" ===== */
    private void FireBuff(Buff b, ref BuffEventResult r, GameObject source, BuffTriggerType evt)//
    {
        // 规则类：用 topname 区分具体规则，可修改事件数值或拦截事件
        if (b.buffType == BuffType.Special && !string.IsNullOrEmpty(b.topname))//规则类
        {
            if (b.topname == "Shield")//护盾：完全吸收本次伤害
            {
                r.value = 0f;
                r.intercepted = true;
                b.Tickcount--;
                Debug.Log("[规则] 护盾吸收伤害，剩余 " + b.Tickcount + " 次");
                return;
            }
            if (b.topname == "Revive")//复活：拦截死亡并按比例恢复血量
            {
                r.value = MAX_HP * 0.5f;
                r.intercepted = true;
                clearBuff(b);
                Debug.Log("[规则] 死亡被拦截，复活成功");
                return;
            }
        }
        /* ===== 附魔类 + effectToTarget：子buff不给携带者自己，而是给"事件对方" ===== */
        if (b.effectToTarget && b.buffType == BuffType.Enchantment)
        {
            if (evt == BuffTriggerType.OnHurt || evt == BuffTriggerType.OnDeath)
            {
                //受击/死亡：source 就是打我(杀我)的人，立刻把子buff挂到他身上(荆棘/反伤)
                ApplySonBuffsTo(b, source);
                return;//子buff已经处理完，必须 return，否则下面的 ApplyBuffEffect 会再挂一份到自己身上
            }
            if (evt == BuffTriggerType.OnAttack)
            {
                //攻击：命中谁才给谁，先攒进临时列表，等攻击特效产生时整体交过去
                collectingHitBuffs = true;
                ApplyBuffEffect(b);
                collectingHitBuffs = false;
                return;
            }
        }

        // 普通 buff：直接应用效果
        ApplyBuffEffect(b);
    }

    /* ===== 把附魔的子buff挂到别人身上（受击反击用） ===== */
    private void ApplySonBuffsTo(Buff enchant, GameObject target)
    {
        if (enchant == null || enchant.sonbuff == null) return;//buff为空
        if (target == null || target == gameObject) return;//没有目标，或者目标就是自己，不做处理
        interfacedamagehp targetcode = target.GetComponent<interfacedamagehp>();
        if (targetcode == null) return;
        for (int idx = 0; idx < enchant.sonbuff.Count; idx++)
            targetcode.addbuff(enchant.sonbuff[idx].CloneBuff());//每个目标一份独立副本，状态互不影响
    }
    /* ===== 结束判定：返回 true 表示已结束并已从列表移除 ===== */
    public bool checkbuffEndtype(Buff buff)
    {

        if (buff.isPermanent == true) return false;//为永久天赋
        bool ended = false;

        switch (buff.endType)
        {
            case BuffEndType.CountLimit://次数型：次数用完即结束
                ended = buff.Tickcount <= 0;
                break;

            case BuffEndType.TimeLimit://时间型：到期即结束
                ended = Time.time >= buff.NextendTime;
                break;

            case BuffEndType.Hybrid://混合型：任一满足即结束
                ended = buff.Tickcount <= 0 || Time.time >= buff.NextendTime;
                break;
        }

        if (ended)//如果到结束标准,进行删除
        {
            clearBuff(buff);
            return true;
        }
        return false;
    }
    public void ApplyBuffEffect(Buff buff)//使用buff的效果,进行一次触发判断，未激活主动激活,已经激活的判断是否已经到触发时间
    {
       
        switch (buff.buffType)
        {
            case BuffType.StatModifier:
                // 【数值类】：直接把数值加到面板上
                if (buff.buffStatType == BuffStatType.MoveSpeed)
                {
                    if (buff.buffModifierType == BuffModifierType.Flat)
                        ActualmoveSpeed += buff.buffnum;
                    else
                        MovespeedBonus += buff.buffnum;
                }
                else if (buff.buffStatType == BuffStatType.Attack)
                {
                    if (buff.buffModifierType == BuffModifierType.Flat)
                        ActualAttack += buff.buffnum;
                    else AttackBonus += buff.buffnum;
                }
                else if(buff.buffStatType==BuffStatType.AttackSpeed)
                {
                    
                        AttackspeedBonus += buff.buffnum;//攻速
                    
                }
                else if (buff.buffStatType == BuffStatType.CritRate)
                {
                    
                        CritRateBonus += buff.buffnum;//暴击
                    
                }
                else if (buff.buffStatType == BuffStatType.Defense)
                {
                    if (buff.buffModifierType == BuffModifierType.Flat)
                        ActualDefense += buff.buffnum;
                    else DefenseBonus += buff.buffnum;
                }
                else if (buff.buffStatType == BuffStatType.HP && buff.buffnum > 0)
                {
                    // 如果是中毒扣血
                    if (buff.buffModifierType == BuffModifierType.Flat)
                        HP -= buff.buffnum;
                    else HP -=buff.buffnum*ActualMAX_HP;
                    if (HP < 0) HP = 0;
                    NewUIHPTP();
                    Debug.Log($"[使用] 扣血 {buff.buffnum}");
                }
                break;

            case BuffType.Control:

               if(buff.controlFlag==ControlFlag.Action)//禁用一且需要进行的动作(可以理解为眩晕)
                {
                    /*攻击打断，移动打断,技能施法打断,动画打断(应该专门做一个函数去处理这种情况)*/
                    buffmanager.AddTag("DisableAction");//添加标签
                    InterruptAction();//立刻打断当前正在进行的动作
                }
              else if (buff.controlFlag == ControlFlag.Attack)
                {
                    /*一般不做处理,注意已经进行的普工将不再被打断，如果需要打断，请进行动作处理*/
                    buffmanager.AddTag("DisableAttack");//添加一个禁止攻击的标签
                }
              else if (buff.controlFlag == ControlFlag.Jump)
                {
                    /*禁止跳跃*/
                    buffmanager.AddTag("DisableJump");//添加一个禁止跳跃的标签
                }
               else if(buff.controlFlag==ControlFlag.Move)
                {
                    buffmanager.AddTag("DisableMove");
                }
                else if (buff.controlFlag == ControlFlag.Skill)
                {
                    buffmanager.AddTag("DisableSkill");
                }
                else if (buff.controlFlag == ControlFlag.Turn)
                {
                    buffmanager.AddTag("DisableTurn");
                }
                break;
            case BuffType.Special:
              /*进行特殊效果的处理，比如就要霸体删除那些控制效果,因为在霸体进来时已经添加了标签，需要在进来时进行修改*/
               
                break;
            case BuffType.Enchantment://附魔：触发型载体，执行时把子 buff 的副本挂到身上
                if (buff.sonbuff != null)
                {
                    for (int i = 0; i < buff.sonbuff.Count; i++)
                    {
                        Buff son = buff.sonbuff[i].CloneBuff();//必须克隆，避免共享同一个子buff实例
                        if (collectingHitBuffs) pendingHitBuffs.Add(son);//本次攻击要打给目标，先攒进临时列表
                        else addbuff(son);//否则照旧挂到自己身上
                    }
                }
                break;
            case BuffType.Absolute:
                // 【绝对类】：比如直接秒杀
                HP = 0;
                NewUIHPTP();
                died();
                break;
        }
       
    }
    public void DelBuffEffect(Buff buff)
    {
        switch (buff.buffType)
        {
            case BuffType.StatModifier:
                // 【数值类】：把加上的数值原路扣回来（注意不用管 HP）
                if (buff.buffStatType == BuffStatType.MoveSpeed)
                {
                    if (buff.buffModifierType == BuffModifierType.Flat)
                        ActualmoveSpeed -= buff.buffnum;
                    else
                        MovespeedBonus -= buff.buffnum;
                }
                else if (buff.buffStatType == BuffStatType.Attack)
                {
                    if (buff.buffModifierType == BuffModifierType.Flat)
                        ActualAttack -= buff.buffnum;
                    else
                        AttackBonus -= buff.buffnum;
                }
                else if (buff.buffStatType == BuffStatType.AttackSpeed)
                {
                    AttackspeedBonus -= buff.buffnum;
                }
                else if (buff.buffStatType == BuffStatType.CritRate)
                {
                    CritRateBonus -= buff.buffnum;
                }
                else if (buff.buffStatType == BuffStatType.Defense)
                {
                    if (buff.buffModifierType == BuffModifierType.Flat)
                        ActualDefense -= buff.buffnum;
                    else
                        DefenseBonus -= buff.buffnum;
                }
                // 【重点】：HP（中毒/流血）属于已发生的动作结算，无需任何回滚！
                break;

            case BuffType.Control:
                // 【控制类】：移除对应的禁止标签，恢复玩家操作
                if (buff.controlFlag == ControlFlag.Action)
                {
                    //因为 Action 是直接打断当前动作，Buff结束时自动就恢复了

                    if(isattack==true)
                    {

                    }
                    /*写上解除....一些状态*/
                    buffmanager.RemoveTag("DisableAction");//
                    Debug.Log("[清理] 解除强制打断状态");
                }
                else if (buff.controlFlag == ControlFlag.Attack)
                {
                    buffmanager.RemoveTag("DisableAttack");
                }
                else if (buff.controlFlag == ControlFlag.Jump)
                {
                    buffmanager.RemoveTag("DisableJump");
                }
                else if (buff.controlFlag == ControlFlag.Move)
                {
                    buffmanager.RemoveTag("DisableMove");
                }
                else if (buff.controlFlag == ControlFlag.Skill)
                {
                    buffmanager.RemoveTag("DisableSkill");
                }
                else if (buff.controlFlag == ControlFlag.Turn)
                {
                    buffmanager.RemoveTag("DisableTurn");
                }
                break;

            case BuffType.Special:
                // 【特殊类】：标签的移除已经由 BuffManager 内部自动处理了
                // 这里只需处理视觉表现（比如关闭霸体的发光特效、无敌的残影）
                if (buff.topname == "SuperArmor")
                {
                    Debug.Log($"[清理] 霸体状态结束");
                    // 关闭发光特效
                }
                else if (buff.topname == "Invincible")
                {
                    Debug.Log($"[清理] 无敌状态结束");
                    // 恢复正常透明度
                }
                break;

            case BuffType.Enchantment:
                // 【附魔类】：附魔过期后，武器不再附加属性
                // 子Buff的生成逻辑在攻击时判断，这里只需要移除武器特效
                Debug.Log($"[清理] 附魔 {buff.buffname} 消散");
                break;

            case BuffType.Absolute:
                // 绝对效果（比如秒杀），人都死了不用清理
                break;
        }

        // 如果是会影响最大生命值或当前生命值的 Buff，清理后强制刷新一次 UI 面板
        // （防止因为上限改变导致当前血量显示异常）
        NewUIHPTP();
    }

    //效果设置

    //眩晕
    //抓取
    //击飞
    //短暂受击
    //伤害特效
    //负面buff(灼烧，中毒，持续伤害)

    
}
