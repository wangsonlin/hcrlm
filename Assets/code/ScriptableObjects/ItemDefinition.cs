using UnityEngine;

[CreateAssetMenu(menuName = "Game/装备定义", fileName = "ItemDefinition")]
public class ItemDefinition : ScriptableObject
{
    // —— 基础信息 ——
    public string equipname;   // "寒霜"
    public Sprite sprite;        // 图标
    public int num;         // 工厂编号,工厂唯一
    public int Level;       // 1~6 = 凡黄玄地天道
    public int buygold;     // 售价

    // —— 介绍文本 ——
    public string intro;       // "道:极寒之地的传说"
    public string statText;    // "基础:+200最大生命..."

    [Header("基础加成")]
    public float ArmorBreak;
    public float Attack;
    public float Movespeed;
    public float MAX_HP;
    public float MAX_TP;
    public float Defense;
    public float Restorehp;
    public float Restoretp;

    [Header("系数加成")]
    public float ArmorBreakBonus;
    public float AttackBonus;
    public float AttackspeedBonus;
    public float MovespeedBonus;
    public float MaxhpBonus;
    public float MaxtpBonus;
    public float CritRateBonus;
    public float DefenseBonus;
    public float CD;
    public float RestorehpBonus;
    public float RestoretpBonus;
    public float RestoretimeBonus;
    public float LS;
}