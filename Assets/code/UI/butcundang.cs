using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class butcundang : MonoBehaviour
{
    // Start is called before the first frame update
    public Button button;
    void Start()
    {
        button = GetComponent<Button>();//获取当前物体下的按钮组件
        button.onClick.AddListener(OnClick);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    void OnClick()
    {
        if(GameData.gamedata.readroledata()==null)
        {
            print("数据存档为空");
            return;
        }
        GameData.gamedata.getdata = true;//标识为使用历史存档进入游戏
        SceneManager.LoadScene("GameScene");
        
    }
}
