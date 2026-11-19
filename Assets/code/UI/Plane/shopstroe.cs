using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class shopstroe : MonoBehaviour
{
    // Start is called before the first frame update

    public Selectitem selectitem;
    public Textcode Gold;
    void Start()
    {
        
    }
    private void OnEnable()
    {
        if (Gold.Text == null)
        {
            Gold.Text =Gold.GetComponent<TextMeshProUGUI>();//重新获取组件    
        }
        Gold.setname(roleator.activerole.Gold.ToString());
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
