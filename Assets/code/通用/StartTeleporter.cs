using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class StartTeleporter : MonoBehaviour
{
    BoxCollider2D rolecheck;
    Image image;
    float AllTime = 1f;
    float thistime;
    public GameObject endteleporter;//目的地
    private void Awake()
    {
        rolecheck = GetComponent<BoxCollider2D>();
        image = GetComponent<Image>();
        thistime = 0;  
    }
    private void Update()
    {
        if (thistime >= AllTime)//当站在上面超过3秒传送
            Nextend();
        if (rolecheckfan())
        {
            thistime += Time.deltaTime;
            if(endteleporter.activeInHierarchy==false)//如果是关闭状态关闭则打开
            endteleporter.SetActive(true);

        }
        else
        {
            thistime = 0f;
            if (endteleporter.activeInHierarchy == true)
                endteleporter.SetActive(false);
        }
        image.fillAmount = thistime / AllTime;

    }
    bool rolecheckfan()
    {
        return rolecheck.IsTouchingLayers(LayerMask.GetMask("group1"));
    }
    void Nextend()
    {
        
    }
}
