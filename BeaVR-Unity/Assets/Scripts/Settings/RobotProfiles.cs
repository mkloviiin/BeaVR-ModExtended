using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class RobotProfiles
{
    public const string DefaultName = "Default";

    private const string SelectedKey = "RobotProfile";
    private const string DefaultResource = "Configurations/Network";
    private const string ExampleFileName = "example.json";

    public static event Action Changed;

    private static List<string> names;
    private static string activeName;
    private static string activeJson;
    private static string defaultJson;

    public static string Folder => Path.Combine(Application.persistentDataPath, "profiles");

    public static string LastError { get; private set; }

    public static IReadOnlyList<string> Names
    {
        get { EnsureLoaded(); return names; }
    }

    public static string ActiveName
    {
        get { EnsureLoaded(); return activeName; }
    }

    public static NetworkConfiguration GetActiveConfiguration()
    {
        EnsureLoaded();
        var config = JsonUtility.FromJson<NetworkConfiguration>(defaultJson);
        if (activeJson != null)
            JsonUtility.FromJsonOverwrite(activeJson, config);
        return config;
    }

    public static void Reload()
    {
        names = null;
        EnsureLoaded();
        Changed?.Invoke();
    }

    public static void Select(string name)
    {
        PlayerPrefs.SetString(SelectedKey, name);
        PlayerPrefs.Save();
        Reload();
    }

    public static void SelectNext(int direction)
    {
        EnsureLoaded();
        int index = names.IndexOf(activeName);
        int count = names.Count;
        Select(names[((index + direction) % count + count) % count]);
    }

    public static IEnumerable<KeyValuePair<string, string>> DescribePorts(NetworkConfiguration c)
    {
        yield return Port("Right controller pose", c.RightHandPortNum);
        yield return Port("Left controller pose", c.LeftHandPortNum);
        yield return Port("Buttons", c.ButtonsPortNum);
        yield return Port("Head", c.HeadPortNum);
        yield return Port("Pause", c.PausePortNum);
        yield return Port("Camera left / mono", c.camPortNum);
        yield return Port("Camera right", c.camRightPortNum);
        yield return Port("Graph", c.graphPortNum);
        yield return Port("Right hand keypoints", c.rightkeyptPortNum);
        yield return Port("Left hand keypoints", c.leftkeyptPortNum);
        yield return Port("Resolution", c.resolutionPortNum);
    }

    private static KeyValuePair<string, string> Port(string label, string port)
    {
        return new KeyValuePair<string, string>(label, string.IsNullOrEmpty(port) ? "-" : port);
    }

    private static void EnsureLoaded()
    {
        if (names != null) return;

        LastError = null;
        defaultJson = Resources.Load<TextAsset>(DefaultResource).text;
        names = new List<string> { DefaultName };

        var files = new Dictionary<string, string>();
        try
        {
            Directory.CreateDirectory(Folder);
            if (Directory.GetFiles(Folder, "*.json").Length == 0)
                File.WriteAllText(Path.Combine(Folder, ExampleFileName), defaultJson);

            foreach (string path in Directory.GetFiles(Folder, "*.json"))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (name == DefaultName || files.ContainsKey(name)) continue;
                files[name] = path;
            }
        }
        catch (Exception e)
        {
            LastError = $"Cannot read profiles folder: {e.Message}";
            Debug.LogError("RobotProfiles: " + LastError);
        }

        var sorted = new List<string>(files.Keys);
        sorted.Sort(StringComparer.OrdinalIgnoreCase);
        names.AddRange(sorted);

        activeName = PlayerPrefs.GetString(SelectedKey, DefaultName);
        activeJson = null;

        if (activeName != DefaultName)
        {
            if (!files.TryGetValue(activeName, out string path))
            {
                LastError = $"Profile '{activeName}' not found, using {DefaultName}";
                activeName = DefaultName;
            }
            else
            {
                try
                {
                    activeJson = File.ReadAllText(path);
                    JsonUtility.FromJson<NetworkConfiguration>(activeJson);
                }
                catch (Exception e)
                {
                    LastError = $"Profile '{activeName}' is not valid JSON ({e.Message}), using {DefaultName}";
                    activeName = DefaultName;
                    activeJson = null;
                }
            }
        }

        if (LastError != null)
            Debug.LogWarning("RobotProfiles: " + LastError);
        Debug.Log($"RobotProfiles: active profile '{activeName}' ({names.Count} available) in {Folder}");
    }
}
