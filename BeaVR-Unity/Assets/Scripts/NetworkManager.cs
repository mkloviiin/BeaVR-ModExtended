using System;
using UnityEngine;
using TMPro;

[System.Serializable]
public class NetworkConfiguration
{
    public string IPAddress;
    public string rightkeyptPortNum;
    public string leftkeyptPortNum;
    public string camPortNum;
    public string camRightPortNum;
    public string graphPortNum;
    public string resolutionPortNum;
    public string PausePortNum;
    public string LeftPausePortNum;
    public string RightPausePortNum;
    public string HeadPortNum;

    public string RightHandPortNum;
    public string LeftHandPortNum;
    public string ButtonsPortNum;

    public bool isIPAllocated()
    {
        if (String.Equals(IPAddress, "undefined"))
            return false;
        else
            return true;
    }
}

public class NetworkManager : MonoBehaviour
{
    public NetworkConfiguration netConfig;

    public TextMeshPro IPDisplay;

    private bool IPNotFound;

    private bool _forceDisconnect = false;
    public bool ForceDisconnect 
    {
        get { return _forceDisconnect; }
        set 
        {
            _forceDisconnect = value;
            if (value) {
                BroadcastMessage("DisconnectNetMQ", SendMessageOptions.DontRequireReceiver);
            }
        }
    }

    public string getRightKeypointAddress()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.rightkeyptPortNum;
    }

    public string getLeftKeypointAddress()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.leftkeyptPortNum;
    }

    public string getCamAddress()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.camPortNum;
    }

    public string getCamRightAddress()
    {
        if (IPNotFound || string.IsNullOrEmpty(netConfig.camRightPortNum))
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.camRightPortNum;
    }

    public string getGraphAddress()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.graphPortNum;
    }

    public string getResolutionAddress()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.resolutionPortNum;
    }

    public string getPauseAddress()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.PausePortNum;
    }

    public string getLeftPauseStatus()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.LeftPausePortNum;
    }

    public string getRightPauseStatus()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.RightPausePortNum;
    }
    public string getHeadAddress()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.HeadPortNum;
    }
    public string getRightHandPoseAddress()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.RightHandPortNum;
    }

    public string getLeftHandPoseAddress()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.LeftHandPortNum;
    }

    public string getButtonsAddress()
    {
        if (IPNotFound)
            return "tcp://:";
        else
            return "tcp://" + netConfig.IPAddress + ":" + netConfig.ButtonsPortNum;
    }



    void Start()
    {
        var jsonFile = Resources.Load<TextAsset>("Configurations/Network");
        netConfig = JsonUtility.FromJson<NetworkConfiguration>(jsonFile.text);

        if (PlayerPrefs.HasKey(SaveAndReturnIP.PlayerPrefsKey))
            netConfig.IPAddress = PlayerPrefs.GetString(SaveAndReturnIP.PlayerPrefsKey);

        if (!netConfig.isIPAllocated())
            IPNotFound = true;
        else
            IPNotFound = false;        
    }

    void Update()
    {
        if (PlayerPrefs.HasKey(SaveAndReturnIP.PlayerPrefsKey))
        {
            string savedIP = PlayerPrefs.GetString(SaveAndReturnIP.PlayerPrefsKey);
            if (!String.Equals(savedIP, netConfig.IPAddress))
            {
                netConfig.IPAddress = savedIP;
                IPNotFound = !netConfig.isIPAllocated();
            }
        }

        if (!IPNotFound)
            IPDisplay.text = "IP Address: " + netConfig.IPAddress;
        else
            IPDisplay.text = "IP Address: Not Specified";
    }

    public void UpdateConnectionFeedback(string message)
    {
        GameObject fieldInputManager = GameObject.Find("FieldInputManager");
        if (fieldInputManager != null)
        {
            FieldInputManager inputManager = fieldInputManager.GetComponent<FieldInputManager>();
            if (inputManager != null && inputManager.feedbackText != null)
            {
                inputManager.feedbackText.text = message;
            }
        }
    }

    public void ConnectAllNetworkComponents()
    {
        _forceDisconnect = false;
        BroadcastMessage("ConnectNetMQ", SendMessageOptions.DontRequireReceiver);
        UpdateConnectionFeedback("Attempting to connect...");
    }

    public void DisconnectAllNetworkComponents()
    {
        _forceDisconnect = true;
        BroadcastMessage("DisconnectNetMQ", SendMessageOptions.DontRequireReceiver);
        UpdateConnectionFeedback("Network connections closed");
    }
}