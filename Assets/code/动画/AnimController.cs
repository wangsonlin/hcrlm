using System;
using System.Collections.Generic;
using DragonBones;
using UnityEngine;

/* ============================================================================
 *  统一动画控制器
 * ----------------------------------------------------------------------------
 *  角色(roleator)和怪物(guaitor)都继承本类，动画相关的代码只在这里写一次。
 *
 *  ┌─ 主干状态（标量）
 *  │    curAnim 是一个"当前位置"标量：只表示现在站在主干线的哪个位置，
 *  │    它本身不决定播哪个动画，也绝不直接拿去当动画选择依据。
 *  │
 *  └─ 动画位置（int animPos）
 *      真正决定播哪个动画的是 (状态, 动画pos)：
 *        只有一个动画的状态(待机/移动/跳跃/受击/死亡) —— pos 恒为 0
 *        有多个动画的状态(攻击/技能)                —— pos 从 1 开始
 *      同一个状态内换 pos(例如攻击 1→2→3→4 段)也属于"换动画"，
 *      因为主干状态没变、只有 pos 变了。
 *
 *  两种运行时：Unity 帧动画(Animator) 和 龙骨骨骼动画(UnityArmatureComponent)。
 *  物体创建时两个组件必然只有一个非空，所有播放/变速/事件函数都按这个前提分支。
 *
 *  对外七个函数（全部动画播放都必须走这里，其它地方不允许直接操作 animation/Animator）：
 *      PlayAnim(状态, 动画pos)     指定播放——与当前一致就直接返回
 *      ForcePlayAnim(状态, 动画pos) 强制播放——不判断当前，直接切
 *      SetAnimSpeed(float)         调整播放速度
 *      UpdateAnimTransition()      过渡处理——每帧调用，按优先级决定回哪个主干状态
 *      AddAnimListener()           添加动画事件监听——Awake 里调用
 *      RemoveAnimListener()        清除动画事件监听——OnDestroy 里调用
 *      DispatchAnimEvent(事件名)   动画事件触发处理——两种运行时最终都汇到这里
 * ============================================================================ */

/* 主干状态。取值必须和 daiji.controller / group2.controller 里的 int 参数 x 一致。
   死亡和受击是主干线外的特殊状态：受击播完回主干，死亡没有出口。 */
public enum AnimState //动画主干状态
{
    Idle = 0,   // 单动画，pos 恒为 0
    Move = 1,   // 单动画
    Jump = 2,   // 单动画
    Attack = 3, // 多动画，pos = 1~4 段
    Skill = 4,  // 多动画，pos 从 1 开始
    Hurt = 5,   // 单动画
    Die = 6,    // 单动画
}

/* 动画事件名。两种运行时用同一套名字：
     帧动画 —— clip 上的 AnimationEvent 打到 AnimEventReceiver，由它转发进来
     龙骨   —— 龙骨 Pro 里给那一帧加同名事件，走 FRAME_EVENT 回调进来 */
public static class AnimEventNames//动画触发事件名
{
    public const string AttackEffect = "addattackeffect"; // 产生攻击特效
    public const string SkillEffect = "skilleffect";     // 产生技能特效
    public const string AttackEnd = "restattack";        // 攻击收尾：重置攻击冷却/恢复方向
    public const string MoveStep = "movestep";           // 移动拖尾/脚步
    public const string DieEnd = "died";                 // 死亡动画播完
    public const string RoleAnimPos = "roleanimpos";     // 角色位置偏移(参数为偏移索引)
    public const string RoleAnimPosReset = "roleanimposreset"; // 清空位置偏移
}

public abstract class AnimController : MonoBehaviour
{
  /*动画运行时控制器只有一个*/
    public Animator animator;                      // Unity 帧动画
    public UnityArmatureComponent dbanimator;      // 龙骨骨骼动画
    public SpriteRenderer spriteRenderer;          // 帧动画的精灵：负责左右翻转和尺寸（龙骨下为空）

