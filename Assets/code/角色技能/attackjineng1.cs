using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class attackjineng1 : MonoBehaviour,intefaceattack
{
    // Start is called before the first frame update
    public GameObject owner;//此物体产生者,角色
    public string friendlate;
    public string dirlate;
    public LayerMask friend;
    public LayerMask dir;
    private SpriteRenderer spriteRenderer;  // 用于控制图片翻转
    private Animator animator;
    public BoxCollider2D box;
    float attackhp;
   public float ArmorBreak;
    public float AllTimeLive=3f;//存在周期总时间
   public float allTime=3f;//存在时间计时器
    public float lastallTime;
   public float AttackTime=0.1f;//检测攻击触发
    float atime;//攻击触发计时器
   public int  dircetion;//-1向左，1向右
   public float speed=0.15f;
   public float STime=0.02f;
    float speedtime;
    HashSet<GameObject> hashset = new HashSet<GameObject>();
    /* 技能命中要附带的数据：buff列表 / 击退方向 / 击退力，由 EffectManager 一起传进来，后续技能自己消费 */
    public List<Buff> hitBuffs = new List<Buff>();
    public Vector3 hitForceDir = Vector3.zero;
    public float hitForce = 0f;
    private void Awake()
    {
           spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        box = GetComponent<BoxCollider2D>();
    }
    void Start()
    {
     
        atime = AttackTime;//0.1秒检测一次,防止过多重复检测造成卡顿
        allTime = AllTimeLive;
        lastallTime = allTime;
        speedtime = STime;//每0.02秒可移动一次
        //当特效移动atime/STime*speed 距离,0.75f后检测一次,只有没有大过碰撞体范围就不会出现检测不到目标的情况
    }
    void   FixedUpdate()//Time.fixedDeltaTime时间变量，0.02秒单次
    {
         if(allTime<=AllTimeLive-0.3f&&lastallTime>AllTimeLive-0.3f)//切换移动动画
        {
            animator.SetBool("start",false);
            animator.SetBool("move",true);
            speedtime = 0f;//开始移动

        }
        else if(allTime<=0.3f&&lastallTime>0.3f)
        {
            animator.SetBool("move",false);
        }
        if (atime <= 0f)//触发攻击检测
        {
            check();
            atime = AttackTime;

        }
        if (speedtime<= 0f&&allTime<=AllTimeLive-0.3f)
        {
            transform.position = new Vector2(transform.position.x + dircetion * speed, transform.position.y);
            speedtime = STime;
        }
        //总生存时间和检测时间,每帧减去单帧时间
        lastallTime = allTime;//记录当前时间，为下一帧判断
        allTime -= Time.fixedDeltaTime;
        atime -= Time.fixedDeltaTime;
        speedtime -= Time.fixedDeltaTime;
      //  print(Time.deltaTime);
    }
    void SwitchAnim()//动画切换函数
    {

    }
    public void check()//碰撞检测
    {
       
        float boxwidh = box.bounds.size.x;//这个盒子在世界的实际大小
        float boxheight = box.bounds.size.y;
        float sideoffest = 0;//偏移量
        Vector2 center = new Vector2(transform.position.x, transform.position.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, new Vector2(boxwidh, boxheight), 0, dir);//检测敌人层

        if (hits == null) print("找不到敌人");
       
        foreach (Collider2D hit in hits)
        {
            GameObject root= hit.gameObject;
            if (hashset.Contains(root)) continue;

            interfacedamagehp code = hit.GetComponent<interfacedamagehp>();
            if (code!=null)
            {
               code.TakeDamage(attackhp,owner.GetComponent<interfacedamagehp>().findArmorBreak(), owner);//触发扣血,返回实际造成的伤害值
                //调用实际伤害造成者的吸血效果
                hashset.Add(root);

            }
        }
       // OnDrawGizmos();

    }

    public void setattackhp(float num)//设置伤害
    {
        attackhp = num;
    }
    public float findattackhp()//查找伤害
    {
        return attackhp;
    }
    private void OnDrawGizmos()//可视化检测范围
    {
        Vector2 center = transform.position;//中心位置

        Vector2 size = new Vector2(box.bounds.size.x, box.bounds.size.y);//大小

        float angle = 0;//旋转角度
        Gizmos.color = Color.black;//边跨颜色
        Gizmos.matrix = Matrix4x4.TRS(center, Quaternion.Euler(0, 0, angle), Vector3.one);//将属性设置给边框(位置,旋转角度,缩放)
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
    public void closeattack()//生存结束
    {
        animator.SetBool("start", false);
        animator.SetBool("move", false);
        gameObject.SetActive(false);
       // Destroy(gameObject);
    }
   public void setitem(GameObject owner, float damage, bool leftdircition, LayerMask friend, LayerMask dir, float animspeed, int comboIndex
        , List<Buff> hitBuffs, Vector3 newHitForceDir, float newHitForce)
    {
        hashset.Clear();//清空索引，防止下次攻击无法造成伤害
        this.owner = owner;
        this.attackhp = damage;
        this.friend = friend;
        this.dir = dir;
        spriteRenderer.flipX = leftdircition;//更据传递的方向选择是向左还是向右
        if (leftdircition == true)
            this.dircetion = -1;
        else
            this.dircetion = 1;

        /* 先清掉上一次残留的数据，再把本次的buff和击退直接装上 */
        this.hitBuffs.Clear();
        if (hitBuffs != null) this.hitBuffs.AddRange(hitBuffs);
        this.hitForceDir = new Vector3(newHitForceDir.x, newHitForceDir.y, 0f);//2d游戏，z轴恒为0
        this.hitForce = newHitForce;

            animator.SetBool("start", true);
        animator.SetBool("move", true);
        atime = AttackTime;//0.1秒检测一次,防止过多重复检测造成卡顿
        allTime = AllTimeLive;
        lastallTime = allTime;
        speedtime = STime;//每0.02秒可移动一次
    }
}
