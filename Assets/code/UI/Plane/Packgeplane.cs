using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Packgeplane : MonoBehaviour
{
    // Start is called before the first frame update
    
    public Selectitem selectitem;
    public Transform itemgroup;//道具物体收纳箱,注意不是物体本身,unity里处理物体父子关系设置为Transform组件
    public GameObject gameitem;//预制体
    public List<GameObject> itemlist;
    int package=20;//背包最大容量
    int used = 0;
    
    void Start()
    {
        
    }
    public bool creatitem(Sprite sprite,ItemUID itemUID)//实际创建物体可以直接将物体名字给角色装备,再由角色调用此函数,暂时不做全局静态,后续多角色会单例冲突
    {
        if (used >= 20) return false;
        GameObject gameObject = Instantiate(gameitem,itemgroup);
        item itemcode = gameObject.GetComponent<item>();
        itemcode.itemimage = gameObject.GetComponent<Image>();
        if(itemcode==null)
        {
            print("packgeplane里获取不到组件item");
            return false;
        }
        if (sprite == null)
        {
            print("sprite空");
            return false;
        }
        if(itemcode.itemimage==null)
        {
            print("itemimage为空");
            return false;
        }
        itemcode.itemimage.sprite=sprite;
        print("已经添加到背包");
        itemcode.selectitem = selectitem;//将选中框付给物体方便调用
        itemcode.SetItemUID(itemUID);
        itemlist.Add(gameObject);//添加物体到列表记录
        return true;
    }
    public void delallitemlist()//角色初始时调用
    {
        if (itemlist == null || itemlist.Count == 0) return;
         foreach(GameObject itemi in itemlist)
        {
            if(itemi!=null)//防止出现物体已经被卸下的情况
            Destroy(itemi);
        }
        itemlist.Clear();
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
