using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class IconFactory
{
    private const string Folder = "Assets/Icons/Settings";
    private const int Size = 64;

    public static Texture2D Plus()
    {
        return GetOrCreate("plus", p =>
            Mathf.Min(Box(p, Vector2.zero, new Vector2(20, 3.5f), 2f), Box(p, Vector2.zero, new Vector2(3.5f, 20), 2f)));
    }

    public static Texture2D Copy()
    {
        return GetOrCreate("copy", p =>
        {
            float back = Outline(Box(p, new Vector2(-6, 6), new Vector2(13, 13), 4f), 3.5f);
            float frontFill = Box(p, new Vector2(6, -6), new Vector2(13, 13), 4f);
            float front = Outline(frontFill, 3.5f);
            return Mathf.Min(Mathf.Max(back, -(frontFill - 3.5f)), front);
        });
    }

    public static Texture2D Trash()
    {
        return GetOrCreate("trash", p =>
        {
            float body = Outline(Box(p, new Vector2(0, -6), new Vector2(14, 17), 3f), 3.5f);
            float lid = Box(p, new Vector2(0, 15), new Vector2(20, 2.5f), 1.5f);
            float handle = Outline(Box(p, new Vector2(0, 20), new Vector2(6, 4), 2f), 3f);
            handle = Mathf.Max(handle, -(p.y - 17.5f));
            float line1 = Box(p, new Vector2(-5, -6), new Vector2(1.6f, 10), 1.5f);
            float line2 = Box(p, new Vector2(5, -6), new Vector2(1.6f, 10), 1.5f);
            return Mathf.Min(Mathf.Min(body, lid), Mathf.Min(handle, Mathf.Min(line1, line2)));
        });
    }

    public static Texture2D ChevronLeft()
    {
        return GetOrCreate("chevron_left", p => Chevron(new Vector2(-p.x, p.y)));
    }

    public static Texture2D ChevronRight()
    {
        return GetOrCreate("chevron_right", Chevron);
    }

    private static float Chevron(Vector2 p)
    {
        return Mathf.Min(Segment(p, new Vector2(-6, 14), new Vector2(7, 0)), Segment(p, new Vector2(-6, -14), new Vector2(7, 0))) - 3.5f;
    }

    private static Texture2D GetOrCreate(string name, Func<Vector2, float> distance)
    {
        string path = $"{Folder}/{name}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        Directory.CreateDirectory(Folder);
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        var pixels = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                var p = new Vector2(x + 0.5f - Size / 2f, y + 0.5f - Size / 2f);
                float coverage = Mathf.Clamp01(0.5f - distance(p));
                pixels[y * Size + x] = new Color(1, 1, 1, coverage);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static float Box(Vector2 p, Vector2 center, Vector2 half, float radius)
    {
        Vector2 d = new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) - half + new Vector2(radius, radius);
        return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0) - radius;
    }

    private static float Outline(float distance, float thickness)
    {
        return Mathf.Abs(distance + thickness / 2f) - thickness / 2f;
    }

    private static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude;
    }
}
