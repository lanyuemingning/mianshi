#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>工程自检工具：补齐运行所需 Tag，并检查主场景与关卡资源是否齐备。</summary>
public static class SixSquareSetup
{
    [MenuItem("六次方/Setup/Ensure Tags And Check Resources")]
    public static void EnsureTagsAndCheck()
    {
        SetupTags();

        var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainScene.unity");
        var level1 = Resources.Load<GameObject>("Level/Level1");
        var level1Json = Resources.Load<TextAsset>("Level/Level1");
        var player = Resources.Load<GameObject>("Player/player1");
        var skybox = Resources.Load<Texture2D>("Skybox/front");

        Debug.Log($"[六次方] 主场景: {(scene != null ? "存在" : "缺失")}，" +
                  $"Level1 预制体: {(level1 != null ? "存在" : "缺失")}，" +
                  $"Level1 JSON: {(level1Json != null ? "存在" : "缺失")}，" +
                  $"角色资源: {(player != null ? "存在" : "缺失")}，" +
                  $"天空盒: {(skybox != null ? "存在" : "缺失")}");

        if (scene == null)
        {
            Debug.LogError("[六次方] 找不到 Assets/Scenes/MainScene.unity，请先确认场景文件。");
        }

        if (level1 == null && level1Json == null)
        {
            Debug.LogError("[六次方] 找不到 Resources/Level/Level1（预制体或 json）。");
        }

        if (player == null)
        {
            Debug.LogError("[六次方] 找不到 Resources/Player/player1，角色不会显示。");
        }
    }

    private static void SetupTags()
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (asset == null || asset.Length == 0) return;

        var manager = new SerializedObject(asset[0]);
        var tags = manager.FindProperty("m_Tags");

        foreach (var name in new[] { "Player", "Platform", "Finish" })
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == name) { exists = true; break; }
            }
            if (exists) continue;

            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = name;
        }

        manager.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log("[六次方] Tag 已确认：Player / Platform / Finish");
    }
}
#endif
