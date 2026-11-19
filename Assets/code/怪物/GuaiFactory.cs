using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GuaiFactory : MonoBehaviour
{
    // Start is called before the first frame update
    public static GuaiFactory guaifactory;
    public GameObject[] objects;

    public void Awake()
    {
        if (guaifactory == null) guaifactory = this;
        else Destroy(gameObject);

    }
    private void OnDestroy()
    {
        if (ReferenceEquals(guaifactory, this)) guaifactory = null;
    }
    void Start()
    {
      
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public int creatrole(int num, Vector3 pos, string friend, string dir)
    {
        if (num < 0 || num >= objects.Length)
        {
            print("值未正常");
            return 0;
        }
        if (objects[num] == null)
        {
            print("预制体丢失");
            return 0;
        }

        GameObject root = Instantiate(objects[num], pos, Quaternion.identity);//(预制体,位置，不旋转)
         root.name = objects[num].name;
        root.layer = LayerMask.NameToLayer(friend);
        root.transform.position = pos;
        group2 code = root.GetComponent<group2>();
      
        code.friend = LayerMask.GetMask(friend);
        code.dir = LayerMask.GetMask(dir);
      
       
      //  print("创建角色:" + countrole);
        return 1;
    }
}
