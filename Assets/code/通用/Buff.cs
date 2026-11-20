using System.Collections.Generic;
using UnityEngine;

// ==========================================
// 1. 枚举定义区 (保持不变)
// ==========================================
public enum BuffType { StatModifier, Control, Enchantment, Special, Absolute }
public enum BuffStatType { None, Attack, Defense, MoveSpeed, AttackSpeed, CritRate, HP }
public enum BuffEndType { TimeLimit, CountLimit, Hybrid }
public enum BuffModifierType { Flat, Percent }
public enum ControlFlag { None, Move, Attack, Skill, Jump, Turn, Action }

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

    public List<Buff> sonbuff = null;
    
    public string topname;//标签名字

    public bool isstart = false;//判断是否开始
    public bool isInstant = false;//是否瞬间触发
    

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
}