    /*记录主干状态名,实际动画名:状态只有一个动画时,名字=unityStateNames[当前状态]。状态有多个时,具体动画名=unityStateNames[当前状态]+pos.string*/
    public string[] unityStateNames = new string[]
    {
        "idle", "move", "jump", "attack", "skill", "hurt", "died",
    };

    [Header("龙骨动画名（下标 = AnimState，留空则用枚举名；多动画状态自动拼 pos，如 attack2）")]
    public string[] dbAnimNames = new string[7];

    /* ===== 当前位置 =====
       curAnim 是主干状态标量，curAnimPos 是该状态内的动画位置。
       两者一起才唯一确定"现在正在播哪个动画"，所以判重必须两个一起比：
       攻击 1→2 段时主干状态没变(还是 Attack)，只有 pos 变了。 */
    [NonSerialized] public AnimState curAnim;//当前主干状态
    [NonSerialized] public int curAnimPos;//具体状态动画号
    [NonSerialized] public bool hasAnim;//=true(正在播放);=false(或已经播放完)

    /* ===== 视觉尺寸缓存 =====
       每次要用宽高都去取一次组件包围盒太贵，所以取一次存起来，之后直接读。
       2D 游戏，z 恒为 0。初始化时刷新一次；体型被buff改变后再刷新一次。
       外部只能通过 GetVisualWidth / GetVisualHeight 读，不能直接改。 */
    private Vector3 size;

    /*动画监听事件：外部订阅后可以拿到所有动画事件(名字 + 整数参数 + 字符串参数)
      帧动画侧没有字符串通道，strArg 恒为 null*/
    public event Action<string, int, string> OnAnimEvent;

    // Unity 侧固定参数名
    private const string ParamState = "x";//原生unity动画控制器参数名
    private const float DBFadeTime = 0.05f;//龙骨常规切换的过渡时长

    public bool UseDB { get { return dbanimator != null; } }//=true(代表使用的是龙骨控制器)
    public bool UseUnity { get { return animator != null; } }//=true(代表使用的是unity原动画控制器)

    // ======================== 1. 指定播放 ========================

    /// <summary>
    /// 指定播放：按 (状态, 动画pos) 唯一确定一个动画。
    /// <para>与当前正在播放的完全一致时直接返回，不重复下发。</para>
    /// </summary>
    /// <param name="s">主干状态（标量，只表示位置）</param>
    /// <param name="animPos">该状态内的动画位置：单动画状态填 0，多动画状态从 1 开始</param>
    public void PlayAnim(AnimState s, int animPos = 0)//动画播放函数(主干状态,动画pos)
    {
        animPos = NormalizePos(s, animPos);//判断动画pos是否合法，防止出现负数情况
        if (hasAnim && curAnim == s && curAnimPos == animPos) return;//已经在播这个，不处理

        /*调整播放缓存*/
        curAnim = s;
        curAnimPos = animPos;
        hasAnim = true;

        if (UseDB) { PlayDB(s, animPos, false); return; }
        if (UseUnity) { PlayUnity(s, animPos, false); return; }
    }

    // ======================== 2. 播放速度 ========================

    /// <summary>调整动画播放速度(攻速加成用)</summary>
    public void SetAnimSpeed(float animspeed)
    {
        if (UseDB)
        {
            dbanimator.animation.timeScale = animspeed;
            return;
        }
        if (UseUnity) animator.speed = animspeed;
    }

    // ======================== 3. 强制播放 ========================

    /// <summary>
    /// 强制播放：不判断当前在播什么，直接切到 (状态, 动画pos) 并从头开始。
    /// 受击、死亡这类必须立刻生效的动作用它。
    /// </summary>
    public void ForcePlayAnim(AnimState s, int animPos = 0)
    {
        animPos = NormalizePos(s, animPos);

        curAnim = s;
        curAnimPos = animPos;
        hasAnim = true;

        if (UseDB) { PlayDB(s, animPos, true); return; }
        if (UseUnity) { PlayUnity(s, animPos, true); return; }
    }

    // ======================== 4. 过渡处理 ========================

