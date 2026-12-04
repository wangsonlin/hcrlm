using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class guaitor : AnimController, interfacedamagehp
{
    // Start is called before the first frame update
    public bool lives;//存活状态
    public int Level=1;//等级
    public float MAX_HP = 100f;
    public float hp;
    public int counthp = 0;//金币
    public int diedexp=10;//击杀者可获得的经验
    public int Gold;//击杀者可获得的金币
    public float attackanimtime=1f;//攻击动画播放时间
    public float afterattackanimtime;//子弹类:0f,近距离类根据动画产生攻击时间，而产生,在攻击动画播放后第attackanimtime秒产生
    public float attackeffectanimtime;//攻击特效动画播放时间
    public float nextattacktime = 1f;//攻击后的冷却
    public float Attack=60f;//基础伤害
    /* SpriteRenderer 已上移到 AnimController（名称为 spriteRenderer），龙骨下为空 */
   public bool leftdirection;//动画默认方向为向右
   public Vector2 startposition;//记录出生点，初始化时获取
    public TP hpcode;
    public LayerMask friend;
    public LayerMask dir;
    public float dietime;//用记录死亡动画的播放时间，初始化设置
    public float movelong;//设置可移动距离，2.5f
    public float movespeed;//设置移动速度 2f
    public float xspeed;//设置移动系数,用于减速
    public Rigidbody2D rb;//刚体组件
    public bool moveanim;//动画器控制参数
    public bool isattack;//当值为真时，允许攻击
    public Buffmanager buffmanager;
    [System.NonSerialized] public List<Buff> pendingHitBuffs = new List<Buff>();//本次攻击要施加给目标的buff临时列表，攻击特效产生时整体交给特效
    private bool collectingHitBuffs = false;//正在把附魔的子buff收集进 pendingHitBuffs

    /* ===== 主干线状态 =====
       AnimState 枚举定义在 AnimController 里，取值和 group2.controller 的 int 参数 x 一致。
       播放/变速/强制/过渡/事件全部由基类统一处理。 */

    /* 过渡优先级判断 */
    protected override bool AnimIsDead() { return lives == false; }//死亡后不再切换动画
    protected override bool AnimIsControlled() { return buffmanager != null && (buffmanager.HasTag("DisableAction") || Time.time < knockbackUntil); }//受击控制中 / 击退中
    protected override bool AnimIsSkill() { return false; }//怪物暂时没有技能动画
    protected override bool AnimIsAttacking() { return curAnim == AnimState.Attack; }//攻击动画还没收尾
    protected override bool AnimWantsMove() { return wantsMove; }//本帧是否要移动，由 autoAIAction 提前算好
    protected override void OnAttackEffectEvent() { addAttackEffect(); }//产生攻击特效(子弹类在子类里重写 addAttackEffect)
    protected override void OnAttackEndEvent() { StartCoroutine(DelayResetAttack()); }//restattack：攻击动画播完，重置攻击冷却

    /* 龙骨是在自己的动画更新循环里回调帧事件的，如果在这里直接 ResetAttack()，
       里面 PlayAnim 会再改一次动画状态，等于在遍历动画的过程中改动画。
       所以延后一帧，等这一轮龙骨更新结束再重置。 */
    IEnumerator DelayResetAttack()//攻击结束设置
    {
        yield return null;//等一帧，等这一轮龙骨更新结束
        if (lives == false) yield break;//已经死了，不用收招
        if (AnimIsControlled()) yield break;//受击控制中，交给 InterruptAction 处理
        if (curAnim != AnimState.Attack) yield break;//状态已经被别的动作顶掉，不覆盖它
        ResetAttack();
    }

    /* 攻击是多段动画状态：x=3 时由 attacknum 选到 attack1~4(龙骨侧是 attack+pos)。
       其它主干状态都只有 1 个动画，pos 恒为 0。 */
    protected override string PosParamName(AnimState s) { return s == AnimState.Attack ? "attacknum" : null; }

    /* ===== 连击 =====
       combocount 记录当前连击数：0 = 还没攻击过，1..MaxCombo 表示第几段。
       攻击动画按它去选具体那一段，其余主干状态一律传 0。 */
    public int combocount = 0;//当前连击数
    public int MaxCombo = 1;//最大连击数：普通怪只有一段，boss 后续动画没做也先设 1

    private bool wantsMove = false;//本帧 automovecheck 的结果，避免一帧内重复做物理检测

    /* 怪物自己的优先级：攻击在 autoAIAction 的触发点播放，这里只负责回主干 */
    public override void UpdateAnimTransition()//每帧动画刷新处理
    {
        if (AnimIsDead()) return;
        if (AnimIsControlled()) return;
        if (AnimIsAttacking()) return;
        if (AnimWantsMove()) { PlayAnim(AnimState.Move); return; }
        PlayAnim(AnimState.Idle);
    }
    public bool issetdircetion = true;
    /* Animator 字段已上移到 AnimController（名称为 animator），Awake 里由 AddAnimListener 自动补全 */
    public LayerMask groundLayer;//地面层
    public bool isGrounded=false;//检测是否在地面
    public GameObject attackprefab;
    public float knockbackUntil = 0f;//击退结束时间，这段时间内不接管刚体速度，让冲量自己衰减

    public float Defense = 10f;//防御力
    public float ArmorBreak = 0f;//破甲,攻击时无视部分护甲值
    public float Restorehp = 0f;//每秒恢复血量
    public float Restoretp = 0f;//每秒恢复能量

    public float ArmorBreakBonus = 0f;//破除百分比护甲值
    public float AttackBonus = 0f;//伤害系数
    public float AttackspeedBonus = 0f;
    public float MovespeedBonus = 0f;//
    public float MaxhpBonus = 0f;//
    public float MaxtpBonus = 0f;
    public float CritRateBonus = 0f;//暴击
    public float DefenseBonus = 0f;//防御加成
    public float CD = 0f;//技能冷却
    public float RestorehpBonus = 0f;//每次恢复血量
    public float RestoretpBonus = 0f;//每次恢复能量
    public float RestoretimeBonus = 0f;//触发触发时间
    public float LS = 0f;//吸血
    public void Awake()
    {
        GameData.gamedata.guaitorsnum++;
        hp = MAX_HP;
        hpcode.Maxtp = MAX_HP;
        buffmanager = new Buffmanager();
        AddAnimListener();//注册动画事件监听(同时补全 animator / dbanimator 引用)
    }
    public  void Start()
    {
        lives = true;
        startposition = new Vector2(transform.position.x, transform.position.y);
        dietime = 1f;//死亡时间设置为1秒，根据死亡动画播放时间进行设置
        leftdirection = false;//设置默认方向为右
        spriteRenderer = GetComponent<SpriteRenderer>();//龙骨下为空，走基类的龙骨分支
        rb = GetComponent<Rigidbody2D>();
        //animator 由基类 AddAnimListener 自动补全
        movespeed = 2f;
        xspeed = 1f;
        movelong = 2.5f;
        isattack = true;
        Invoke("RefreshVisualSize", 0.05f);//在0.05f秒后调用名字为RefreshVisualSize的函数;龙骨网格生成后再取一次视觉宽高,防止龙骨网格还未生成时获取出错
    }

    // Update is called once per frame
    void Update()
    {
        if (lives)
        { 
            groundcheck();//地面检测
          readbuff(); 
           
           
            if (isGrounded != GetBoolParam("isground"))//如果当前帧与动画里的帧率不一样
            {
                SetBoolParam("isground", isGrounded);
                //  print(isGrounded);
            }

            autoAIAction();//自动操作
            if (issetdircetion) directionfan();//调整方向
        }
        //  Physics2D.OverlapBox(centert, new Vector2(w, h), 0, groundLayer);
       
    }
    public void OnDestroy()
    {
        if (GameData.gamedata != null)//出现情况:结束游戏时，gamedata物体可能会先一步删除
            GameData.gamedata.clearguaitor();//删除怪物的索引少一个
        RemoveAnimListener();//物体被删除时清掉动画事件监听
    }
    public void groundcheck()
    {
        float boxwidth = 1f;
        float boxheight = GetVisualHeight() + 0.5f;//地面检测
        Vector2 centert = new Vector2(transform.position.x, transform.position.y);
        isGrounded = Physics2D.OverlapBox(centert, new Vector2(boxwidth, boxheight), 0f, groundLayer);
       // print("是否在地面:" + isground);
    }
 
    public float findhp(float hp)
    {
        return hp;
    }
    public bool automovecheck()//检测敌人是否在追击范围
    {
        if (buffmanager.HasTag("DisableMove")) return false;//如果有禁止移动标签

        float boxwidth = 20f;
        float boxheight = GetVisualHeight() + 0.5f;
        float sizeoffest = 0f;
        Vector2 centert = new Vector2(transform.position.x, transform.position.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(centert, new Vector2(boxwidth, boxheight), sizeoffest, dir);
        if (hits.Length == 0) return false;//如果发现没有检测目标返回false

        //优先追击最近距离单位，默认使用x轴下最近距离追击,
        float width = boxwidth + 0.1f;//记录绝对距离，默认使用盒子大小一半多一点
        float xd = 0;
        foreach (Collider2D hit in hits)
        {
            //获取被检测目标图层物体的位置
            Vector2 position = new Vector2(hit.transform.position.x, hit.transform.position.y);//此时transform.position 是世界坐标,localposition是相对于父节点的坐标

            if (Mathf.Abs(xd = position.x - transform.position.x) < width)//当获取到距离更小的物体
            {
                //  print(""+position.x);
                //  print("敌人:"+position.x);
                if (position.x < transform.position.x) leftdirection = true;//计算双方位置大小判断移动方向
                else leftdirection = false;//
                width = Mathf.Abs(position.x - transform.position.x);//将获取到的新距离重新付给width
            }

        }

        return true;
    }
    public void directionfan()//方向调整
    {

        SetFlip(leftdirection);//帧动画翻精灵，龙骨翻骨架
    }
    public virtual bool attackcheck()//检测能否在攻击范围
    {
        //攻击检测框，包含自身
        

        float boxwidth = 2f;
        float boxheifht = GetVisualHeight();//获取高度
        float sizeoffest = 0f;
        Vector2 centert = new Vector2(transform.position.x, transform.position.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(centert, new Vector2(boxwidth, boxheifht), sizeoffest, dir);
        if (hits.Length == 0) return false;


        //产生攻击，设置攻击时间



        return true;


    }
    public void autoAIAction()//包含自动追击敌人，和默认左右移动，自动返回出生点
    {
        if (AnimIsDead()) return;//死亡后不再有任何动作
        if (AnimIsControlled()) return;//禁止一切形式的动作 / 击退期间不接管速度

        /*【触发】攻击：条件满足时在这里立刻播放动画，过渡函数不负责它*/
        if (attackcheck() && buffmanager.HasTag("DisableAttack")==false)//攻击范围检查为true且没有控制标签
        {
            if (isattack)
            {
                //进入新一次攻击前，先清空上一次攻击遗留的临时buff列表
                pendingHitBuffs.Clear();
                //【即时型事件】攻击时：标了 effectToTarget 的附魔子buff会被收进 pendingHitBuffs
                DispatchBuffEvent(BuffTriggerType.OnAttack, 0f, gameObject);

                isattack = false;//将攻击设置为false，代表此时正在攻击
                issetdircetion = false;//将方向固定不允许调整方向
                xspeed = 0.1f;
                combocount++;//连击数+1
                if (combocount > MaxCombo || combocount < 1) combocount = 1;//超过最大连击回到第一段
                PlayAnim(AnimState.Attack, combocount);//主干线：进入攻击第 combocount 段
            }
            return;//攻击范围内不接管移动，保持原行为
        }

        wantsMove = automovecheck();//检查能否移动(顺带算出朝向，一帧只算一次)
        UpdateAnimTransition();//回主干线：移动 / 待机

        if (curAnim == AnimState.Move)//如果当前状态为移动状态，加一个速度
        {
            rb.velocity = new Vector2(xspeed * movespeed*(1+MovespeedBonus) * (leftdirection ? -1 : 1), rb.velocity.y);
            print("追击");
        }
    }
    public virtual void addAttackEffect()//攻击特效产生;子类继承具体实现
    {

        

    }
    public void changedirection()//后续可考虑删除
    {

    }
    public void delectplant()
    {
        //如果怪能产生子物体则重新考率
       
        Destroy(gameObject, dietime);//死亡动画播放完后删除自己
    }
    public void ResetAttack()//设置攻击
    {
       
        // 等待攻击动画播放完毕


        //步骤二
        // 重置攻击状态
        PlayAnim(AnimState.Idle);//攻击收尾，回主干线待机
        xspeed = 1;//减速系数重设为1
        //print("设置减速成功");
       endfan();//开启结束调整
        StartCoroutine(setattack());//开启携程
    
    }
   
    public IEnumerator  setattack()//设置攻击冷却,怪物特效结束尾部调用
    {
        yield return new WaitForSeconds(nextattacktime);//一秒后重新设置冷却
       
        isattack = true;
    }
    
    public virtual void endfan()//攻击收尾
    {
        //等待攻击动画结束,删除攻击特效
        
        issetdircetion = true;//攻击动画结束后运行调整方向
       // Destroy(effect);
        
    } 
    public void died()
    {
        StopAllCoroutines();//停止所有协程
        SetAnimSpeed(1f);//复位动画速度
        ForcePlayAnim(AnimState.Die);//强制进入死亡状态，绕过过渡图

        /* 刚体和碰撞体全部保留：
           不再把速度清零、不再切成 Kinematic、不再禁用碰撞体。
           尸体保持死亡那一刻的速度，靠惯性和重力自然飞出去，
           并且继续和地面/墙碰撞；尸体也不再接收新的击退力(见 AttackEffect.check)。 */
    }
    //接口实现
    /* ===== 强制打断：停掉正在播放的动画、正在跑的协程、身上的速度；
       已经产生的攻击特效不做处理，让它自己播完 ===== */
    public void InterruptAction()
    {
        //1. 关掉正在播放的动画，回主干线待机
        SetAnimSpeed(1f);//防止动画播放过快
        ForcePlayAnim(AnimState.Hurt);//强制进入受击状态，绕过过渡图

        //2. 停掉协程里的动作处理(目前只有攻击冷却 setattack)，停完立刻重新计时；
        //   否则 isattack 再也不会变回 true，打断一次怪物就永远不攻击了
        StopAllCoroutines();
        isattack = false;
        StartCoroutine(setattack());//重新开始攻击冷却计时

        //3. 复位状态
        xspeed = 1f;//减速系数复位
        combocount = 0;//连击归零，下次从第一段开始
        issetdircetion = true;//允许重新调整朝向
    }

    /* ===== 击退：先清掉怪物自身速度，再按方向施加力速度 ===== */
    public void Knockback(Vector3 direction, float force)
    {
        if (rb == null || force == 0f) return;
        Vector2 dir = new Vector2(direction.x, direction.y);//2d游戏，z轴方向恒为0
        if (dir.sqrMagnitude < 0.000001f) return;//没有方向就不推
        rb.velocity = Vector2.zero;//先清掉自身速度，否则原有惯性会抵消掉击退
        rb.velocity = dir.normalized * force;//再施加力速度
        knockbackUntil = Time.time + 0.25f;//这0.25秒内移动逻辑不覆盖速度，否则横向击退看不见
    }

    public float TakeDamage(float damage, float ArmorBreak ,GameObject attacker)
    {
        if(lives==false)
        {
            print("目标已经死亡");
            return 0;
        }

        float Dfensenum = Defense * (1f + DefenseBonus) - ArmorBreak;
        if (Dfensenum < 0f) Dfensenum = 0f;//如果防御被减到负数，都按0处理
        damage -= Dfensenum;
        if (damage <= 0)
            damage = 1;//最低单次受到1点生命扣除
        counthp++;

        //【即时型事件】受击：护盾等规则在此吸收或修改伤害
        BuffEventResult hurt = DispatchBuffEvent(BuffTriggerType.OnHurt, damage, attacker);
        damage = hurt.value;
        if (hurt.intercepted)
        {
            hpcode.addfan(hp);//血量不变，仅刷新显示
            return 0f;//伤害被完全吸收，攻击者拿不到经验金币和吸血
        }

        if (damage >= hp)//伤害造成击杀
        {
            //【即时型事件】死亡：复活类规则在此拦截死亡
            BuffEventResult death = DispatchBuffEvent(BuffTriggerType.OnDeath, 0f, attacker);
            if (death.intercepted)
            {
                hp = death.value;
                if (hp > MAX_HP) hp = MAX_HP;
                lives = true;
                hpcode.addfan(hp);
                return damage;
            }

            hp = 0;
            lives = false;//设置生命状态 
            
            
            attacker.GetComponent<interfacedamagehp>().addLevelexp(diedexp,Level);//将死亡的后的经验给击杀者
            attacker.GetComponent<interfacedamagehp>().addgold(Gold);//给予金币
            
            died();//设置死亡参数
            delectplant();//死亡动画后删除,如果立刻删除后触发不了吸血效果(可以考虑后续在动画事件触发调用)
        }
        else
        hp -= damage;//扣血

        hpcode.addfan(hp);//刷新血条变化
        print("第" + counthp + "调用");
        print("怪剩余:" + hp);
        attacker.GetComponent<interfacedamagehp>().DamageLS(damage);//返回实际的伤害值,调用伤害造成者吸血效果
        return damage;
    }
    public float DamageLS(float finalDamage)//伤害吸血
    {
        //怪物目前不触发，后续可考虑
        return 0;
    }
   public void addLevelexp(int num,int Level)//经验增加
    {

    }
   public void addgold(int gold)//金币增加
    {

    }

  public  float findArmorBreak()
    {

        return ArmorBreak;
    }

   public virtual void setroleanimspos(int n)
    {
       // throw new System.NotImplementedException();
    }

   public virtual void Resetroleanimpos()
    {
       // throw new System.NotImplementedException();
    }
    public void NewUIHPTP()
    {
        hpcode.addfan(hp);//刷新血条变化
    }
    public void addbuff(Buff newbuff)
    {
        if (buffmanager.IsBuffResisted(newbuff))//如果当前buff会被抵消
        {
            return;//不进行处理
        }
        if (buffmanager.AddBuff(newbuff) == true) return;//记录新buff,如果返回值为真代表重名处理成功,否则代表为新的buff且已经记录
        //【修复】初始化时间戳。NextendTime 默认 0，不设置会被判定为已过期当场清除
        newbuff.NextendTime = Time.time + newbuff.AllLiveTime;
        //瞬发类型考虑(控制类可能，特殊类也可呢),然后再更具不同类型进行考虑,立刻执行这个效果,如果是免疫的直接清除
        if (newbuff.isInstant)//如果是瞬发
        {
            if (newbuff.buffType == BuffType.Special)
            {
                handleSpecial();//进行一次循环判断该标签是否会抵消部分已经有的buff
            }
            else if (CheckTimeTrigger(newbuff))//检查触发时间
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
    public void handleSpecial()//处理特殊情况buff的抵消原有buff
    {
        for (int i = buffmanager.activeBuffs.Count - 1; i >= 0; i--)
        {
            if (buffmanager.IsBuffResisted(buffmanager.activeBuffs[i]))//循环判断buff是否会被已经拥有的标签抵消
            {
                clearBuff(buffmanager.activeBuffs[i]);
            }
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

            if (b.triggerType == BuffTriggerType.None && CheckTimeTrigger(b))/*无条件类型且到触发时间*/
            {
                ApplyBuffEffect(b);//执行效果
                // 按结束类型消耗：次数型/混合型每次触发减一次，时间型不变
                if (b.endType == BuffEndType.CountLimit || b.endType == BuffEndType.Hybrid)
                    b.Tickcount--;
            }
            if (checkbuffEndtype(b)) continue;//已结束并移除，不再刷新面板
        }
       // Actualstats();//数值刷新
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
            FireBuff(b, ref r, source,b.triggerType);//按 buff 类型执行对应效果

            // FireBuff 里可能已经移除了这个 buff，避免对已移除对象重复清理
            if (buffmanager.activeBuffs.Contains(b))
                checkbuffEndtype(b);

        }

       // if (enableBuffTest) Debug.Log("[事件] " + evt + " 匹配 " + matched + " 个，触发 " + firedNames + (r.intercepted ? "（已拦截）" : ""));
        return r;
    }

    /* ===== 统一执行入口：按 buff 类型决定怎么"做事" ===== */
    private void FireBuff(Buff b, ref BuffEventResult r, GameObject source, BuffTriggerType evt)//只有特殊buff下的部分buff需要处理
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
        if (enchant == null || enchant.sonbuff == null) return;
        if (target == null || target == gameObject) return;//没有目标，或者目标就是自己，不做处理
        interfacedamagehp targetcode = target.GetComponent<interfacedamagehp>();
        if (targetcode == null) return;
        for (int idx = 0; idx < enchant.sonbuff.Count; idx++)
            targetcode.addbuff(enchant.sonbuff[idx].CloneBuff());//每个目标一份独立副本，状态互不影响
    }
    
    /* ===== 结束判定：返回 true 表示已结束并已从列表移除 ===== */
    public bool checkbuffEndtype(Buff buff)
    {
        if (buff.isPermanent == true)return false;//为永久天赋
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
                        movespeed += buff.buffnum;
                    else
                        MovespeedBonus += buff.buffnum;
                }
                else if (buff.buffStatType == BuffStatType.Attack)
                {
                    if (buff.buffModifierType == BuffModifierType.Flat)
                        Attack += buff.buffnum;
                    else AttackBonus += buff.buffnum;
                }
                else if (buff.buffStatType == BuffStatType.AttackSpeed)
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
                        Defense += buff.buffnum;
                    else DefenseBonus += buff.buffnum;
                }
                else if (buff.buffStatType == BuffStatType.HP && buff.buffnum > 0)
                {
                    // 如果是中毒扣血
                    if (buff.buffModifierType == BuffModifierType.Flat)
                        hp -= buff.buffnum;
                    else hp -= buff.buffnum * MAX_HP;
                    if (hp < 0) hp = 0;
                    NewUIHPTP();
                    Debug.Log($"[使用] 扣血 {buff.buffnum}");
                }
                break;

            case BuffType.Control:

                if (buff.controlFlag == ControlFlag.Action)//禁用一且需要进行的动作(可以理解为眩晕)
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
                else if (buff.controlFlag == ControlFlag.Move)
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
                hp = 0;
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
                        movespeed -= buff.buffnum;
                    else
                        MovespeedBonus -= buff.buffnum;
                }
                else if (buff.buffStatType == BuffStatType.Attack)
                {
                    if (buff.buffModifierType == BuffModifierType.Flat)
                        Attack -= buff.buffnum;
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
                        Defense -= buff.buffnum;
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

                    if (isattack == true)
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
}
