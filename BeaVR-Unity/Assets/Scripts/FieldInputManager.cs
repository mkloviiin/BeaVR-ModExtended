using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class FieldInputManager : MonoBehaviour
{
    public TMP_Dropdown FirstDropDown;
    public TMP_Dropdown SecondDropDown;
    public TMP_Dropdown ThirdDropDown;
    public TMP_Dropdown FourthDropDown;
    public TextMeshProUGUI feedbackText;

    private NetworkManager netConfig;

    void Start()
    {
        List<string> optionList = new List<string>();

        for (int optionNumber = 0; optionNumber < 256; optionNumber++)
            optionList.Add(optionNumber.ToString());

        FirstDropDown.AddOptions(optionList);
        SecondDropDown.AddOptions(optionList);
        ThirdDropDown.AddOptions(optionList);
        FourthDropDown.AddOptions(optionList);

        GameObject netConfGame = GameObject.Find("NetworkConfigsLoader");
        if (netConfGame != null)
        {
            netConfig = netConfGame.GetComponent<NetworkManager>();
        }

        if (feedbackText != null)
            feedbackText.text = "Enter server IP address";
    }

    public void getIPAddress()
    {
        string newIPAddress = FirstDropDown.options[FirstDropDown.value].text + "." +
            SecondDropDown.options[SecondDropDown.value].text + "." +
            ThirdDropDown.options[ThirdDropDown.value].text + "." +
            FourthDropDown.options[FourthDropDown.value].text;

        if (netConfig != null)
        {
            netConfig.DisconnectAllNetworkComponents();
            
            PlayerPrefs.SetString(SaveAndReturnIP.PlayerPrefsKey, newIPAddress);
            PlayerPrefs.Save();

            if (feedbackText != null)
            {
                feedbackText.text = "Connecting to " + newIPAddress + "...";
            }
            
            netConfig.ConnectAllNetworkComponents();
            
            StartCoroutine(UpdateConnectionStatusAfterDelay(3.0f));
        }
    }

    private IEnumerator UpdateConnectionStatusAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        var detector = FindObjectOfType<GestureDetectorXR>();
        if (detector != null)
        {
            if (detector.AreAllConnectionsEstablished())
            {
                if (feedbackText != null)
                    feedbackText.text = "Connected successfully!";
            }
            else
            {
                if (feedbackText != null)
                    feedbackText.text = "Connection failed. Check server and try again.";
            }
        }
    }
}
