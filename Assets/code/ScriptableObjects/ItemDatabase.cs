using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/装备数据库", fileName = "ItemDatabase")]
public class ItemDatabase : ScriptableObject
{
    public List<ItemDefinition> items = new List<ItemDefinition>();

    public ItemDefinition Get(string name)//名字查询装备库里的属性
    {
        foreach (ItemDefinition it in items)
            if (it != null && it.equipname == name) return it;
        return null;
    }
}