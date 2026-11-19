using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class roleheadimage : MonoBehaviour
{
    // Start is called before the first frame update
    Image image;//
    public Textcode textcode;
   
    void Awake()//最好在场景创建物体时,立马调用,如果在start里需要考虑角色start函数创建问题
    {
        image = GetComponent<Image>();
        if (image == null)
        {
            print("头像框没有设置iamge组件");
            return;
        }
       
    }
    // Update is called once per frame
    void Update()
    {
        
    }
    public void setimage(Sprite sprite)//改变图像
    {
        if(image==null)
        {
            print("头像框没有设置iamge组件");
            return ;
        }
        image.sprite = sprite;
    }

}
