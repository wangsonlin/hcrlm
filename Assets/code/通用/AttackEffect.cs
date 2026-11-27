using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
 public enum attackelect
    { 
    attack1,attack2,attack3
}

public class AttackEffect : MonoBehaviour,intefaceattack
{
    // Start is called before the first frame update
    public GameObject owner;//此物体产生者
    public string friendlate;
    public string dirlate;
    public LayerMask friend;
    public LayerMask dir;
   public SpriteRenderer spriteRenderer;  // 用于控制图片翻转
   public BoxCollider2D box;
    public float attackhp;
    public float ArmorBreak;
    public float livetime;
    public float animspeed = 1f;
    public List<Buff> prefabHitBuffs = new List<Buff>();//预制体上配置：本次攻击命中时施加给目标的buff
    [System.NonSerialized] public List<Buff> runtimeHitBuffs = new List<Buff>();//由攻击产生者在生成特效时传入的buff列表
    public Vector3 hitForceDir = Vector3.zero;//本次攻击的击退方向(2d游戏，z轴恒为0)
    public float hitForce = 0f;//本次攻击的击退力大小，0表示不击退
    Animator animator;

    HashSet<GameObject> hashset = new HashSet<GameObject>();//HashSet<T>创建一个T类型的集合，集合元素不可相同,记录已经造成伤害的目标
    private void Awake()
    {
        
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
            box = GetComponent<BoxCollider2D>();
    }
    void Start()
    {
        if (animator != null)
        {
            animator.speed = animspeed;//调整动画播放速度
        }
        
        //    Destroy(gameObject);
       // check();
        
    }

    // Update is called once per frame
    void Update()
    {
       // check();
    }
    
    public void OnEnable()
    {
        
    }
    
    public void closeattack()
    {
        animator.SetInteger("attacknum",0);//重为默认状态
        if(spriteRenderer!=null) spriteRenderer.sprite = null;//清掉残留帧,否则对象池复用时会把上一段的最后一帧闪出来
        gameObject.SetActive(false);//关闭自己,
       
       

    }
    public void setattacknumfan(int n)//通过传递的值判断执行的是第几段动画
    {

        switch(n)
        {
            case 1: attack1fan();break;
            case 2: attack2fan(); break;
            case 3: attack3fan(); break;
            case 4: attack4fan(); break;

        }
    }
    public void attack1fan()
    {

    }
    public void attack2fan()
    {

        setattackpos(0);
    }
    public void attack3fan()
    {
        setattackpos(1);
    }
    public void attack4fan()
    {

    }
    
    public void setattackpos(int n)
    {
        if(roleator.activerole==null)
        {
            return;
        }
        List<Vector3> vec=new List<Vector3>{new Vector3(3f,0,0),new Vector3(0,0.5f,0)};//通过索引来调整位置偏移量;如果角色位移发生变化，这个也需要调整
        Vector3 posoffest = vec[n];//通过函数参数，获取指定的偏移量
        attackpos(posoffest);
    }
    public void attackpos(Vector3 posoffest)
    {
        if (roleator.activerole == null)
        {
            return;
        }
        if (roleator.activerole.leftdirection == true)
        {
            posoffest = new Vector3(-1 * posoffest.x, 1 * posoffest.y, -1 * posoffest.z);
            spriteRenderer.flipX = true;   // 翻转，让朝左的图片显示为朝右
        }
        else
        {
            spriteRenderer.flipX = false;
        }
        transform.position = roleator.activerole.transform.position;//且移动到角色的位置
        transform.position = transform.position + posoffest;//加上偏移量
        Physics2D.SyncTransforms();//进行位置重置,防止系统未即使反应实时位置
        check();//检测
    }
    public void check()//碰撞检测
    {
        //  print("调用攻击"+Time.time);
       
        float boxwidh= spriteRenderer.bounds.size.x;//这个物体在世界的实际大小
        float boxheight = spriteRenderer.bounds.size.y;
        float sideoffest = 0;//偏移量
        Vector2 center = new Vector2(transform.position.x,transform.position.y);

        Collider2D[] hits =Physics2D.OverlapBoxAll(center ,new Vector2(boxwidh,boxheight),0,dir);//检测敌人层

        if (hits == null) return;

        foreach(Collider2D hit in hits)
        {
            GameObject root=hit.gameObject;//  hit.transform.root.gameObject找到最顶层父物体
            if (hashset.Contains(root)) continue;//判断此物体是否已经存在集合中,如果在跳出本次循环

            interfacedamagehp code = hit.GetComponent<interfacedamagehp>();
            if (code!=null)
            {
                float realdamage = code.TakeDamage(attackhp, owner.GetComponent<interfacedamagehp>().findArmorBreak(), owner);//触发扣血,返回告诉受伤物体，产生伤害的角色
                print("扣除血量"+attackhp);
                hashset.Add(root);//将此物体加入已经伤害过集合物体名单,防止下次重复伤害
                ApplyHitBuffs(code);//把本次攻击携带的buff施加给命中目标
                //只有真正造成伤害才施加击退：已经死亡的目标 TakeDamage 返回0，尸体不该再被推
                if (hitForce > 0f && realdamage > 0f) code.Knockback(hitForceDir, hitForce);//把击退施加给命中目标
            }
        }
    }
  
