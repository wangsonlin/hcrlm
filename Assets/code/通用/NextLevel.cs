using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class NextLevel: MonoBehaviour
{
    // Start is called before the first frame update
    BoxCollider2D rolecheck;
    Image image;
    float AllTime = 3f;
    float thistime;
    private void Awake()
    {
        rolecheck = GetComponent<BoxCollider2D>();
        image = GetComponent<Image>();
        thistime = 0;
        GameData.gamedata.nextLevelobject = gameObject;//将当前的传送们给它
        
        print("场景传送门物体命已给,当前场景命:"+GameData.gamedata.CurrectScenename+"当前时间:"+ Time.time);

    }
    private void Start()
    {
        if (GameData.gamedata.CurrectScenename != GameData.gamedata.CreatScene&&GameData.gamedata.CurrectScenename!= "Selectrole")//如果不是复活房
        {
            print("不是复活房"+Time.time);
            gameObject.SetActive(false);//默认关闭
        }
    }
    // Update is called once per frame
    void Update()
    {
        

        if (thistime >= AllTime)//当站在上面超过3秒传送
            NextLevelfan();
        if (rolecheckfan())
        {
            thistime += Time.deltaTime;
            

        }
        else thistime = 0f;
        image.fillAmount = thistime / AllTime;
    }
    bool rolecheckfan()
    {
        

        return rolecheck.IsTouchingLayers(LayerMask.GetMask("group1"));
    }
    void NextLevelfan()//下一关
    {
        GameData.gamedata.NextLevel();
        thistime = 0;
    }
}
