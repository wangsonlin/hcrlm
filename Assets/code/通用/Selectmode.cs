using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Selectmode: MonoBehaviour
{
    public Toggle OnlineMode;
    public Toggle OfflineMode;

    public GameObject cundang;/*存档*/
    public GameObject okrole;/*确定角色*/
    public GameObject CreatRoom;
    public GameObject EnterRoom;
    void Start()
    {
        OfflineMode.onValueChanged.AddListener(OnModeChanged);
        OnlineMode.onValueChanged.AddListener(OnModeChanged);

        // 默认单机
        OfflineMode.SetIsOnWithoutNotify(true);
        OnlineMode.SetIsOnWithoutNotify(false);
        
    }
    void OnModeChanged(bool _)
    {

    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