    /* ===== 本次攻击携带的buff ===== */
    public void SetHitBuffList(List<Buff> list)//由攻击产生者调用：把本次攻击要施加给目标的buff交给特效
    {
        runtimeHitBuffs.Clear();
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
            if (list[i] != null) runtimeHitBuffs.Add(list[i]);//只存引用，真正施加时再各自克隆
    }
    void ApplyHitBuffs(interfacedamagehp target)//先挂预制体配置的，再挂产生者传入的
    {
        if (target == null) return;
        ApplyHitBuffList(prefabHitBuffs, target);
        ApplyHitBuffList(runtimeHitBuffs, target);
    }
    void ApplyHitBuffList(List<Buff> list, interfacedamagehp target)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null) continue;
            target.addbuff(list[i].CloneBuff());//每个目标拿一份独立副本，状态互不影响
        }
    }

    /* ===== 本次攻击的击退 ===== */
    public void SetHitForce(Vector3 direction, float force)//由攻击产生者调用：设置本次攻击的击退方向和力
    {
        hitForceDir = new Vector3(direction.x, direction.y, 0f);//2d游戏，z轴固定为0
        hitForce = force;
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
        if(box==null)
        {
            return;
        }

        Vector2 center = transform.position;//中心位置
        
        Vector2 size = new Vector2(spriteRenderer.bounds.size.x,spriteRenderer.bounds.size.y);//大小

        float angle = 0;//旋转角度
        Gizmos.color = Color.red;//边跨颜色
        Gizmos.matrix = Matrix4x4.TRS(center, Quaternion.Euler(0, 0, angle), Vector3.one);//将属性设置给边框(位置,旋转角度,缩放)
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
    public void   mydestroy()
    {
        Destroy(gameObject, livetime);
    }

    void intefaceattack.setitem(GameObject owner, float damage,bool leftdircition,LayerMask friend, LayerMask dir, float animspeed, int comboIndex
        , List<Buff> hitBuffs, Vector3 newHitForceDir, float newHitForce)
    {
        hashset.Clear();//清空索引，防止下次攻击无法造成伤害
        this.owner = owner;
        this.attackhp = damage;
        this.friend = friend;
        this.dir = dir;
        spriteRenderer.flipX =leftdircition;//更据传递的方向选择是向左还是向右
        this.animspeed = animspeed;//调整动画的播放速度

        /* 先清掉上一次残留的数据，再把本次的buff和击退直接装上（两个 Set 内部都会先清空） */
        SetHitBuffList(hitBuffs);
        SetHitForce(newHitForceDir, newHitForce);

        if (animator != null)
        {
            int seg = Mathf.Clamp(comboIndex, 1, 4);//限制在第1~4段之间
            animator.speed = animspeed;//对象池复用时Start不会重复执行,所以这里每次都要设
            animator.Play("attack" + seg, 0, 0f);//直接播放对应段数的特效动画,避免复用残留的旧状态
            animator.SetInteger("attacknum", seg);
            /* 放在装配之后：第0帧的check会立刻执行，此时buff与击退必须已经是本次的数据 */
            animator.Update(0f);//立刻求值一次,把第0帧写进SpriteRenderer,否则这一帧会露上一段的残留画面
        }
    }
}
