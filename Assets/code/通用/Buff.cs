using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

// ==========================================
// 1. 枚举定义区
// ==========================================
public enum BuffType//效果类型
{
   
    StatModifier,   // 数值更改类(持续掉血、减速)
    Control,        // 控制类:眩晕、冰冻、击飞
    Enchantment,    // 附魔效果(锋利)，组合类型效果()
    Special,        // 特殊效果 :霸体、无敌、免控(规则类)
    Absolute        // 绝对效果（无视无敌）
}

public enum BuffStatType//数值类型buff具体方向
{
    None, Attack, Defense, MoveSpeed, AttackSpeed, CritRate,HP
}

public enum BuffEndType//buff结束类型具体方向
{
    TimeLimit,   // 纯时间型 (如：减速5秒)
    CountLimit,  // 纯次数型 (如：护盾挡3次)
    Hybrid       // 混合型 (如：20秒内触发5次灼烧)
}
public enum BuffModifierType//数值的具体
{
    Flat,       // 固定值 (如：移速 -2, 攻击 +10)
    Percent     // 百分比 (如：移速 -30% 传 -0.3, 攻击 +20% 传 0.2)
}
public enum ControlFlag//控制专属
{
    None,
    Move,   // 禁止移动
    Attack,   // 禁止普攻
    Skill,   // 禁止技能
    Jump,   // 禁止跳跃
    Turn,   // 禁止转向
    Action,   // 打断当前动作
}
// ==========================================
// 2. Buff 核心类
// ==========================================
[System.Serializable]
public class Buff
{
    public string buffname;         // 名字

    /*特殊分辨*/
    public bool isDebuff;           // 是否负面 (true=坏, false=好)
    public bool isPermanent;        // 是否永久 (天赋)(无触发次数限制，无结束时间限制，只有触发条件(触发由主动具体里设置))

    /*buff类型*/
    public BuffType buffType;       // 功能大类
    public BuffStatType buffStatType; // 影响的属性
    public BuffEndType endType;     // 结束类型

    /*结束方法*/
    public int Tickcount;           // 可触发次数
    public float AllLiveTime;       // 可持续时间
    public float NextendTime;       // 结束时间戳

    /*触发的冷却设置(注意只做单次触发)*/
    public float TickTime;          // 触发间隔(没有间隔就设为0)
    public float NextTickTime;      // 下次触发时间戳(注意死循环)
    public float buffnum;           // 具体数值(数值buff类型,控制类型时间)

    //子buff效果(附魔类专属)
    public List<Buff> sonbuff = null;//子buff效果(不再类里创建,在后续工厂里实现)
    //控制类专属
    public ControlFlag controlFlag;//控制类型
    //
    //规则类标签专属
    public string topname;//标签
    // 内部状态
    public bool isstart = false;//判断是否是第一次调用
    public bool isInstant = false;//是否为瞬发类型
    public BuffModifierType buffModifierType;//数值类专属
    // 基础构造函数 (通常不直接调用，用下方的工厂方法)
    public Buff(string name, bool isDebuff, bool isPermanent, BuffType bType, BuffStatType statType, BuffEndType endType, int tickCount, float liveTime, float tickTime, float num)
    {
        this.buffname = name;
        this.isDebuff = isDebuff;
        this.isPermanent = isPermanent;
        this.buffType = bType;
        this.buffStatType = statType;
        this.endType = endType;
        this.Tickcount = tickCount;
        this.AllLiveTime = liveTime;
        this.TickTime = tickTime;
        this.buffnum = num;
    }

    //数值buff类型创造方法(数值类型,结束类型,具体添加数值,可触发次数,可生存时间,触发冷却)
    public  Buff CreateStatTemplate(BuffStatType statType, BuffEndType endType, float num, int count, float liveTime, float tickTime = 0f)
    {
        // 因为是无名模板，name 传空字符串，isDebuff 默认 false，等外部接手时自己改
        return new Buff(
            "",                 // 名字为空
            false,              // 默认不是负面，外部赋值
            false,              // 不是永久天赋
            BuffType.StatModifier, // 锁定为数值修改类
            statType,
            endType,
            count,
            liveTime,
            tickTime,
            num
        );
    }
    //控制类类型创建方法(结束类型,可持续时间,触发次数,触发冷却)
    public  Buff CreateControlTemplate(BuffEndType endType, float liveTime,ControlFlag controlFlag ,int count = 0, float tickTime = 0f)
    {
        this.controlFlag=controlFlag;
        return new Buff(
            "",                     // 名字为空，外部自己赋 (如 "眩晕", "冰封")
            true,                   // 控制类默认是负面效果
            false,                  // 默认不是永久天赋
            BuffType.Control,       // 锁定功能类型为 Control
            BuffStatType.None,      // 控制类不修改具体面板数值
            endType,                // 结束类型
            count,                  // 触发次数
            liveTime,               // 持续时间
            tickTime,               // 触发间隔
            0f                      // buffnum 填 0 (如果以后需要控制时间强化，可传具体的数值)
        );
        
    }
    //特殊类型
    public  Buff CreateSpecialTemplate(string tagName, BuffEndType endType, float liveTime, int count = 0, float tickTime = 0f)
    {
        // 先调用基础构造函数创建对象
        Buff newBuff = new Buff(
            "",                     // 名字为空，外部自己赋 (如 "无敌药水", "霸体护盾")
            false,                  // 特殊类通常是对自己有利的增益 (false)
            false,                  // 默认不是永久天赋
            BuffType.Special,       // 锁定功能类型为 Special
            BuffStatType.None,      // 不修改具体数值
            endType,                // 结束类型
            count,                  // 触发次数
            liveTime,               // 持续时间
            tickTime,               // 触发间隔
            0f                      // buffnum 填 0
        );

        // 【核心】：把传入的标签赋给 topname
        newBuff.topname = tagName;

        return newBuff;
    }
    /*附魔效果:无冷却限制*/
    public  Buff CreateEnchantTemplate(Buff[] subBuffs, BuffEndType endType, float liveTime, int count = 0)
    {
        Buff newBuff = new Buff(
            "",                     // 名字为空，外部赋（如 "极寒附魔"）
            false,                  // 附魔对自己来说肯定是增益（false）
            false,                  // 默认不是永久天赋
            BuffType.Enchantment,   // 锁定为附魔类
            BuffStatType.None,      // 不修改自己的面板数值
            endType,                // 结束类型
            count,                  // 触发次数
            liveTime,               // 持续时间
            0f,                     // 触发间隔
            0f                      // 数值
        );

        // 【核心】：把子Buff模板装进附魔的肚子里
        if (subBuffs != null && subBuffs.Length > 0)
        {
            newBuff.sonbuff = new List<Buff>(subBuffs);
        }
        return newBuff;
    }
}