    /// <summary>
    /// 每帧调用，按优先级决定主干线该回哪个状态。
    /// <para>死亡、受击控制、技能、攻击这四种都是"条件触发时动画就已经播了"，
    /// 所以这里只负责不打断它们，直接返回，不再重复播放。真正要主动切的是移动和待机。</para>
    /// <para>子类可以重写，走自己的一套优先级。</para>
    /// </summary>
    public virtual void UpdateAnimTransition()//刷新动画播放状态
    {
        if (AnimIsDead()) return;
        if (AnimIsControlled()) return;//受击控制中：等控制buff结束
        if (AnimIsSkill()) return;
        if (AnimIsAttacking()) return;
        if (AnimIsAirborne()) { PlayAnim(AnimState.Jump); return; }//空中优先于移动，否则掉下来会播走路
        if (AnimWantsMove()) { PlayAnim(AnimState.Move); return; }
        PlayAnim(AnimState.Idle);
    }

    // 子类实现：喂给自己的实际状态
    protected abstract bool AnimIsDead();
    protected abstract bool AnimIsControlled();
    protected abstract bool AnimIsSkill();
    protected abstract bool AnimIsAttacking();
    protected abstract bool AnimWantsMove();
    protected virtual bool AnimIsAirborne() { return false; }

    // ======================== 5/6. 事件监听 ========================

    /// <summary>
    /// 添加动画事件监听，在 Awake 里调用。
    /// 同时把两个动画组件补全(物体创建时只有一个非空)。
    /// </summary>
    public void AddAnimListener()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (dbanimator == null) dbanimator = GetComponentInChildren<UnityArmatureComponent>(true);

        if (UseDB)
        {
            dbanimator.AddDBEventListener(EventObject.FRAME_EVENT, OnDBFrameEvent);
            return;
        }

