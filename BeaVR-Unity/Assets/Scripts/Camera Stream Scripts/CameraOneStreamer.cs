using System.Diagnostics;
using UnityEngine;
using UnityEngine.UI;

public class CameraOneStreamer : MonoBehaviour
{
    public RawImage image;

    [Tooltip("Frame drawn around the image. Resized together with the image. Found by name if empty.")]
    public RawImage border;

    [Header("Stereo")]
    [Tooltip("Seconds without right-eye frames before falling back to mono.")]
    public float stereoTimeout = 1.0f;

    [Tooltip("Horizontal shift of each eye's image (fraction of the image width). Adjusts stereo convergence.")]
    [Range(-0.1f, 0.1f)]
    public float stereoConvergence = 0f;

    [Header("Diagnostics")]
    public bool logStats = true;
    public float statsInterval = 5f;

    private const string NoAddress = "tcp://:";
    private const string StereoShaderName = "BeaVR/UI/StereoImage";
    private const string BorderObjectName = "ControlIndicatorRawImage";

    private NetworkManager netConfig;

    private JpegStreamReceiver leftReceiver;
    private JpegStreamReceiver rightReceiver;
    private Texture2D leftTexture;
    private Texture2D rightTexture;
    private int leftSequence;
    private int rightSequence;
    private bool rightTextureValid;

    private Material stereoMaterial;
    private bool stereoActive;

    private float imageWidth;
    private Vector2 borderPadding;
    private Vector2Int currentSize;

    private float statsTimer;
    private int decodedFrames;
    private double decodeMilliseconds;

    public bool IsStereo => stereoActive;

    public void Start()
    {
        GameObject netConfGame = GameObject.Find("NetworkConfigsLoader");
        if (netConfGame != null)
            netConfig = netConfGame.GetComponent<NetworkManager>();

        if (netConfig == null)
        {
            UnityEngine.Debug.LogError("CameraOneStreamer: NetworkConfigsLoader not found!");
            enabled = false;
            return;
        }

        leftTexture = CreateTexture();
        rightTexture = CreateTexture();
        image.texture = leftTexture;

        imageWidth = image.rectTransform.sizeDelta.x;

        if (border == null && image.transform.parent != null)
        {
            Transform borderTransform = image.transform.parent.Find(BorderObjectName);
            if (borderTransform != null)
                border = borderTransform.GetComponent<RawImage>();
        }
        if (border != null)
            borderPadding = border.rectTransform.sizeDelta - image.rectTransform.sizeDelta;

        Shader stereoShader = Shader.Find(StereoShaderName);
        if (stereoShader != null)
            stereoMaterial = new Material(stereoShader);
        else
            UnityEngine.Debug.LogWarning($"CameraOneStreamer: shader '{StereoShaderName}' not found, stereo disabled");
    }

    public void Update()
    {
        if (netConfig.ForceDisconnect)
        {
            DisconnectNetMQ();
            return;
        }

        UpdateReceiver(ref leftReceiver, netConfig.getCamAddress(), "Camera L", ref leftSequence);
        UpdateReceiver(ref rightReceiver, netConfig.getCamRightAddress(), "Camera R", ref rightSequence);

        if (Decode(leftReceiver, ref leftSequence, leftTexture))
            FitToAspect(leftTexture.width, leftTexture.height);

        if (Decode(rightReceiver, ref rightSequence, rightTexture))
            rightTextureValid = true;

        bool stereo = stereoMaterial != null
                      && rightTextureValid
                      && rightReceiver != null
                      && rightReceiver.SecondsSinceLastFrame < stereoTimeout;
        if (stereo != stereoActive)
            SetStereo(stereo);

        if (stereoActive)
            stereoMaterial.SetFloat("_Convergence", stereoConvergence);

        if (logStats)
            UpdateStats();
    }

    private static Texture2D CreateTexture()
    {
        return new Texture2D(2, 2, TextureFormat.RGB24, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
    }

    private static void UpdateReceiver(ref JpegStreamReceiver receiver, string address, string label, ref int sequence)
    {
        bool hasAddress = address != NoAddress && !address.EndsWith(":");

        if (receiver != null && (!hasAddress || receiver.Address != address))
        {
            receiver.Stop();
            receiver = null;
        }

        if (receiver == null && hasAddress)
        {
            receiver = new JpegStreamReceiver(address, label);
            sequence = 0;
            receiver.Start();
        }
    }

    private bool Decode(JpegStreamReceiver receiver, ref int sequence, Texture2D texture)
    {
        if (receiver == null || !receiver.TryGetLatest(ref sequence, out byte[] frame))
            return false;

        long start = Stopwatch.GetTimestamp();
        bool ok = texture.LoadImage(frame);
        decodeMilliseconds += (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        decodedFrames++;

        if (!ok)
            UnityEngine.Debug.LogWarning("CameraOneStreamer: received data is not a valid JPEG/PNG image");
        return ok;
    }

    private void SetStereo(bool stereo)
    {
        stereoActive = stereo;
        if (stereo)
        {
            stereoMaterial.SetTexture("_RightTex", rightTexture);
            image.material = stereoMaterial;
        }
        else
        {
            image.material = null;
        }
        UnityEngine.Debug.Log($"CameraOneStreamer: display mode {(stereo ? "stereo" : "mono")}");
    }

    private void FitToAspect(int width, int height)
    {
        if (width <= 0 || height <= 0) return;
        if (currentSize.x == width && currentSize.y == height) return;
        currentSize = new Vector2Int(width, height);

        Vector2 size = new Vector2(imageWidth, imageWidth * height / width);
        image.rectTransform.sizeDelta = size;
        if (border != null)
            border.rectTransform.sizeDelta = size + borderPadding;

        UnityEngine.Debug.Log($"CameraOneStreamer: image size {width}x{height}");
    }

    private void UpdateStats()
    {
        statsTimer += Time.unscaledDeltaTime;
        if (statsTimer < statsInterval) return;

        string left = FormatStats(leftReceiver, statsTimer);
        string right = FormatStats(rightReceiver, statsTimer);
        if (left != null || right != null)
        {
            double avgDecode = decodedFrames > 0 ? decodeMilliseconds / decodedFrames : 0;
            UnityEngine.Debug.Log(
                $"CameraOneStreamer: {(stereoActive ? "stereo" : "mono")} {currentSize.x}x{currentSize.y} | " +
                $"L {left ?? "-"} | R {right ?? "-"} | decode {avgDecode:F1} ms/frame | app {1f / Time.smoothDeltaTime:F0} fps");
        }

        statsTimer = 0f;
        decodedFrames = 0;
        decodeMilliseconds = 0;
    }

    private static string FormatStats(JpegStreamReceiver receiver, float seconds)
    {
        if (receiver == null) return null;
        receiver.TakeStats(out int received, out int skipped);
        if (received == 0) return null;
        return $"{received / seconds:F1} fps (skipped {skipped})";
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
        if (leftReceiver != null)
        {
            leftReceiver.Stop();
            leftReceiver = null;
        }
        if (rightReceiver != null)
        {
            rightReceiver.Stop();
            rightReceiver = null;
        }
        rightTextureValid = false;
        if (stereoActive && image != null)
            SetStereo(false);
    }
}
