using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// 从 Resources/Level/LevelN.json 生成对应的关卡 Prefab。
/// 菜单：Tools / 关卡 / 从 JSON 生成 Prefab（全部）或单个关卡。
/// 生成的 Prefab 平台带 BoxCollider + MeshRenderer，右端平台标记为 Finish，并附终点旗。
/// </summary>
public static class LevelPrefabGenerator
{
    private const string JsonFolder = "Assets/Resources/Level";
    private const string OutputFolder = "Assets/Resources/Level";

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
        string jsonPath = $"{JsonFolder}/Level{levelIndex}.json";
        if (!File.Exists(jsonPath))
        {
            Debug.LogError($"[LevelPrefabGenerator] 找不到 {jsonPath}");
            return;
        }

        var data = JsonUtility.FromJson<JsonLevelData>(File.ReadAllText(jsonPath));
        if (data?.platforms == null || data.platforms.Length == 0)
        {
            Debug.LogError($"[LevelPrefabGenerator] Level{levelIndex}.json 无平台数据");
            return;
        }

        var root = new GameObject($"Level{levelIndex}");
        try
        {
            foreach (var p in data.platforms)
            {
                var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
                platform.name = p.isFinish ? "Platform_Finish" : $"Platform_{p.colorType}_{p.position.x:0.#}";
                platform.transform.SetParent(root.transform, false);
                platform.transform.position = new Vector3(p.position.x, p.position.y, p.position.z);
                platform.transform.localScale = new Vector3(p.scale.x, p.scale.y, p.scale.z);
                platform.tag = p.isFinish ? "Finish" : "Platform";

                var matcher = platform.AddComponent<PlatformColorMatcher>();
                matcher.PlatformColorType = System.Enum.TryParse<PlatformColor>(p.colorType, out var color)
                    ? color
                    : PlatformColor.Blue;

                var renderer = platform.GetComponent<Renderer>();
                if (renderer != null)
                {
                    var colorValue = ColorData.GetColor(matcher.PlatformColorType);
                    renderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")
                        ? Shader.Find("Universal Render Pipeline/Lit")
                        : Shader.Find("Standard"))
                    {
                        color = colorValue
                    };
                }

                if (p.isFinish)
                {
                    // 终点旗（不含碰撞体，避免被识别为平台）
                    var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(flag.GetComponent<Collider>());
                    flag.name = "Flag_Finish";
                    flag.transform.SetParent(root.transform, false);
                    flag.transform.position = new Vector3(p.position.x, p.position.y + 1.5f, p.position.z);
                    flag.transform.localScale = new Vector3(0.8f, 2f, 0.1f);
                    var flagRenderer = flag.GetComponent<Renderer>();
                    if (flagRenderer != null)
                    {
                        flagRenderer.sharedMaterial = new Material(renderer != null ? renderer.sharedMaterial.shader : Shader.Find("Standard"))
                        {
                            color = Color.white
                        };
                    }
                }
            }

            string prefabPath = $"{OutputFolder}/Level{levelIndex}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existing != null) AssetDatabase.DeleteAsset(prefabPath);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Debug.Log($"[LevelPrefabGenerator] 已生成 {prefabPath}，平台 {data.platforms.Length} 个。");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
