using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HUDmange : MonoBehaviour
{
    // Start is called before the first frame update
  public static  HUDmange  hud;//静态全局实例，单例模式
    public TP hpcode;
    public TP tpcode;
    public TP jineng1;
    public roleheadimage headimage;//头像框处理
    public Manageplane manageplane;//面板管理代码
    
    private void Awake()
    {
        if (hud == null)
        {
            hud = this;//在代码拖动到物体上后，实例化创建
            DontDestroyOnLoad(gameObject);//设置自己跨场景保存
        }
        else if(hud!=this)//
        {
            Destroy(gameObject);
        }
    }
    
    // Update is called once per frame

}
