using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EquipmentFactor : MonoBehaviour
{
    // Start is called before the first frame update
    public static EquipmentFactor equipmentfactor;
    public ItemDatabase equipdatabase;
    private void Awake()
    {
        if(equipmentfactor==null)
        {
            equipmentfactor = this;
            DontDestroyOnLoad(gameObject);//使装备数据库能跨场景保存
        }
        else
        {
            Destroy(gameObject);

        }
    }
    private void OnDestroy()
    {
        if (ReferenceEquals(equipmentfactor, this)) equipmentfactor = null;
    }
    void Start()
    {
        
    }
    public Sprite FindSprite(string itemname)//通过名字查找装备图片,没找到返回null
    {
        if (string.IsNullOrEmpty(itemname)) return null;   // ★ 空字符串也要挡
        if (equipdatabase == null)
        {
            Debug.LogError("EquipmentFactor 没有配置 equipdatabase", this);
            return null;
        }
        ItemDefinition def = equipdatabase.Get(itemname);
        return def != null ? def.sprite : null;          // ★ Get 返回 null 时不要再取 .sprite
    }
    public ItemDefinition findcodeusename(string itemname)
    {
        if (string.IsNullOrEmpty(itemname)) return null;
        if (equipdatabase == null) return null;
        return equipdatabase.Get(itemname);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
