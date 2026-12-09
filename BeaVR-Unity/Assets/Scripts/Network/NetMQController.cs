using UnityEngine;
using NetMQ;
using NetMQ.Sockets;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;

public class NetMQController : MonoBehaviour
{
    private static NetMQController _instance;
    public static NetMQController Instance 
    {
        get 
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("NetMQController");
                _instance = go.AddComponent<NetMQController>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    private Dictionary<string, PushSocket> sockets = new Dictionary<string, PushSocket>();
    private Dictionary<string, bool> socketConnectionStatus = new Dictionary<string, bool>();
    
    private string ipAddress;
    private string rightKeypointPort;
    private string leftKeypointPort;
    private string resolutionPort;
    private string pausePort;
    private string headPort;

    private string rightHandPosePort;
    private string leftHandPosePort;
    private string buttonsPort;

    private bool netMQInitialized = false;
    
    private float lastLogTime = 0f;
    
    private Dictionary<string, int> socketFailCounts = new Dictionary<string, int>();
    private Dictionary<string, float> socketFirstFailTime = new Dictionary<string, float>();
    private Dictionary<string, float> socketLastReconnectTime = new Dictionary<string, float>();

    private const float ReconnectAfterFailingSeconds = 2f;

    private const int StreamSendHighWatermark = 2;
    private const int EventSendHighWatermark = 100;

    private static bool IsEventChannel(string socketName)
    {
        return socketName == "Buttons" || socketName == "Resolution";
    }

    private static void ConfigureSocket(PushSocket socket, string socketName)
    {
        socket.Options.SendHighWatermark = IsEventChannel(socketName) ? EventSendHighWatermark : StreamSendHighWatermark;
        socket.Options.Linger = TimeSpan.FromMilliseconds(100);
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        _instance = this;
        DontDestroyOnLoad(gameObject);
        
        InitializeNetMQ();
        
        LoadNetworkConfig();
    }
    
    private void LoadNetworkConfig()
    {
        try
        {
            TextAsset configFile = Resources.Load<TextAsset>("Configurations/Network");
            if (configFile == null)
            {
                Debug.LogError("NetMQController: Failed to load Network.json");
                return;
            }
            
            var configJson = JsonUtility.FromJson<NetworkSettings>(configFile.text);
            
            rightKeypointPort = configJson.rightkeyptPortNum;
            leftKeypointPort = configJson.leftkeyptPortNum;
            resolutionPort = configJson.resolutionPortNum;
            pausePort = configJson.PausePortNum;
            headPort = configJson.HeadPortNum;
            rightHandPosePort = configJson.RightHandPortNum;
            leftHandPosePort = configJson.LeftHandPortNum;
            buttonsPort = configJson.ButtonsPortNum;


            Debug.Log("NetMQController: Network ports loaded from JSON");
        }
        catch (Exception e)
        {
            Debug.LogError($"NetMQController: Error loading network config - {e.Message}");
        }
    }
    
    public void InitializeNetMQ()
    {
        try
        {
            if (!netMQInitialized)
            {
                Debug.Log("NetMQController: Initializing NetMQ...");
                
                AsyncIO.ForceDotNet.Force();
                
                netMQInitialized = true;
                Debug.Log("NetMQController: NetMQ initialized successfully");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"NetMQController: Error initializing NetMQ - {e.GetType().Name}: {e.Message}");
        }
    }
    
    public bool CreateSocket(string socketName, string address)
    {
        try
        {
            if (sockets.ContainsKey(socketName))
            {
                Debug.LogWarning($"NetMQController: Socket '{socketName}' already exists");
                return true;
            }
            
            Debug.Log($"NetMQController: Creating socket '{socketName}' at {address}");
            PushSocket socket = new PushSocket();
            ConfigureSocket(socket, socketName);
            socket.Connect(address);
            
            sockets[socketName] = socket;
            socketConnectionStatus[socketName] = true;
            
            Debug.Log($"NetMQController: Socket '{socketName}' created and connected to {address}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"NetMQController: Error creating socket '{socketName}' - {e.GetType().Name}: {e.Message}");
            socketConnectionStatus[socketName] = false;
            return false;
        }
    }
    
    public void CreateStandardSockets()
    {
        try
        {
            Debug.Log("NetMQController: Creating standard sockets...");
            
            string prefsIP = PlayerPrefs.GetString(SaveAndReturnIP.PlayerPrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(prefsIP))
            {
                ipAddress = prefsIP;
            }

            if (string.IsNullOrEmpty(ipAddress) || ipAddress == "undefined")
            {
                Debug.LogWarning("NetMQController: IP Address is undefined. Connection must be established manually.");
                return;
            }
            
            string rightHandAddress = $"tcp://{ipAddress}:{rightKeypointPort}";
            CreateSocket("RightHand", rightHandAddress);
            
            string leftHandAddress = $"tcp://{ipAddress}:{leftKeypointPort}";
            CreateSocket("LeftHand", leftHandAddress);
            
            string resolutionAddress = $"tcp://{ipAddress}:{resolutionPort}";
            CreateSocket("Resolution", resolutionAddress);
            
            string pauseAddress = $"tcp://{ipAddress}:{pausePort}";
            CreateSocket("Pause", pauseAddress);

            if (!string.IsNullOrEmpty(headPort))
            {
                string headAddress = $"tcp://{ipAddress}:{headPort}";
                CreateSocket("Head", headAddress);
            }

            if (!string.IsNullOrEmpty(rightHandPosePort))
            {
                CreateSocket("RightHandPose", $"tcp://{ipAddress}:{rightHandPosePort}");
            }

            if (!string.IsNullOrEmpty(leftHandPosePort))
            {
                CreateSocket("LeftHandPose", $"tcp://{ipAddress}:{leftHandPosePort}");
            }

            if (!string.IsNullOrEmpty(buttonsPort))
            {
                CreateSocket("Buttons", $"tcp://{ipAddress}:{buttonsPort}");
            }

            LogSocketStatus();
        }
        catch (Exception e)
        {
            Debug.LogError($"NetMQController: Error creating standard sockets - {e.Message}");
        }
    }
    
    public bool SendMessage(string socketName, string message)
    {
        try
        {
            if (!sockets.ContainsKey(socketName))
            {
                return false;
            }

            var socket = sockets[socketName];
            if (socket == null)
            {
                return false;
            }

            bool sent = socket.TrySendFrame(TimeSpan.Zero, message);

            if (!sent)
            {
                RegisterSendFailure(socketName);
                return false;
            }

            socketFailCounts[socketName] = 0;
            socketFirstFailTime.Remove(socketName);

            if (Time.time - lastLogTime > 1.0f)
            {
                lastLogTime = Time.time;
                Debug.Log($"NetMQController: Sent message to '{socketName}'");
            }

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"NetMQController: Error sending message to '{socketName}' - {e.Message}");
            RegisterSendFailure(socketName);
            return false;
        }
    }

    private void RegisterSendFailure(string socketName)
    {
        socketFailCounts[socketName] = socketFailCounts.GetValueOrDefault(socketName, 0) + 1;

        if (!socketFirstFailTime.ContainsKey(socketName))
        {
            socketFirstFailTime[socketName] = Time.time;
            return;
        }

        bool failingLongEnough = Time.time - socketFirstFailTime[socketName] >= ReconnectAfterFailingSeconds;
        bool reconnectedRecently = Time.time - socketLastReconnectTime.GetValueOrDefault(socketName, -999f) < ReconnectAfterFailingSeconds;

        if (failingLongEnough && !reconnectedRecently)
        {
            Debug.LogWarning($"Socket {socketName} has been failing for {ReconnectAfterFailingSeconds}s. Attempting reconnection...");
            ReconnectSocket(socketName);
            socketLastReconnectTime[socketName] = Time.time;
            socketFirstFailTime.Remove(socketName);
            socketFailCounts[socketName] = 0;
        }
    }

    public void CloseAllSockets()
    {
        foreach (var socketName in new List<string>(sockets.Keys))
        {
            CloseSocket(socketName);
        }
        
        sockets.Clear();
        socketConnectionStatus.Clear();
    }
    
    public void CloseSocket(string socketName)
    {
        try
        {
            if (!sockets.ContainsKey(socketName))
            {
                Debug.LogWarning($"NetMQController: Socket '{socketName}' does not exist");
                return;
            }
            
            PushSocket socket = sockets[socketName];
            
            if (socket != null)
            {
                socket.Close();
                socket.Dispose();
                Debug.Log($"NetMQController: Socket '{socketName}' closed and disposed");
            }
            
            sockets.Remove(socketName);
            socketConnectionStatus.Remove(socketName);
        }
        catch (Exception e)
        {
            Debug.LogError($"NetMQController: Error closing socket '{socketName}' - {e.GetType().Name}: {e.Message}");
        }
    }
    
    public void LogSocketStatus()
    {
        Debug.Log("===== NETMQ SOCKET STATUS =====");
        Debug.Log($"IP Address: {ipAddress}");
        
        if (sockets.Count == 0)
        {
            Debug.Log("No sockets created");
        }
        else
        {
            foreach (var socketName in sockets.Keys)
            {
                Debug.Log($"Socket: {socketName} - Connected: {socketConnectionStatus[socketName]}");
            }
        }
        
        Debug.Log("===============================");
    }
    
    private void OnApplicationQuit()
    {
        CleanupNetMQ();
    }
    
    public void CleanupNetMQ()
    {
        try
        {
            CloseAllSockets();
            
            if (netMQInitialized)
            {
                Debug.Log("NetMQController: Cleaning up NetMQ...");
                NetMQConfig.Cleanup(false);
                netMQInitialized = false;
                Debug.Log("NetMQController: NetMQ cleaned up");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"NetMQController: Error cleaning up NetMQ - {e.GetType().Name}: {e.Message}");
        }
    }
    
    public bool PerformDiagnosticTests()
    {
        Debug.Log("NetMQController: Starting diagnostic tests...");
        bool allSuccessful = true;
        
        if (sockets.Count == 0)
        {
            Debug.LogWarning("NetMQController: No sockets available for diagnostic tests");
            return false;
        }
        
        foreach (var socketName in sockets.Keys)
        {
            string testMsg = $"DIAGNOSTIC_TEST_{socketName}_{DateTime.Now:HH:mm:ss.fff}";
            bool success = SendMessage(socketName, testMsg);
            
            Debug.Log($"NetMQController: Diagnostic test for '{socketName}' - Success: {success}");
            
            if (!success)
            {
                allSuccessful = false;
            }
        }
        
        Debug.Log($"NetMQController: Diagnostic tests completed - Overall success: {allSuccessful}");
        return allSuccessful;
    }
    
    public bool IsInitialized()
    {
        return netMQInitialized;
    }

    public void Connect(string ipAddress, string rightHandAddress, string leftHandAddress,
                       string resolutionAddress, string pauseAddress)
    {
        this.ipAddress = ipAddress;

        CloseAllSockets();

        if (!netMQInitialized)
        {
            InitializeNetMQ();
        }

        CreateStandardSockets();

        PerformDiagnosticTests();
    }

    public bool AreSocketsConnected()
    {
        if (string.IsNullOrEmpty(ipAddress) || ipAddress == "undefined")
            return false;

        bool hasRightHandPose = sockets.ContainsKey("RightHandPose") && sockets["RightHandPose"] != null;
        bool hasLeftHandPose = sockets.ContainsKey("LeftHandPose") && sockets["LeftHandPose"] != null;

        return hasRightHandPose && hasLeftHandPose;
    }

    private void ReconnectSocket(string socketName)
    {
        try
        {
            Debug.Log($"Attempting to reconnect socket: {socketName}");
            
            if (sockets.ContainsKey(socketName) && sockets[socketName] != null)
            {
                sockets[socketName].Close();
                sockets[socketName].Dispose();
            }
            
            string address = "";
            switch (socketName)
            {
                case "RightHand":
                    address = $"tcp://{ipAddress}:{rightKeypointPort}";
                    break;
                case "LeftHand":
                    address = $"tcp://{ipAddress}:{leftKeypointPort}";
                    break;
                case "Resolution":
                    address = $"tcp://{ipAddress}:{resolutionPort}";
                    break;
                case "Pause":
                    address = $"tcp://{ipAddress}:{pausePort}";
                    break;
                case "Head":
                    address = $"tcp://{ipAddress}:{headPort}";
                    break;
                case "RightHandPose":
                    address = $"tcp://{ipAddress}:{rightHandPosePort}";
                    break;
                case "LeftHandPose":
                    address = $"tcp://{ipAddress}:{leftHandPosePort}";
                    break;
                case "Buttons":
                    address = $"tcp://{ipAddress}:{buttonsPort}";
                    break;
                default:
                    Debug.LogError($"Unknown socket type: {socketName}");
                    return;
                
            }
            
            var socket = new PushSocket();
            ConfigureSocket(socket, socketName);
            socket.Connect(address);
            
            sockets[socketName] = socket;
            
            Debug.Log($"Socket {socketName} reconnected to {address}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error reconnecting socket {socketName}: {e.Message}");
            if (sockets.ContainsKey(socketName))
            {
                sockets[socketName] = null;
            }
        }
    }
}

[Serializable]
public class NetworkSettings
{
    public string IPAddress;
    public string rightkeyptPortNum;
    public string leftkeyptPortNum;
    public string camPortNum;
    public string graphPortNum;
    public string resolutionPortNum;
    public string PausePortNum;
    public string LeftPausePortNum;
    public string RightPausePortNum;
    public string HeadPortNum;

    public string RightHandPortNum;
    public string LeftHandPortNum;
    public string ButtonsPortNum;
} 