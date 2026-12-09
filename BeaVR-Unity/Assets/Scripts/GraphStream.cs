using UnityEngine;
using UnityEngine.UI;

using NetMQ;
using NetMQ.Sockets;

using System;
using System.Collections.Generic;
using System.Threading;

public class GraphStream : MonoBehaviour
{
    private Thread graphStreamer;
    private static List<byte[]> graphList;
    private static readonly object graphListLock = new object();
    private volatile bool stopThread = false;

    public RawImage image;
    private Texture2D texture;

    private bool connectionEstablished = false;
    private string communicationAddress;
    private NetworkManager netConfig;
    private SubscriberSocket socket;

    private void StartGraphThread()
    {
        communicationAddress = netConfig.getGraphAddress();
        bool AddressAvailable = !String.Equals(communicationAddress, "tcp://:");

        if (AddressAvailable)
        {
            StartConnection();
            graphList = new List<byte[]>();
            stopThread = false;
            graphStreamer = new Thread(getGraphImage);
            graphStreamer.Start();
        }
    }

    public void StartConnection()
    {
        socket = new SubscriberSocket();
        socket.Options.ReceiveHighWatermark = 1000;
        socket.Connect(communicationAddress);
        socket.Subscribe("");
        connectionEstablished = true;
    }

    private void getGraphImage()
    {
        try
        {
            while (!stopThread)
            {
                if (socket == null) break;

                byte[] imageBytes;
                bool more;
                if (!socket.TryReceiveFrameBytes(TimeSpan.FromMilliseconds(200), out imageBytes, out more))
                    continue;
                while (more)
                {
                    imageBytes = socket.ReceiveFrameBytes(out more);
                }

                lock (graphListLock)
                {
                    if (graphList != null)
                    {
                        graphList.Add(imageBytes);

                        if (graphList.Count > 2)
                        {
                            graphList.RemoveAt(0);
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
            Debug.LogError("Graph thread error: " + e.Message);
        }
    }

    public void Start()
    {
        GameObject netConfGame = GameObject.Find("NetworkConfigsLoader");
        netConfig = netConfGame.GetComponent<NetworkManager>();

        texture = new Texture2D(640, 360, TextureFormat.RGB24, false);
        image.texture = texture;
    }

    public void Update()
    {
        if (connectionEstablished)
        {
            if (String.Equals(communicationAddress, netConfig.getGraphAddress()))
            {
                byte[] imageBytes = null;
                lock (graphListLock)
                {
                    if (graphList != null && graphList.Count > 0)
                        imageBytes = graphList[graphList.Count - 1];
                }

                if (imageBytes != null)
                    texture.LoadImage(imageBytes);
                else
                    Debug.Log("GraphStream: Graph list is empty or null");
            }
            else
            {
                DisconnectNetMQ();
            }
        }
        else
        {
            StartGraphThread();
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
                Debug.LogError("Error closing graph socket: " + e.Message);
            }
        }

        if (graphStreamer != null)
        {
            try
            {
                graphStreamer.Join(500);
            }
            catch (Exception e)
            {
                Debug.LogError("Error stopping graph thread: " + e.Message);
            }
            graphStreamer = null;
        }

        connectionEstablished = false;
    }

    public void ConnectNetMQ()
    {
        if (!connectionEstablished)
        {
            StartGraphThread();
        }
    }
}
