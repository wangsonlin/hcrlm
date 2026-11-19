using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using TMPro;
using UnityEngine;

public class Textcode : MonoBehaviour
{
    // Start is called before the first frame update
    public TextMeshProUGUI Text;
  
    private void Awake()
    {
        Text = GetComponent<TextMeshProUGUI>();
    }
    void Start()
    {
        
       
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void setname(string name)
    {
        if(Text==null)
        {
            print("ÎÄ±¾´íÎó");
            return;
        }
        Text.text = name;
    }
}
