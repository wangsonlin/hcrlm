using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Buffmanager 
{
    public List<Buff> activeBuffs = new List<Buff>();


    public Dictionary<string, int> tagDictionary = new Dictionary<string, int>();//标签(霸体，无敌,免控,普工,移动,技能,跳跃)

    public void AddTag(string tag)//标签添加
    {
        if (tagDictionary.ContainsKey(tag))
        {
            tagDictionary[tag]++; // 已经有这个标签了，计数 +1
        }
        else
        {
            tagDictionary.Add(tag, 1); // 第一次获得，计数设为 1
        }
    }

    public void RemoveTag(string tag)//删除标签
    {
        if (tagDictionary.ContainsKey(tag))
        {
            tagDictionary[tag]--; // 计数 -1

            if (tagDictionary[tag] <= 0)
            {
                tagDictionary.Remove(tag); // 计数归零，彻底从字典中移除
            }
        }
    }

    public bool HasTag(string tag)//检查是否有这个标签
    {
        return tagDictionary.ContainsKey(tag) && tagDictionary[tag] > 0;
    }
    private bool CanAddBuff(Buff newBuff)//判断buff能否进入
    {
        // 如果 Buff 不是负面的，那肯定不需要拦截（比如加血、加攻、给自己上无敌）
        if (!newBuff.isDebuff) return true;

        // 规则 1：如果我身上有无敌标签 "Invincible"，拦截一切负面 Buff
        if (HasTag("Invincible"))
        {
            Debug.Log($"【免疫】无敌状态抵挡了负面 Buff: {newBuff.buffname}");
            return false;
        }

        // 规则 2：如果我身上有霸体标签 "SuperArmor"，拦截所有的控制类负面 Buff
        if (HasTag("SuperArmor") && newBuff.buffType == BuffType.Control)
        {
            Debug.Log($"【免疫】霸体状态抵挡了控制 Buff: {newBuff.buffname}");
            return false;
        }

        // 规则 3：如果身上有免疫某种特定元素的标签（比如以后扩展的 "ImmuneFrost"）
        // 可以根据新 Buff 的名字或类型自己扩展判断...

        // 没有任何标签能拦住它，允许添加！
        return true;
    }
    public void AddBuff(Buff newBuff)
    {
        // 1. 拦截判断（内部调用 CanAddBuff）
        if (!CanAddBuff(newBuff)) return;

        // 2. 同名合并逻辑
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            var existingBuff = activeBuffs[i];
            if (existingBuff.buffname == newBuff.buffname)//重名情况
            {
                if (existingBuff.isPermanent) return;//永久天赋重合，不再添加

                // 附魔类同名直接刷新时间,刷新次数
                if (existingBuff.buffType == BuffType.Enchantment)//附魔类型
                {
                    existingBuff.NextendTime = Time.time + newBuff.AllLiveTime;//生存时间重变
                    existingBuff.AllLiveTime = existingBuff.AllLiveTime + newBuff.AllLiveTime;//记录总存活时间
                    existingBuff.Tickcount = newBuff.Tickcount;//刷新触发次数
                    return;
                }

                // 数值类判定
                bool isSameStat = existingBuff.buffStatType == newBuff.buffStatType;//数值修改类型是否相同
                bool isSameNum = Mathf.Approximately(existingBuff.buffnum, newBuff.buffnum);//数值是否相同
                bool isSameTick = Mathf.Approximately(existingBuff.TickTime, newBuff.TickTime);//触发次数是否相同

                if (existingBuff.endType == BuffEndType.CountLimit && isSameStat && isSameNum && isSameTick)//次数消耗型效果
                {
                    existingBuff.Tickcount += newBuff.Tickcount; // 次数叠加
                    return;
                }
                else if (existingBuff.endType == BuffEndType.TimeLimit && isSameStat && isSameNum && isSameTick)//时间消耗型效果
                {
                    existingBuff.NextendTime += newBuff.AllLiveTime; // 时间累加
                    return;
                }

                // 混合型或数值不一致，先移除旧的
                RemoveBuff(existingBuff);
                break;
            }
        }

        // 3. 全新添加（只操作列表和字典）
        newBuff.isstart = false; // 确保新加进来是未启动状态
        activeBuffs.Add(newBuff);//列表增加新buff

        // 4. 自动贴标签
        if (!string.IsNullOrEmpty(newBuff.topname))
        {
            AddTag(newBuff.topname);
        }
        Debug.Log($"[仓库] 添加新 Buff: {newBuff.buffname}");
    }
    public void RemoveBuff(Buff buffToRemove)//如果是数值类型的
    {
        // 1. 安全检查，防止为空
        if (buffToRemove == null) return;

        // 2. 清理标签（如果这个 Buff 有专属标签）
        if (!string.IsNullOrEmpty(buffToRemove.topname))
        {
            RemoveTag(buffToRemove.topname);
        }
        // 3. 从列表中彻底移除
        activeBuffs.Remove(buffToRemove);
        // 4. 打印日志方便调试
        Debug.Log($"[仓库] 移除 Buff: {buffToRemove.buffname}");
    }
    public bool IsBuffResisted(Buff buff)
    {
        // 1. 基础放行规则：增益、绝对效果，绝不抵消
        if (!buff.isDebuff || buff.buffType == BuffType.Absolute) return false;
        //2.规则类特殊效果

        // 规则 A：无敌，免疫一切负面
        if (HasTag("Invincible")) return true;

        // 规则 B：霸体，免疫控制类
        if (HasTag("SuperArmor") && (buff.buffType == BuffType.Control)) return true;

        // 规则 C：净化
        if (HasTag("Cleanse")) return true;


        return false;
    }
}
