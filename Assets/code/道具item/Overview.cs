using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Overview : MonoBehaviour
{
    // Start is called before the first frame update
   
    public Textcode itemnamecode;
    public Textcode Introductioncode;
    public Textcode statcode;
    public itemuse itemuse;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
   public void setitemDetail(string itemname,string Introduction,string stat)
    {
        itemnamecode.setname(itemname);
        Introductioncode.setname(Introduction);
        statcode.setname(stat);
    }
}
