using UnityEngine;
using UnityEngine.UI;

using NetMQ;
using NetMQ.Sockets;

using System;
using System.Collections.Generic;
using System.Threading;

public class CameraOneStreamer : MonoBehaviour
{
    private Thread imageStreamer;
    private static List<byte[]> imageList;
    private static readonly object imageListLock = new object();
    private volatile bool stopThread = false;

    public RawImage image;
    private Texture2D texture;

    private bool connectionEstablished = false;
    private string communicationAddress;
    private NetworkManager netConfig;
    private SubscriberSocket socket;

    private void StartImageThread()
    {
        try
        {
            communicationAddress = netConfig.getCamAddress();
            bool AddressAvailable = !String.Equals(communicationAddress, "tcp://:");

            if (AddressAvailable && !netConfig.ForceDisconnect)
            {
                StartConnection();
                imageList = new List<byte[]>();
                stopThread = false;
                imageStreamer = new Thread(getRobotImage);
                imageStreamer.Start();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("Error starting camera thread: " + e.Message);
        }
    }

    public void StartConnection()
    {
        try
        {
            if (socket != null)
            {
                socket.Close();
                socket.Dispose();
            }
            
            socket = new SubscriberSocket();
            socket.Options.ReceiveHighWatermark = 1000;
            socket.Connect(communicationAddress);
            socket.Subscribe("");
            connectionEstablished = true;
            Debug.Log("Camera connection established to: " + communicationAddress);
        }
        catch (Exception e)
        {
            Debug.LogError("Error establishing camera connection: " + e.Message);
            connectionEstablished = false;
        }
    }

    private void getRobotImage()
    {
        try
        {
            while (!stopThread)
            {
                if (socket == null || !enabled) break;

                byte[] imageBytes;
                bool more;
                if (!socket.TryReceiveFrameBytes(TimeSpan.FromMilliseconds(200), out imageBytes, out more))
                    continue;
                while (more)
                {
                    imageBytes = socket.ReceiveFrameBytes(out more);
                }

                lock (imageListLock)
                {
                    if (imageList != null)
                    {
                        imageList.Add(imageBytes);

                        if (imageList.Count > 5)
                        {
                            imageList.RemoveAt(0);
                        }
                    }
                    else
                    {
                        break;
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError("Camera thread error: " + e.Message);
        }
    }

    public void Start()
    {
        GameObject netConfGame = GameObject.Find("NetworkConfigsLoader");
        if (netConfGame != null)
        {
            netConfig = netConfGame.GetComponent<NetworkManager>();
        }
        else
        {
            Debug.LogError("NetworkConfigsLoader not found!");
            return;
        }

        texture = new Texture2D(640, 360, TextureFormat.RGB24, false);
        image.texture = texture;
    }

    public void Update()
    {
        if (connectionEstablished)
        {
            if (netConfig.ForceDisconnect)
            {
                DisconnectNetMQ();
                return;
            }
            
            if (String.Equals(communicationAddress, netConfig.getCamAddress()))
            {
                byte[] imageBytes = null;
                lock (imageListLock)
                {
                    if (imageList != null && imageList.Count > 0)
                        imageBytes = imageList[imageList.Count - 1];
                }

                if (imageBytes != null)
                {
                    try
                    {
                        texture.LoadImage(imageBytes);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError("Error updating camera texture: " + e.Message);
                    }
                }
            }
            else
            {
                DisconnectNetMQ();
            }
        }
        else if (!netConfig.ForceDisconnect)
        {
            StartImageThread();
        }
    }
    
    void OnDestroy()
    {
        DisconnectNetMQ();
    }

    void OnApplicationQuit()
    {
        DisconnectNetMQ();
    }

    public void DisconnectNetMQ()
    {
        stopThread = true;

        if (socket != null)
        {
            try
            {
                socket.Close();
                socket.Dispose();
                socket = null;
            }
            catch (Exception e)
            {
                Debug.LogError("Error closing camera socket: " + e.Message);
            }
        }

        if (imageStreamer != null)
        {
            try
            {
                imageStreamer.Join(500);
            }
            catch (Exception e)
            {
                Debug.LogError("Error stopping camera thread: " + e.Message);
            }
            imageStreamer = null;
        }

        connectionEstablished = false;
        Debug.Log("Camera connection closed");
    }

    public void ConnectNetMQ()
    {
        if (!connectionEstablished)
        {
            StartImageThread();
        }
    }
}