using UnityEngine;
using UnityEngine.UI;

public class GraphStream : MonoBehaviour
{
    public RawImage image;

    private const string NoAddress = "tcp://:";

    private NetworkManager netConfig;
    private JpegStreamReceiver receiver;
    private Texture2D texture;
    private int sequence;

    public void Start()
    {
        GameObject netConfGame = GameObject.Find("NetworkConfigsLoader");
        if (netConfGame != null)
            netConfig = netConfGame.GetComponent<NetworkManager>();

        if (netConfig == null)
        {
            Debug.LogError("GraphStream: NetworkConfigsLoader not found!");
            enabled = false;
            return;
        }

        texture = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
        image.texture = texture;
    }

    public void Update()
    {
        if (netConfig.ForceDisconnect)
        {
            DisconnectNetMQ();
            return;
        }

        string address = netConfig.getGraphAddress();
        bool hasAddress = address != NoAddress && !address.EndsWith(":");

        if (receiver != null && (!hasAddress || receiver.Address != address))
            DisconnectNetMQ();

        if (receiver == null && hasAddress)
        {
            receiver = new JpegStreamReceiver(address, "Graph");
            sequence = 0;
            receiver.Start();
        }

        if (receiver != null && receiver.TryGetLatest(ref sequence, out byte[] frame))
            texture.LoadImage(frame);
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
        if (receiver != null)
        {
            receiver.Stop();
            receiver = null;
        }
    }
}
