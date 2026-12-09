using UnityEngine;
using UnityEngine.UI;

public class LowResolutionButtonController : MonoBehaviour
{
    public bool LowResolution = false;

    public void OnButtonClick()
    {
        LowResolution = true;
    }
}
