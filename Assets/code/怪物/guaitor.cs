using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class guaitor : MonoBehaviour, interfacedamagehp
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
    public SpriteRenderer sprite;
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
    
    public bool issetdircetion = true;
    public Animator anim;//动画器控制参数
    public LayerMask groundLayer;//地面层
    public bool isground=false;//检测是否在地面
    public GameObject attackprefab;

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
    }
    public  void Start()
    {
        lives = true;
        startposition = new Vector2(transform.position.x, transform.position.y);
        dietime = 1f;//死亡时间设置为1秒，根据死亡动画播放时间进行设置
        leftdirection = false;//设置默认方向为右
        sprite = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        movespeed = 2f;
        xspeed = 1f;
        movelong = 2.5f;
        isattack = true;
    }

    // Update is called once per frame
    void Update()
    {
        if (lives)
        { 
            groundcheck();
           
           if(isground) automove();//当在地面的时候进行移动攻击等函数
            if (issetdircetion) directionfan();//调整方向
        }
        //  Physics2D.OverlapBox(centert, new Vector2(w, h), 0, groundLayer);
       
    }
    public void groundcheck()
    {
        float boxwidth = 1f;
        float boxheight = sprite.bounds.size.y + 0.5f;//地面检测
        Vector2 centert = new Vector2(transform.position.x, transform.position.y);
        isground = Physics2D.OverlapBox(centert, new Vector2(boxwidth, boxheight), 0f, groundLayer);
       // print("是否在地面:" + isground);
    }
 
    public float findhp(float hp)
    {
        return hp;
    }
    public bool automovecheck()//检测敌人是否在追击范围
    {
        float boxwidth = 20f;
        float boxheight = sprite.bounds.size.y + 0.5f;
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
    public void directionfan()
    {

        sprite.flipX = leftdirection;
    }
    public virtual bool attackcheck()//检测是否在攻击范围
    {
        //攻击检测框，包含自身
        float boxwidth = 2f;
        float boxheifht = sprite.bounds.size.y;
        float sizeoffest = 0f;
        Vector2 centert = new Vector2(transform.position.x, transform.position.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(centert, new Vector2(boxwidth, boxheifht), sizeoffest, dir);
        if (hits.Length == 0) return false;


        //产生攻击，设置攻击时间



        return true;


    }
    public void automove()//包含自动追击敌人，和默认左右移动，自动返回出生点
    {

        if (attackcheck())
        {
            //设置攻击时间，调整攻击冷却，播放攻击动画，设置部分参数
            //  anim.SetBool("move", false);

            if (isattack)
            {
                //可写步骤1  与普通函数调用相同
                isattack = false;
                issetdircetion = false;//将方向固定不允许调整方向
                anim.SetBool("move", false);
                anim.SetBool("attack", true);
                xspeed = 0.1f;
                //产生特效由怪物调用
               // ResetAttack();

            }
        }
        else if (anim.GetBool("attack")==false&&automovecheck())//
        {
            anim.SetBool("move", true);
            rb.velocity = new Vector2(xspeed * movespeed * (leftdirection ? -1 : 1), rb.velocity.y);

            print("追击");
        }
        else
        {
            anim.SetBool("move", false);
        }

    }
    public virtual void addAttackEffect()//1.6f,0.05f
    {

        

    }
    public void changedirection()
    {

    }
    public void delectplant()
    {
        //如果怪能产生子物体则重新考率
       
        Destroy(gameObject, dietime);//死亡动画播放完后删除自己
    }
    public void OnDestroy()
    {
        if(GameData.gamedata!=null)//出现情况:结束游戏时，gamedata物体可能会先一步删除
         GameData.gamedata.clearguaitor();//删除怪物的索引少一个
    }
    public void ResetAttack()//设置攻击
    {
       
        // 等待攻击动画播放完毕


        //步骤二
        // 重置攻击状态
        anim.SetBool("attack", false);
        xspeed = 1;//减速系数重设为1
        //print("设置减速成功");
       endfan();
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
    {   StopAllCoroutines();//停止所有协程
        anim.SetBool("move", false);
        anim.SetBool("attack", false);
        
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;  // 不再受重力影响
        }
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();//找到所有自己和子物体的2d碰撞体
        foreach (Collider2D col in colliders)
        {
            col.enabled = false;
        }
        //
    } 
    //接口实现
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
        if (damage >= hp)//伤害造成击杀
        {
            hp = 0;
            lives = false;//设置生命状态 
            
            
            attacker.GetComponent<interfacedamagehp>().addLevelexp(diedexp,Level);//将死亡的后的经验给击杀者
            attacker.GetComponent<interfacedamagehp>().addgold(Gold);//给予金币
            
            died();//设置死亡参数
            delectplant();//死亡动画后删除,如果立刻删除后触发不了吸血效果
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

    void interfacedamagehp.addbuff(Buff newbuff)
    {
        throw new System.NotImplementedException();
    }
}
