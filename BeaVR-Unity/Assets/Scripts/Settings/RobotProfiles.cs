using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public static class RobotProfiles
{
    public const string DefaultName = "Default";

    private const string SelectedKey = "RobotProfile";
    private const string MigratedKey = "RobotProfilesEditable";
    private const string DefaultResource = "Configurations/Network";
    private const string Extension = ".json";
    private const int MaxNameLength = 24;

    public struct PortField
    {
        public string Label;
        public Func<NetworkConfiguration, string> Get;
        public Action<NetworkConfiguration, string> Set;
    }

    public static readonly PortField[] Ports =
    {
        Port("Camera left", c => c.camPortNum, (c, v) => c.camPortNum = v),
        Port("Camera right", c => c.camRightPortNum, (c, v) => c.camRightPortNum = v),
        Port("Graph", c => c.graphPortNum, (c, v) => c.graphPortNum = v),
        Port("Head", c => c.HeadPortNum, (c, v) => c.HeadPortNum = v),
        Port("Pause", c => c.PausePortNum, (c, v) => c.PausePortNum = v),
        Port("Resolution", c => c.resolutionPortNum, (c, v) => c.resolutionPortNum = v),
        Port("Right pose", c => c.RightHandPortNum, (c, v) => c.RightHandPortNum = v),
        Port("Left pose", c => c.LeftHandPortNum, (c, v) => c.LeftHandPortNum = v),
        Port("Buttons", c => c.ButtonsPortNum, (c, v) => c.ButtonsPortNum = v),
        Port("Right keypoints", c => c.rightkeyptPortNum, (c, v) => c.rightkeyptPortNum = v),
        Port("Left keypoints", c => c.leftkeyptPortNum, (c, v) => c.leftkeyptPortNum = v),
    };

    public static event Action Changed;

    private static List<string> names;
    private static string activeName;
    private static NetworkConfiguration active;
    private static string builtInJson;

    public static string Folder => Path.Combine(Application.persistentDataPath, "profiles");

    private static string LastMessage;

    public static string TakeMessage()
    {
        string message = LastMessage;
        LastMessage = null;
        return message;
    }

    public static IReadOnlyList<string> Names
    {
        get { EnsureLoaded(); return names; }
    }

    public static string ActiveName
    {
        get { EnsureLoaded(); return activeName; }
    }

    public static int ActiveIndex
    {
        get { EnsureLoaded(); return Mathf.Max(0, names.IndexOf(activeName)); }
    }

    public static NetworkConfiguration Active
    {
        get { EnsureLoaded(); return active; }
    }

    public static NetworkConfiguration GetActiveConfiguration()
    {
        return JsonUtility.FromJson<NetworkConfiguration>(JsonUtility.ToJson(Active));
    }

    public static NetworkConfiguration CreateBuiltInDefault()
    {
        if (builtInJson == null)
            builtInJson = Resources.Load<TextAsset>(DefaultResource).text;
        return JsonUtility.FromJson<NetworkConfiguration>(builtInJson);
    }

    public static void Save()
    {
        EnsureLoaded();
        Write(activeName, active);
        Changed?.Invoke();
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
        int count = names.Count;
        Select(names[((ActiveIndex + direction) % count + count) % count]);
    }

    public static void CreateNew()
    {
        EnsureLoaded();
        string name = UniqueName("Robot");
        if (Write(name, CreateBuiltInDefault()))
        {
            LastMessage = $"Created '{name}'";
            Select(name);
        }
        else Changed?.Invoke();
    }

    public static void Duplicate()
    {
        EnsureLoaded();
        string name = UniqueName(Truncate(activeName, MaxNameLength - 5) + " copy");
        if (Write(name, active))
        {
            LastMessage = $"Created '{name}'";
            Select(name);
        }
        else Changed?.Invoke();
    }

    public static bool Rename(string newName)
    {
        EnsureLoaded();
        newName = Sanitize(newName);
        if (newName.Length == 0 || newName == activeName) return false;
        if (names.Exists(n => string.Equals(n, newName, StringComparison.OrdinalIgnoreCase)))
        {
            LastMessage = $"A profile named '{newName}' already exists";
            Changed?.Invoke();
            return false;
        }

        try
        {
            File.Move(PathFor(activeName), PathFor(newName));
        }
        catch (Exception e)
        {
            LastMessage = $"Cannot rename: {e.Message}";
            Changed?.Invoke();
            return false;
        }

        Select(newName);
        return true;
    }

    public static bool Delete()
    {
        EnsureLoaded();
        if (names.Count <= 1)
        {
            LastMessage = "The last profile cannot be deleted";
            Changed?.Invoke();
            return false;
        }

        string deleted = activeName;
        int index = ActiveIndex;
        try
        {
            File.Delete(PathFor(deleted));
        }
        catch (Exception e)
        {
            LastMessage = $"Cannot delete: {e.Message}";
            Changed?.Invoke();
            return false;
        }

        names.RemoveAt(index);
        LastMessage = $"Deleted '{deleted}'";
        Select(names[Mathf.Min(index, names.Count - 1)]);
        return true;
    }

    public static void ResetPorts()
    {
        EnsureLoaded();
        NetworkConfiguration defaults = CreateBuiltInDefault();
        foreach (PortField port in Ports)
            port.Set(active, port.Get(defaults));
        LastMessage = "Ports reset to defaults";
        Save();
    }

    private static void EnsureLoaded()
    {
        if (names != null) return;

        names = new List<string>();
        try
        {
            Directory.CreateDirectory(Folder);
            bool firstRun = PlayerPrefs.GetInt(MigratedKey, 0) == 0;
            if ((firstRun || Directory.GetFiles(Folder, "*" + Extension).Length == 0) && !File.Exists(PathFor(DefaultName)))
                Write(DefaultName, CreateBuiltInDefault());
            if (firstRun)
            {
                PlayerPrefs.SetInt(MigratedKey, 1);
                PlayerPrefs.Save();
            }

            foreach (string path in Directory.GetFiles(Folder, "*" + Extension))
                names.Add(Path.GetFileNameWithoutExtension(path));
        }
        catch (Exception e)
        {
            LastMessage = $"Cannot read profiles: {e.Message}";
            Debug.LogError("RobotProfiles: " + LastMessage);
        }

        names.Sort(StringComparer.OrdinalIgnoreCase);
        if (names.Count == 0) names.Add(DefaultName);

        activeName = PlayerPrefs.GetString(SelectedKey, DefaultName);
        if (!names.Contains(activeName)) activeName = names.Contains(DefaultName) ? DefaultName : names[0];

        active = CreateBuiltInDefault();
        try
        {
            string path = PathFor(activeName);
            if (File.Exists(path))
                JsonUtility.FromJsonOverwrite(File.ReadAllText(path), active);
        }
        catch (Exception e)
        {
            LastMessage = $"Profile '{activeName}' is invalid ({e.Message}); using defaults";
            Debug.LogWarning("RobotProfiles: " + LastMessage);
            active = CreateBuiltInDefault();
        }

        Debug.Log($"RobotProfiles: active profile '{activeName}' ({names.Count} available) in {Folder}");
    }

    private static bool Write(string name, NetworkConfiguration config)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(PathFor(name), JsonUtility.ToJson(config, true));
            return true;
        }
        catch (Exception e)
        {
            LastMessage = $"Cannot save '{name}': {e.Message}";
            Debug.LogError("RobotProfiles: " + LastMessage);
            return false;
        }
    }

    private static string PathFor(string name)
    {
        return Path.Combine(Folder, name + Extension);
    }

    private static string UniqueName(string baseName)
    {
        string name = baseName;
        for (int i = 2; names.Exists(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)); i++)
            name = $"{baseName} {i}";
        return name;
    }

    private static string Sanitize(string name)
    {
        if (string.IsNullOrEmpty(name)) return string.Empty;
        var invalid = new HashSet<char>(Path.GetInvalidFileNameChars());
        var sb = new StringBuilder();
        foreach (char c in name.Trim())
            if (!invalid.Contains(c)) sb.Append(c);
        return Truncate(sb.ToString().Trim(), MaxNameLength);
    }

    private static string Truncate(string value, int max)
    {
        return value.Length <= max ? value : value.Substring(0, max);
    }

    private static PortField Port(string label, Func<NetworkConfiguration, string> get, Action<NetworkConfiguration, string> set)
    {
        return new PortField { Label = label, Get = get, Set = set };
    }
}
