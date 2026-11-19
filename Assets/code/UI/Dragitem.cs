using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
public class Dragitem : MonoBehaviour,IDragHandler,IPointerDownHandler
{
    //将此代码最好放入面板里的标题栏中，当玩家拖动面板标题栏移动面板，点击其他不反应
    public RectTransform dragTarget;//拖拽资源,将要移动位置面板拖入
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
   
    
    public void OnDrag(PointerEventData eventData)//这是 Unity 内置的拖拽事件方法。只要你按住鼠标（或手指）并移动，每一帧都会自动调用这个方法。
    {
        dragTarget.anchoredPosition += eventData.delta;
        //anchoredPosition：UI 物体相对于它锚点（Anchor）的位置。eventData.delta:鼠标增量,上一帧鼠标位置与当前帧鼠标位置的插值
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        dragTarget.SetAsLastSibling();//将选中的面板设置到unity最后一层级,活动面板置顶
    }
}
