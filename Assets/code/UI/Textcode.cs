using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using TMPro;
using UnityEngine;

public class Textcode : MonoBehaviour
{
    // Start is called before the first frame update
    public TextMeshProUGUI Text;
    public float nextRefreshTime = 0f;
    private void Awake()
    {
        if (Text == null) Text = GetComponent<TextMeshProUGUI>();
    }
    void Start()
    {
        
       
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void setname(string textname)
    {
        if(Text==null)
        {
            print("文本错误");
            return;
        }
        Text.text = textname;
    }
    public void setBuffstatustext(Buff buff)//buff类型的文本显示
    {
        string showstatus=buff.buffname;
        switch(buff.endType)
        {
            case BuffEndType.CountLimit:
                showstatus=showstatus+": 剩余"+buff.Tickcount+"次";
                break;
            case BuffEndType.TimeLimit:
                showstatus=showstatus + ": 剩余" + (buff.NextendTime-Time.time).ToString("F1") + "秒";
                break;
            case BuffEndType.Hybrid:
                showstatus =showstatus+ ": 剩余" + buff.Tickcount + "次," + ": 剩余" + (buff.NextendTime - Time.time).ToString("F1") + "秒";
                break;
        }

        if (buff.TickTime > 0f)//只有配置了触发间隔的 buff 才显示下次触发时间//如果不是空字符串或者为null
        {
            showstatus = showstatus +",下次触发时间:"+ (buff.NextTickTime-Time.time).ToString("F1") + "秒";
        }
            setname(showstatus);//设置buff
    }
}
