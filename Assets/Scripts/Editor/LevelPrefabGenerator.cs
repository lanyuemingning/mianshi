using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>从 Resources/Level/LevelN.json 生成对应的关卡 Prefab。</summary>
public static class LevelPrefabGenerator
{
    private const string LevelFolder = "Assets/Resources/Level";

    [MenuItem("Tools/关卡/从 JSON 生成全部 Prefab")]
    public static void GenerateAll()
    {
        for (int i = 1; i <= 3; i++) GenerateFromJson(i);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("Tools/关卡/从 JSON 生成 Level1 Prefab")]
    public static void GenerateLevel1() => GenerateAndSave(1);

    [MenuItem("Tools/关卡/从 JSON 生成 Level2 Prefab")]
    public static void GenerateLevel2() => GenerateAndSave(2);

    [MenuItem("Tools/关卡/从 JSON 生成 Level3 Prefab")]
    public static void GenerateLevel3() => GenerateAndSave(3);

    private static void GenerateAndSave(int level)
    {
        GenerateFromJson(level);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void GenerateFromJson(int levelIndex)
    {
        string jsonPath = $"{LevelFolder}/Level{levelIndex}.json";
        if (!File.Exists(jsonPath))
        {
            Debug.LogError($"[LevelPrefabGenerator] 找不到 {jsonPath}");
            return;
        }

        JsonLevelData data = JsonUtility.FromJson<JsonLevelData>(File.ReadAllText(jsonPath));
        if (data == null || data.platforms == null || data.platforms.Count == 0)
        {
            Debug.LogError($"[LevelPrefabGenerator] Level{levelIndex}.json 无平台数据");
            return;
        }

        GameObject root = new GameObject($"Level{levelIndex}");
        try
        {
            foreach (JsonPlatformData platformData in data.platforms)
            {
                GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
                platform.name = platformData.isFinish
                    ? "Platform_Finish"
                    : $"Platform_{platformData.colorType}_{platformData.position.x:0.#}";
                platform.transform.SetParent(root.transform, false);
                platform.transform.localPosition = new Vector3(
                    platformData.position.x, platformData.position.y, platformData.position.z);
                platform.transform.localScale = new Vector3(
                    platformData.scale.x, platformData.scale.y, platformData.scale.z);
                platform.tag = platformData.isFinish ? "Finish" : "Platform";

                // 把关卡数据里的颜色写进预制体，运行时以这里的配色为准。
                PlatformColor color = System.Enum.TryParse(platformData.colorType, out PlatformColor parsed)
                    ? parsed
                    : PlatformColor.Blue;
                var matcher = platform.AddComponent<PlatformColorMatcher>();
                matcher.PlatformColorType = color;

                if (platformData.isFinish)
                {
                    GameObject flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(flag.GetComponent<Collider>());
                    flag.name = "Flag_Finish";
                    flag.transform.SetParent(root.transform, false);
                    flag.transform.localPosition = new Vector3(
                        platformData.position.x, platformData.position.y + 1.5f, platformData.position.z);
                    flag.transform.localScale = new Vector3(0.8f, 2f, 0.1f);
                }
            }

            string prefabPath = $"{LevelFolder}/Level{levelIndex}.prefab";
            bool success;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out success);
            if (success)
                Debug.Log($"[LevelPrefabGenerator] 已生成 {prefabPath}，平台 {data.platforms.Count} 个。");
            else
                Debug.LogError($"[LevelPrefabGenerator] 保存失败：{prefabPath}");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
