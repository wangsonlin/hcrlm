using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EndTeleporter : MonoBehaviour
{
    // Start is called before the first frame update
    public float ChangeRolePosTime=0.5f;//改变角色位置时间,0.5秒时传送
    void Start()
    {
        
    }
    private void OnEnable()
    {
       
        StartCoroutine( closeanim());//启动协程

    }
    // Update is called once per frame
    void Update()
    {
        
    }
    IEnumerator closeanim()
    {
        yield return new WaitForSeconds(ChangeRolePosTime);//传送门播放时间
        roleator.activerole.transform.position = gameObject.transform.position;
        gameObject.SetActive(false);
    }
}
