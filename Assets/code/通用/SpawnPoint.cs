using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    // Start is called before the first frame update
    public string posname="出生点名字";
    void Start()
    {
        
    }
    private void OnDrawGizmos()            // 在编辑器里画个红圈，一眼看到位置
    {
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, 0.6f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.5f);
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
