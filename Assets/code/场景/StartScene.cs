using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public class StartScene : MonoBehaviour
{
    // Start is called before the first frame update
    public void Start()
    {
        StartCoroutine(setScene());
    }
    // Update is called once per frame
    void Update()
    {
        
    }
    public System.Collections.IEnumerator setScene()
    {
        
        yield return new WaitForSeconds(0.5f);//2√Î∫Û«–ªª≥°æ∞
        SceneManager.LoadScene("Selectrole");
    }
}
