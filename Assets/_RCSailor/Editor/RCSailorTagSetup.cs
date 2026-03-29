using UnityEngine;
using UnityEditor;

/// <summary>
/// Adds required tags and layers to the project.
/// Use: RC Sailor → Setup Tags and Layers
/// </summary>
public static class RCSailorTagSetup
{
    [MenuItem("RC Sailor/Setup Tags and Layers")]
    public static void SetupTagsAndLayers()
    {
        AddTag("Boat");
        AddTag("Buoy");
        AddTag("Water");
        AddTag("StartLine");

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("RC Sailor", "Tags added:\n- Boat\n- Buoy\n- Water\n- StartLine", "OK");
    }

    static void AddTag(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        SerializedProperty tagsProp = tagManager.FindProperty("tags");

        // Check if tag already exists
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName)
            {
                Debug.Log($"[RC Sailor] Tag '{tagName}' already exists.");
                return;
            }
        }

        // Add new tag
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
        Debug.Log($"[RC Sailor] Added tag '{tagName}'.");
    }
}
