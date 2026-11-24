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
    public bool AddBuff(Buff newBuff)//Buff处理,重名处理成功返回true,失败返回flase
    {

        //  同名合并逻辑
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            var existingBuff = activeBuffs[i];
            if (existingBuff.buffname == newBuff.buffname&&newBuff.buffType==existingBuff.buffType)//重名情况且类型相同
            {
                bool ischange=false;//能否重叠
                if (existingBuff.isPermanent == newBuff.isPermanent && newBuff.isPermanent == true) return true;//永久天赋重合，不再添加
                else if (existingBuff.isPermanent != newBuff.isPermanent) continue;
                bool isSameTick = Mathf.Approximately(existingBuff.TickTime, newBuff.TickTime);//触发时间间隔是否相同
                if (isSameTick == false) continue;
                // 附魔类同名直接刷新时间,刷新次数,(如果是次数消耗型，改变结束时间无影响,它只会随着最后一次结束而结束；如果是时间消耗类型，改变次数也无影响，时间类的buff在设定上只考虑单次结果)
                //关于3者触发的考虑，
                if (existingBuff.buffType == BuffType.Enchantment)//附魔类型：子buff内容相同才算同一个
                {
                    if (SonbuffSign(existingBuff) != SonbuffSign(newBuff)) continue;//子buff不同视为两个不同附魔
                    ischange = true;
                }
                // 数值类判定
                else if (existingBuff.buffType == BuffType.StatModifier)
                {
                    bool isSameStat = existingBuff.buffStatType == newBuff.buffStatType;//数值修改类型是否相同
                    bool isSameNum = Mathf.Approximately(existingBuff.buffnum, newBuff.buffnum);//数值是否相同
                    

                    if (isSameNum == false || isSameStat == false ) continue;//不成立不处理,继续检查下一个

                    ischange = true;

                }
                //控制类型判断(基板上都是时间类型结束)
               else if(existingBuff.buffType==BuffType.Control)
                {
                    if (existingBuff.controlFlag != newBuff.controlFlag) continue;//控制效果不相同

                    ischange = true;
                }
                //特殊类只有标签处理，
               else if(existingBuff.buffType==BuffType.Special)
                {
                    //暂不考虑，后续无异常处理，可删
                    ischange = true;
                }
                else if(existingBuff.buffType==BuffType.Absolute)
                {
                    ischange = true;
                }
                // 
                if(ischange==true)//发现可重叠的处理
                {
                    if (existingBuff.endType != BuffEndType.CountLimit)//如果不是计数型可以改变
                    {
                        existingBuff.NextendTime = Time.time + newBuff.AllLiveTime;//生存时间刷新
                        existingBuff.AllLiveTime = newBuff.AllLiveTime;//记录新总存活时间

                    }
                    if (existingBuff.endType != BuffEndType.TimeLimit)//如果不是时间类型可以改变
                        existingBuff.Tickcount = newBuff.Tickcount;//刷新触发次数
                     return true;
                }
                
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
        return false;//重名处理失败为新buff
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

    /* 生成附魔子buff的签名字符串，用于判断两个附魔的真实内容是否相同 */
    private static string SonbuffSign(Buff b)//将子buff变成字符串继续比较
    {
        if (b.sonbuff == null || b.sonbuff.Count == 0) return "";

        string s = "";
        for (int i = 0; i < b.sonbuff.Count; i++)
        {
            Buff sub = b.sonbuff[i];
            s += sub.buffname + "|" + sub.buffType + "|" + sub.buffStatType + "|"
               + sub.buffnum.ToString("F3") + "|" + sub.buffModifierType + "|"
               + sub.endType + ";";
        }
        return s;
    }
}
