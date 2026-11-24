using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class BuffshowPlane : MonoBehaviour
{
    public int num=0;
    public TextMeshProUGUI buffnumtext;
    public GameObject textprefab;//文本预制体
    public float buffstatustextNewTime=0.1f;//每0.1秒刷新一次buff
    // 【核心】：用字典将 Buff 实例和 UI 文本绑定起来，方便精准删除
    private Dictionary<Buff, Textcode> activeBuffUIs = new Dictionary<Buff, Textcode>();
    private void Awake()
    {
        if(buffnumtext==null)
        buffnumtext = GetComponent<TextMeshProUGUI>();
    }
    public void NewBuffText(Buff buff)//更新buff的文本显示
    {
        Textcode textcode = null;
        bool isnewbuff = !activeBuffUIs.TryGetValue(buff, out textcode);//buff不在列表里返回一个false,在返回true
        if (isnewbuff)//如果发现没有这个buff在字典记录就默认为新的,进行创建 ;如果发现了就为获取这个文本
        {
            GameObject buffitem = Instantiate(textprefab, transform);//文本预制体
            textcode = buffitem.GetComponent<Textcode>();
            activeBuffUIs.Add(buff, textcode);//添加buff到字典记录
            num++;
            buffnumtext.text = "buff数量:" + num;
        }
        if (isnewbuff||Time.time>=textcode.nextRefreshTime)
        {
            textcode.nextRefreshTime = Time.time+buffstatustextNewTime;
        textcode.setBuffstatustext(buff);//buff的属性显示
        }
        
    }
    public void RemoveBuffUI(Buff buff)
    {
        if (activeBuffUIs.TryGetValue(buff, out Textcode textcode))
        {
            if (textcode != null)
            {
                Destroy(textcode.gameObject);
            }
            activeBuffUIs.Remove(buff);
            num--;
            buffnumtext.text = "buff数量:" + num;
        }

    }
    public void RemoveAllBuff()
    {

    }
   
}