        if (UseUnity)
        {
            // 帧动画的事件由 clip 上的 AnimationEvent 打到 AnimEventReceiver，
            // 这里只需要把自己的引用交给它
            AnimEventReceiver receiver = GetComponentInChildren<AnimEventReceiver>(true);
            if (receiver != null) receiver.SetController(this);
        }
    }

    /// <summary>清除动画事件监听，物体被删除时(OnDestroy)调用</summary>
    public void RemoveAnimListener()
    {
        if (UseDB)//龙骨控制器部位
        {
            dbanimator.RemoveDBEventListener(EventObject.FRAME_EVENT, OnDBFrameEvent);
            return;
        }

        if (UseUnity)//unity自带控制器
        {
            AnimEventReceiver receiver = GetComponentInChildren<AnimEventReceiver>(true);
            if (receiver != null) receiver.SetController(null);
        }
    }
    /* 龙骨帧事件回调：type 恒为 FRAME_EVENT，事件名在 eventObject.name 里，
       事件参数在 eventObject.data(UserData) 里。
       龙骨 Pro 里一格事件可以同时带整数和字符串，这里一次全取出来交给统一入口，不做丢弃。 */
    private void OnDBFrameEvent(string type, EventObject eventObject)//动画事件触发后使用函数
    {
        if (eventObject == null || string.IsNullOrEmpty(eventObject.name)) return;

        DragonBones.UserData userData = eventObject.data;//EventObject.data 本身就是 UserData，没有参数时为 null
        int intArg = (userData != null && userData.ints.Count > 0) ? userData.ints[0] : 0;
        string strArg = (userData != null && userData.strings.Count > 0) ? userData.strings[0] : null;

        DispatchAnimEvent(eventObject.name, intArg, strArg);//动画事件名 + 整数参数 + 字符串参数
    }
    // ======================== 7. 事件触发处理 ========================

    /// <summary>
    /// 动画事件统一入口。帧动画(经 AnimEventReceiver)和龙骨(经帧事件回调)都汇到这里。
    /// </summary>
    /// <param name="evtName">事件名，见 AnimEventNames</param>
    /// <param name="arg">整数参数：龙骨 userData.ints[0]，帧动画侧没有则为 0</param>
    /// <param name="strArg">字符串参数：龙骨 userData.strings[0]，帧动画侧没有则为 null</param>
    public void DispatchAnimEvent(string evtName, int arg = 0, string strArg = null)
    {
        if (string.IsNullOrEmpty(evtName)) return;

        switch (evtName)
        {
            case AnimEventNames.AttackEffect: OnAttackEffectEvent(); break;
            case AnimEventNames.SkillEffect: OnSkillEffectEvent(); break;
            case AnimEventNames.AttackEnd: OnAttackEndEvent(); break;
            case AnimEventNames.MoveStep: OnMoveStepEvent(); break;
            case AnimEventNames.DieEnd: OnDieAnimEndEvent(); break;
            case AnimEventNames.RoleAnimPos: OnRoleAnimPosEvent(arg); break;
            case AnimEventNames.RoleAnimPosReset: OnRoleAnimPosResetEvent(); break;
            default:
                Debug.LogWarning("未识别的动画事件: " + evtName + " @ " + name);
                return;
        }

        if (OnAnimEvent != null) OnAnimEvent(evtName, arg, strArg);
    }

    // 子类按需重写；默认什么都不做
    protected virtual void OnAttackEffectEvent() { }//攻击特效产生
    protected virtual void OnSkillEffectEvent() { }//技能特效产生
    protected virtual void OnAttackEndEvent() { }//攻击冷却函数
    protected virtual void OnMoveStepEvent() { }//
    protected virtual void OnDieAnimEndEvent() { }//死亡动画播完
    protected virtual void OnRoleAnimPosEvent(int n) { }
    protected virtual void OnRoleAnimPosResetEvent() { }

    // ======================== 动画位置规则 ========================

    /// <summary>
    /// 该状态在 Unity 控制器里用哪个 int 参数选多段动画。
    /// 返回空 = 该状态只有 1 个动画，pos 恒为 0；返回参数名 = 多动画状态，pos 从 1 开始。
    /// 控制器的参数各不相同，所以由子类回答，不做全局配置。
    /// </summary>
    protected virtual string PosParamName(AnimState s) { return null; }//具体使用者里实现,如果该主干状态对于当前使用者没有多个动画就返回null,

    /// <summary>该状态是否有多段动画</summary>
    public bool HasAnimPos(AnimState s)//该
    {
        return !string.IsNullOrEmpty(PosParamName(s));
    }

    /* 把调用方给的位置收敛到合法范围：
       单动画状态一律归 0，多动画状态不允许小于 1(位置从 1 开始) */
    private int NormalizePos(AnimState s, int animPos)
    {
        if (!HasAnimPos(s)) return 0;//判断该类型是否有多端函数
        return animPos < 1 ? 1 : animPos;
    }

    // ======================== 视觉尺寸与翻转 ========================

    /// <summary>
    /// 刷新视觉尺寸：按当前动画运行时取一次宽高，存进 size。
    /// <para>角色初始化时调用一次；因为某种 buff 变大/变小之后，再调用一次。</para>
    /// <para>平时不要每帧调，读 GetVisualWidth/GetVisualHeight 就是读缓存。</para>
    /// </summary>
    public void RefreshVisualSize()
    {
        size = Vector3.zero;

        if (UseDB)//龙骨：把所有槽位的渲染包围盒合并成一个区域
        {
            Renderer[] renderers = dbanimator.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0) return;

            Bounds bounds = default(Bounds);
            bool got = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!got) { bounds = renderers[i].bounds; got = true; }
                else bounds.Encapsulate(renderers[i].bounds);
            }
            if (got) size = new Vector3(bounds.size.x, bounds.size.y, 0f);//2d游戏z恒为0
            return;
        }

        if (UseUnity && spriteRenderer != null)//帧动画：直接取精灵的世界包围盒
        {
            size = new Vector3(spriteRenderer.bounds.size.x, spriteRenderer.bounds.size.y, 0f);
        }
    }

    /// <summary>视觉宽度(2d的x)。需要先调过 RefreshVisualSize</summary>
    public float GetVisualWidth() { return size.x; }

    /// <summary>视觉高度(2d的y)。需要先调过 RefreshVisualSize</summary>
    public float GetVisualHeight() { return size.y; }

    /// <summary>左右翻转：帧动画翻精灵，龙骨翻骨架。true = 朝左</summary>
    public void SetFlip(bool left)
    {
        if (UseDB)
        {
            if (dbanimator.armature != null) dbanimator.armature.flipX = left;
            return;
        }
        if (spriteRenderer != null) spriteRenderer.flipX = left;
    }

    // ======================== 内部实现：只在这里碰运行时 ========================

    private void PlayUnity(AnimState s, int animPos, bool force)//(动画主干状态,动画pos,是否强制执行),unity处理
    {
        animator.SetInteger(ParamState, (int)s);//主干状态 -> x

        // 多动画状态：位置写到该状态自己的参数里(x 保持不变，由子链选到具体动画)
        string posParam = PosParamName(s);//根据类型获取unity动画参数名
        /* 控制器里没有这个参数就跳过：怪物的 group2.controller 没有 attacknum，
           而同一套代码还要给有 attacknum 的角色用，所以按控制器实际参数判断 */
        if (!string.IsNullOrEmpty(posParam) && HasIntParam(posParam)) animator.SetInteger(posParam, animPos);

        // 非强制时只写参数，具体走哪条边交给控制器里的过渡，自然过渡
        if (!force) return;

        string stateName = StateName(unityStateNames, s, 0);//获取动画名,一般强制只有单状态
        if (!string.IsNullOrEmpty(stateName)) animator.Play(stateName, 0, 0f);//绕过过渡图直接播
    }

    /* 查这个控制器里到底有没有某个 int 参数。
       各控制器的参数不完全一样(角色有 attacknum，怪物没有)，写一个不存在的参数会报错，
       所以先问一次。结果缓存起来，参数列表为空时会重新扫一遍(控制器的赋值时机可能晚于 Awake)。 */
    private HashSet<string> intParams;

    private bool HasIntParam(string param)
    {
        if (animator == null) return false;

        if (intParams == null || intParams.Count == 0)
        {
            intParams = new HashSet<string>();
            AnimatorControllerParameter[] ps = animator.parameters;
            if (ps != null)
            {
                for (int i = 0; i < ps.Length; i++)
                {
                    if (ps[i] != null && ps[i].type == AnimatorControllerParameterType.Int)
                        intParams.Add(ps[i].name);
                }
            }
        }

        return intParams.Contains(param);
    }

    private void PlayDB(AnimState s, int animPos, bool force)//(动画主干状态,动画pos,是否强制执行),龙骨动画器处理
    {
        if (dbanimator.animation == null) return;

        string animName = StateName(dbAnimNames, s, animPos);//动画文件名
        if (string.IsNullOrEmpty(animName)) return;

        if (force) dbanimator.animation.Play(animName, -1);//直接播，不淡入
        else dbanimator.animation.FadeIn(animName, DBFadeTime, -1);//淡入切换
    }

    /* 取动画名：单动画状态直接用表里的名字；
       多动画状态在名字后面拼上位置(attack + 2 -> attack2)，龙骨侧按这个约定命名即可 */
    private static string StateName(string[] table, AnimState s, int animPos)//后续可以继承,重新;使用case语句直接赋予字符串减少性能开支
    {
        int i = (int)s;//强制类型转换
        string baseName = (table != null && i >= 0 && i < table.Length && !string.IsNullOrEmpty(table[i]))
                          ? table[i] : s.ToString();//多次检测，防止动画主干状态与实际拥有状态不一样
        return animPos > 0 ? baseName + animPos : baseName;
    }

    // 龙骨帧事件回调：type 恒为 FRAME_EVENT，事件名在 eventObject.name 里
    

    // ======================== Unity 帧动画专用参数 ========================
    /* isground / shift 这类只能在 Unity 控制器里存在的布尔参数，走这两个封装，
       换成龙骨时自然变成空操作，不用改调用处。 */

    protected void SetBoolParam(string param, bool value)//考虑 到unity动画器里还有动画参数调整(跳跃，地面参数,shift)
    {
        if (animator != null) animator.SetBool(param, value);
    }

    protected bool GetBoolParam(string param)//获取值判断
    {
        return animator != null && animator.GetBool(param);
    }
}
