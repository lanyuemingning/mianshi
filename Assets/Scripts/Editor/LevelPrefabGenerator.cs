using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// 关卡烘焙：把 Resources/Level/LevelN.json 的设计数据“烹饪”成同名 Prefab。
/// 运行时 LevelModel 优先使用预制体；改关卡数值后重新烘焙一次即可。
/// </summary>
public static class LevelPrefabGenerator
{
    private const string LevelFolder = "Assets/Resources/Level";

    [MenuItem("六次方/关卡/烘焙全部 JSON 到预制体", priority = 20)]
    public static void GenerateAll()
    {
        EnsureTags();

        var levels = new List<int>();
        foreach (var path in Directory.GetFiles(LevelFolder, "Level*.json"))
        {
            var name = Path.GetFileNameWithoutExtension(path).Replace("Level", string.Empty);
            if (int.TryParse(name, out int index)) levels.Add(index);
        }
        levels.Sort();

        if (levels.Count == 0)
        {
            Debug.LogError($"[LevelBaker] {LevelFolder} 下没有 LevelN.json");
            return;
        }

        foreach (var index in levels) GenerateFromJson(index);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[LevelBaker] 烘焙完成，共 {levels.Count} 关：{string.Join(",", levels)}");
    }

    [MenuItem("六次方/关卡/烘焙 Level1", priority = 21)]
    public static void GenerateLevel1() => GenerateAndSave(1);

    [MenuItem("六次方/关卡/烘焙 Level2", priority = 22)]
    public static void GenerateLevel2() => GenerateAndSave(2);

    [MenuItem("六次方/关卡/烘焙 Level3", priority = 23)]
    public static void GenerateLevel3() => GenerateAndSave(3);

    private static void GenerateAndSave(int level)
    {
        EnsureTags();
        GenerateFromJson(level);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void GenerateFromJson(int levelIndex)
    {
        string jsonPath = $"{LevelFolder}/Level{levelIndex}.json";
        if (!File.Exists(jsonPath))
        {
            Debug.LogError($"[LevelBaker] 找不到 {jsonPath}");
            return;
        }

        JsonLevelData data = JsonUtility.FromJson<JsonLevelData>(File.ReadAllText(jsonPath));
        if (data == null || data.platforms == null || data.platforms.Count == 0)
        {
            Debug.LogError($"[LevelBaker] Level{levelIndex}.json 没有平台数据");
            return;
        }

        var root = new GameObject($"Level{levelIndex}");
        try
        {
            root.transform.position = Vector3.zero;

            foreach (var platformData in data.platforms)
            {
                var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
                platform.name = platformData.isFinish
                    ? $"Platform_Finish_{platformData.position.x:0.#}"
                    : $"Platform_{platformData.colorType}_{platformData.position.x:0.#}";
                platform.transform.SetParent(root.transform, false);
                platform.transform.localPosition = new Vector3(
                    platformData.position.x, platformData.position.y, platformData.position.z);
                platform.transform.localScale = new Vector3(
                    platformData.scale.x, platformData.scale.y, platformData.scale.z);
                platform.tag = platformData.isFinish ? "Finish" : "Platform";

                var color = System.Enum.TryParse(platformData.colorType, out PlatformColor parsed)
                    ? parsed
                    : PlatformColor.Blue;

                var matcher = platform.AddComponent<PlatformColorMatcher>();
                matcher.PlatformColorType = color;

                // 把颜色直接写进预制体材质，编辑器和运行时看到的是同一套配色。
                var renderer = platform.GetComponent<Renderer>();
                if (renderer != null)
                {
                    var tint = ColorData.AllColors[(int)color];
                    renderer.sharedMaterial.color = tint;
                    renderer.sharedMaterial.SetColor("_BaseColor", tint);
                }

                if (platformData.isFinish)
                {
                    var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(flag.GetComponent<Collider>());
                    flag.name = "Flag_Finish";
                    flag.transform.SetParent(root.transform, false);
                    flag.transform.localPosition = new Vector3(
                        platformData.position.x, platformData.position.y + 1.6f, platformData.position.z);
                    flag.transform.localScale = new Vector3(0.5f, 2.4f, 0.5f);
                }
            }

            string prefabPath = $"{LevelFolder}/Level{levelIndex}.prefab";
            bool success;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out success);
            if (success) Debug.Log($"[LevelBaker] 已烘焙 {prefabPath}，平台 {data.platforms.Count} 个");
            else Debug.LogError($"[LevelBaker] 保存失败：{prefabPath}");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void EnsureTags()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0 || assets[0] == null) return;

        var manager = new SerializedObject(assets[0]);
        // 不同 Unity 版本里这个序列化字段名不同，先试 tags 再退回 m_Tags。
        var tags = manager.FindProperty("tags") ?? manager.FindProperty("m_Tags");
        if (tags == null)
        {
            Debug.LogWarning("[LevelBaker] 未找到 Tag 列表字段，跳过 Tag 检查");
            return;
        }

        foreach (var name in new[] { "Player", "Platform", "Finish" })
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++)
            {
                var element = tags.GetArrayElementAtIndex(i);
                if (element != null && element.stringValue == name) { exists = true; break; }
            }
            if (exists) continue;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = name;
        }

        manager.ApplyModifiedProperties();
    }
}
