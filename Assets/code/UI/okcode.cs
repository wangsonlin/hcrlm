using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class okcode : MonoBehaviour
{
    // Start is called before the first frame update
   public  Button button;
   public  rolemode rolecode;
    void Start()
    {
       button= GetComponent<Button>();//获取当前物体下的按钮组件
        button.onClick.AddListener(OnClick);//点击时触发
    }
    void OnClick()
    {
       int  num = rolecode.numselect;
        if (rolecode.rolebool[num])
        {
            GameData.gamedata.roleselectnum = num;//将角色选择的值穿给数据单例
            SceneManager.LoadScene("GameScene");
            GameData.gamedata.CurrectScenename = "GameScene";//进行场景存档
        }
        else print("角色未创作");
    }
    // Update is called once per frame
    void Update()
    {
        
    }

}
