using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Manageplane : MonoBehaviour
{
    // Start is called before the first frame update
    public GameObject activeplane;

    public rolestatsplane rolestatsplane;
    public SetPlane setPlane;
    public Packgeplane packgeplane;
    public shopstroe shopstroeplane;
    public BuffshowPlane buffshowPlane;//buff展示面板
    public void Awake()
    {
        //场景物体创建时，默认激活场景物体防止部分内容未初始话
       
    }
    public void closeactiveplane()
    {
        if(activeplane==null)
        {
            print("面板为空");
            return;
        }
        else if(activeplane.activeInHierarchy==false)//判断自己处于当前关系连中是否处于激活状态
        {
            print("物体在场景下为激活(考虑父节点)");
            return;
        }
        activeplane.SetActive(false);
    }
    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
