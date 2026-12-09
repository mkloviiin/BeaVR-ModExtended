using UnityEngine;
using UnityEngine.UI;


public class HighResolutionButtonController : MonoBehaviour
{
    public bool HighResolution = false;

    public void OnButtonClick()
    {
        HighResolution = true;
    }
    
}
