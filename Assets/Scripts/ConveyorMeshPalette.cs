using System;
using UnityEngine;
using UnityEngine.Scripting;

[Preserve]
public class ConveyorMeshPalette : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public string sizeKey;
        public Mesh greenMesh;
        public Mesh redMesh;
        public Mesh yellowMesh;
        public Mesh blueMesh;
    }

    private static readonly string[] SizeKeys = { "4x8x1", "2x8x1", "4x4x1", "2x4x1" };

    public Entry[] entries = Array.Empty<Entry>();

    public Mesh FindMesh(string currentMeshName, string targetColor)
    {
        if (string.IsNullOrEmpty(currentMeshName) || entries == null)
            return null;

        string sizeKey = null;
        foreach (string key in SizeKeys)
        {
            if (currentMeshName.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                sizeKey = key;
                break;
            }
        }

        if (sizeKey == null)
            return null;

        Entry? match = null;
        foreach (Entry entry in entries)
        {
            if (string.Equals(entry.sizeKey, sizeKey, StringComparison.OrdinalIgnoreCase))
            {
                match = entry;
                break;
            }
        }

        if (!match.HasValue)
            return null;

        switch (targetColor)
        {
            case "green":
                return match.Value.greenMesh;
            case "red":
                return match.Value.redMesh;
            case "yellow":
                return match.Value.yellowMesh;
            case "blue":
                return match.Value.blueMesh;
            default:
                return null;
        }
    }
}