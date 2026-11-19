using System;
using System.Collections.Generic;
[System.Serializable]
public class ItemUID
{
   public string itemname;//物体名
   public string itemclass;//物体类名
   public int UID;//全局身份
    public ItemUID Copydata()//将自身拷贝给一个新的
    {
        return new ItemUID
        {
            itemname = this.itemname,
            itemclass = this.itemclass,
            UID = this.UID
        };
    }
}
