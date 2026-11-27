using System.Collections.Generic;
using UnityEngine;

// ==========================================
// 1. 枚举定义区
// ==========================================
public enum BuffType { StatModifier, Control, Enchantment, Special, Absolute }
public enum BuffStatType { None, Attack, Defense, MoveSpeed, AttackSpeed, CritRate, HP }
public enum BuffEndType { TimeLimit, CountLimit, Hybrid }
public enum BuffModifierType { Flat, Percent }//数值类专属
public enum ControlFlag { None, Move, Attack, Skill, Jump, Turn, Action }//控制类专属

// 触发条件：按执行方式分为两类
//   轮询型：Time                          —— 由 readbuff 每帧检测是否到点
//   即时型：OnAttack / OnHurt / OnDeath   —— 事件发生时通过 DispatchBuffEvent 即时分发
public enum BuffTriggerType
{
    None = 0,      // 无条件，进入列表即生效（原有常驻 buff 的行为）         // 轮询型：到达 NextTickTime 时触发
    OnAttack,      // 即时型：攻击时触发
    OnHurt,        // 即时型：受击时触发
    OnDeath,       // 即时型：死亡时触发（可用于拦截死亡实现复活）
}

// 即时型事件的处理结果：允许 buff 修改事件数值或直接拦截事件
public struct BuffEventResult
{
    public float value;         // 修改后的数值（伤害值、复活后血量等）
    public bool intercepted;    // 是否已拦截该事件（拦截后不再向下传递）
}

// ==========================================
// 2. Buff 核心类
// ==========================================
[System.Serializable]
public class Buff
{
    public string buffname;//名字
    public bool isDebuff;//buff利弊
    public bool isPermanent;//是否永久类型,(无时间和无次数限制，只有触发条件)

    public BuffType buffType;//buff类型
    public BuffEndType endType;//结束类型
    public BuffStatType buffStatType;//数值类型的具体数值
    public ControlFlag controlFlag;//控制类型
    public BuffModifierType buffModifierType;//数值是百分比还是具体数值类型
    public int Tickcount;//可触发次数
    public float AllLiveTime;//可生存时间
    public float NextendTime;//结束时间

    public float TickTime;//触发间隔
    public float NextTickTime;//下次触发时间

    public float buffnum;//数值类具体数值

    [System.NonSerialized] public List<Buff> sonbuff = null;//子buff效果(递归结构，Unity不序列化，全部由代码构建)

    public string topname;//标签名字

    public bool isstart = false;//判断是否开始
    public bool isInstant = false;//是否瞬间触发

    public bool effectToTarget = false;   // true = 触发时把子buff施加给事件目标，而不是自己
    /* 触发条件 */
    public BuffTriggerType triggerType = BuffTriggerType.None;//靠什么时机执行效果(触发条件类型)
    public int requiredCount = 1;//需要累计几次事件才触发（1 = 每次事件都触发）
    [System.NonSerialized] public int currentCount = 0;//当前累计次数


    // ==========================================
    // 【核心1】：总构造函数 (集中处理基础数据)
    // ==========================================
    public Buff(string buffname, bool isDebuff, bool isPermanent, BuffType bType, BuffStatType statType, BuffEndType endType,BuffModifierType buffModifier, int tickCount, float liveTime, float tickTime, float num)
    {
        this.buffname = buffname;
        this.isDebuff = isDebuff;
        this.isPermanent = isPermanent;
        this.buffType = bType;
        this.buffStatType = statType;
        this.endType = endType;
        this.buffModifierType = buffModifier;
        this.Tickcount = tickCount;
        this.AllLiveTime = liveTime;
        this.TickTime = tickTime;
        this.buffnum = num;
    }

    // ==========================================
    // 【核心2】：各类型的工厂构建函数 (必须是 static)
    // ==========================================

    // 1. 数值模板 (无名字，默认增益，由外部接手后改)
    public static Buff CreateStatTemplate(string buffname,BuffStatType statType, BuffEndType endType, float num, int count, float liveTime, float tickTime = 0f, BuffModifierType modifierType = BuffModifierType.Flat)
    {
        // 调用总构造
        return new Buff(
            buffname,                 // 名字为空
            false,              // 默认不是负面
            false,              // 不是永久
            BuffType.StatModifier,
            statType,
            endType,
            modifierType,
            count,
            liveTime,
            tickTime,
            num
        );
    }

    // 2. 控制类模板
    public static Buff CreateControlTemplate(BuffEndType endType, float liveTime, ControlFlag controlFlag, int count = 0, float tickTime = 0f)
    {
        // 1. 先用总构造生成基础实例
        Buff newBuff = new Buff(
            "",
            true,                   // 控制类默认是负面效果
            false,
            BuffType.Control,
            BuffStatType.None,
            endType,
            BuffModifierType.Flat,
            count,
            liveTime,
            tickTime,
            0f
        );

        // 2. 【关键修复】：把专属属性赋给这个“新生成的对象”，而不是 this
        newBuff.controlFlag = controlFlag;

        return newBuff;
    }

    // 3. 特殊类模板
    public static Buff CreateSpecialTemplate(string tagName, BuffEndType endType, float liveTime, int count = 0, float tickTime = 0f)
    {
        // 1. 调用总构造
        Buff newBuff = new Buff(
            "",
            false,                  // 特殊类通常是对自己有利
            false,
            BuffType.Special,
            BuffStatType.None,
            endType,
             BuffModifierType.Flat,
            count,
            liveTime,
            tickTime,
            0f
        );

        // 2. 【关键修复】：把标签赋给新对象
        newBuff.topname = tagName;

        return newBuff;
    }

    // 4. 附魔类模板
    public static Buff CreateEnchantTemplate(Buff[] subBuffs, BuffEndType endType, float liveTime, int count = 0)
    {
        // 1. 调用总构造
        Buff newBuff = new Buff(
            "",
            false,
            false,
            BuffType.Enchantment,
            BuffStatType.None,
            endType,
             BuffModifierType.Flat,
            count,
            liveTime,
            0f,
            0f
        );

        // 2. 【关键修复】：把子Buff装进新对象
        if (subBuffs != null && subBuffs.Length > 0)
        {
            newBuff.sonbuff = new List<Buff>(subBuffs);
        }

        return newBuff;
    }

    // ==========================================
    // 【核心3】：深拷贝
    // 附魔类触发时要把子 buff 的副本挂到角色身上，
    // 若直接复用同一个实例，isstart / NextendTime / Tickcount 会被共享，导致状态错乱。
    // ==========================================
    public Buff CloneBuff()
    {
        Buff c = new Buff(
            buffname, isDebuff, isPermanent, buffType, buffStatType,
            endType, buffModifierType, Tickcount, AllLiveTime, TickTime, buffnum);

        c.controlFlag = controlFlag;
        c.topname = topname;
        c.isInstant = isInstant;
        c.effectToTarget = effectToTarget;

        c.triggerType = triggerType;
        c.requiredCount = requiredCount;
        c.currentCount = 0;

        c.isstart = false;
        c.NextendTime = 0f;
        c.NextTickTime = 0f;

        if (sonbuff != null)
            c.sonbuff = new List<Buff>(sonbuff);

        return c;
    }
}
