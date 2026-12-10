using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VideoPreview : MonoBehaviour
{
    public RawImage image;
    public RectTransform frame;
    public TMP_Text statsText;
    public TMP_Text sourceText;

    [Tooltip("Image height inside the frame at panel size 1.0x.")]
    public float baseHeight = 22f;

    [Tooltip("Same value as CameraOneStreamer.maxConvergence.")]
    public float maxConvergence = 0.05f;

    private const string StereoShaderName = "BeaVR/UI/StereoImage";
    private const int Width = 256;
    private const int Height = 144;

    private Material stereoMaterial;
    private Texture2D leftEye;
    private Texture2D rightEye;

    private void OnEnable()
    {
        if (stereoMaterial == null)
        {
            Shader shader = Shader.Find(StereoShaderName);
            if (shader != null) stereoMaterial = new Material(shader);
        }
        if (leftEye == null)
        {
            leftEye = Render(1f);
            rightEye = Render(-1f);
        }
        if (sourceText != null) sourceText.text = "Reference image";
    }

    private void OnDestroy()
    {
        if (stereoMaterial != null) Destroy(stereoMaterial);
        if (leftEye != null) Destroy(leftEye);
        if (rightEye != null) Destroy(rightEye);
    }

    private void Update()
    {
        if (image == null) return;
        NetworkConfiguration config = RobotProfiles.Active;

        bool stereo = config.videoMode != "mono" && stereoMaterial != null;
        image.texture = leftEye;
        if (stereo)
        {
            stereoMaterial.SetTexture("_RightTex", rightEye);
            stereoMaterial.SetFloat("_Convergence", Mathf.Clamp(config.stereoConvergence, -1f, 1f) * maxConvergence);
            image.material = stereoMaterial;
        }
        else
        {
            image.material = null;
        }

        float aspect = (float)Width / Height;
        float height = baseHeight * Mathf.Clamp(config.panelScale, 0.5f, 2f);
        if (frame != null)
        {
            Vector2 limit = frame.rect.size - new Vector2(4f, 4f);
            height *= Mathf.Min(1f, limit.y / height, limit.x / (height * aspect));
        }
        image.rectTransform.sizeDelta = new Vector2(height * aspect, height);

        if (statsText != null)
        {
            FitStats(height);
            statsText.gameObject.SetActive(config.showStats);
            if (config.showStats)
                statsText.text = $"{(stereo ? "stereo" : "mono")} 640x480 | L 30.0 fps | decode 4.0 ms";
        }
    }

    private void FitStats(float imageHeight)
    {
        RectTransform rect = statsText.rectTransform;
        // Bottom-left, half the panel width, instead of the full top edge.
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        float margin = imageHeight * 0.04f;
        rect.anchoredPosition = new Vector2(margin, margin);
        rect.sizeDelta = new Vector2(-margin * 2f, imageHeight * 0.09f);
        statsText.enableAutoSizing = true;
        statsText.fontSizeMin = 0.1f;
        statsText.fontSizeMax = imageHeight * 0.07f;
        statsText.textWrappingMode = TextWrappingModes.NoWrap;
        statsText.overflowMode = TextOverflowModes.Truncate;
    }

    private struct Cube
    {
        public float X;
        public float Base;
        public float Size;
        public float Disparity;
        public Color Color;
    }

    private static Texture2D Render(float eye)
    {
        float horizon = Height * 0.45f;
        const float floorDisparity = 10f;

        Cube[] cubes =
        {
            new Cube { X = Width * 0.22f, Base = horizon - 10, Size = 20, Disparity = 2f, Color = new Color(0.85f, 0.35f, 0.3f) },
            new Cube { X = Width * 0.52f, Base = horizon - 34, Size = 30, Disparity = 5f, Color = new Color(0.35f, 0.75f, 0.45f) },
            new Cube { X = Width * 0.78f, Base = horizon - 62, Size = 42, Disparity = 8f, Color = new Color(0.23f, 0.53f, 1f) },
        };

        var pixels = new Color[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                Color c;
                if (y >= horizon)
                {
                    float t = (y - horizon) / (Height - horizon);
                    c = Color.Lerp(new Color(0.22f, 0.27f, 0.36f), new Color(0.12f, 0.16f, 0.24f), t);
                    if (x % 32 == 0 || ((int)y - (int)horizon) % 32 == 0) c *= 1.25f;
                }
                else
                {
                    float near = 1f - y / horizon;
                    float sx = x - eye * floorDisparity * near / 2f;
                    float depth = Mathf.Lerp(1f, 0.08f, near);
                    float u = (sx - Width / 2f) * depth;
                    c = Color.Lerp(new Color(0.42f, 0.36f, 0.3f), new Color(0.3f, 0.25f, 0.2f), near);
                    if (Mathf.Abs(Mathf.Repeat(u, 24f) - 12f) > 11f || Mathf.Repeat(1f / depth, 1.5f) < 0.08f)
                        c *= 0.8f;
                }

                foreach (Cube cube in cubes)
                {
                    float cx = cube.X + eye * cube.Disparity / 2f;
                    float half = cube.Size / 2f;
                    float top = cube.Size * 0.35f;
                    if (x < cx - half || x > cx + half || y < cube.Base) continue;
                    if (y <= cube.Base + cube.Size)
                        c = cube.Color * (0.75f + 0.25f * (x - cx + half) / cube.Size);
                    else if (y <= cube.Base + cube.Size + top && x - (cx - half) >= y - (cube.Base + cube.Size) - 0.5f)
                        c = Color.Lerp(cube.Color, Color.white, 0.35f);
                }

                c.a = 1f;
                pixels[y * Width + x] = c;
            }
        }

        var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
