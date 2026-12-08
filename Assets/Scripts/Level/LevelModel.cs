using UnityEngine;
using System.Collections.Generic;
using QFramework;

/// <summary>
/// 关卡模型：优先加载 Assets/Resources/Level/LevelN 预制体（关卡由美术/策划提供），
/// 预制体不存在时回退到 LevelN.json 数据生成平台。
/// </summary>
public class LevelModel : IModel
{
    private IArchitecture architecture;
    private Transform runtimeRoot;
    private GameObject levelInstance;

    public int LevelIndex { get; private set; } = 1;
    public bool IsPlaying { get; set; }
    public List<GameObject> Platforms { get; } = new List<GameObject>();

    public IArchitecture GetArchitecture() => architecture;
    public void SetArchitecture(IArchitecture value) => architecture = value;
    public bool Initialized { get; set; }

    public void Init() { Initialized = true; }

    public void Deinit()
    {
        ClearPlatforms();
        if (runtimeRoot != null) Object.Destroy(runtimeRoot.gameObject);
        Initialized = false;
    }

    public void LoadLevel(int index)
    {
        LevelIndex = Mathf.Max(1, index);
        ClearPlatforms();

        if (runtimeRoot == null) runtimeRoot = new GameObject("RuntimeLevel").transform;
        runtimeRoot.name = $"RuntimeLevel_{LevelIndex}";

        Vector3 startPosition;
        // 运行时以“烘焙好的预制体”为准；JSON 只在预制体缺失时兜底。
        // 关卡流程：改 Resources/Level/LevelN.json → 菜单「六次方/关卡/烘焙 JSON 到预制体」→ 预制体生效。
        bool loaded = TryLoadPrefab(out startPosition) || TryLoadJsonData(out startPosition);

        if (!loaded)
        {
            Debug.LogError($"[LevelModel] 找不到关卡 Resources/Level/Level{LevelIndex}（预制体或 json）。");
            return;
        }

        PlacePlayer(startPosition);
        IsPlaying = false;
        Debug.Log($"[LevelModel] 第 {LevelIndex} 关加载完成，平台 {Platforms.Count} 个，起点 {startPosition}。");
    }

    private bool TryLoadPrefab(out Vector3 startPosition)
    {
        startPosition = Vector3.zero;
        var prefab = Resources.Load<GameObject>($"Level/Level{LevelIndex}");
        if (prefab == null) return false;

        levelInstance = Object.Instantiate(prefab, runtimeRoot);
        levelInstance.name = $"Level{LevelIndex}";
        levelInstance.transform.localPosition = Vector3.zero;

        PreparePrefabPlatforms(levelInstance);
        if (Platforms.Count == 0)
        {
            Debug.LogWarning($"[LevelModel] 关卡预制体 Level{LevelIndex} 中没有找到带碰撞体的平台。");
            return false;
        }

        var startCollider = Platforms[0].GetComponent<Collider>();
        if (startCollider == null) startCollider = Platforms[0].GetComponentInChildren<Collider>();
        if (startCollider == null) startPosition = Platforms[0].transform.position + new Vector3(0f, 1.2f, 0f);
        else
        {
            var startBounds = startCollider.bounds;
            startPosition = new Vector3(startBounds.min.x + Mathf.Min(1.5f, startBounds.extents.x),
                startBounds.max.y + 0.05f, startBounds.center.z);
        }
        return true;
    }

    /// <summary>给预制体中的平台补充 Tag、颜色组件与终点标记。</summary>
    private void PreparePrefabPlatforms(GameObject root)
    {
        var colliders = root.GetComponentsInChildren<Collider>(true);
        var candidates = new List<GameObject>();
        foreach (var collider in colliders)
        {
            if (collider is CharacterController) continue;
            if (collider.gameObject.name.ToLowerInvariant().Contains("flag")) continue;
            if (!candidates.Contains(collider.gameObject)) candidates.Add(collider.gameObject);
        }

        // 按 X 坐标排序，保证颜色从左到右循环，路线可预期。
        candidates.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        GameObject finishCandidate = null;
        float maxX = float.MinValue;

        for (int i = 0; i < candidates.Count; i++)
        {
            var platform = candidates[i];
            var matcher = platform.GetComponent<PlatformColorMatcher>();
            // 预制体自带的配色来自关卡数据，保留；只有没配色的平台才按顺序循环。
            if (matcher == null)
            {
                matcher = platform.AddComponent<PlatformColorMatcher>();
                matcher.PlatformColorType = (PlatformColor)(i % ColorData.AllColors.Length);
            }
            var color = matcher.PlatformColorType ?? PlatformColor.Blue;

            var renderer = platform.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = ColorData.AllColors[(int)color];
                renderer.material.SetColor("_BaseColor", ColorData.AllColors[(int)color]);
            }

            platform.tag = "Platform";
            Platforms.Add(platform);

            if (platform.transform.position.x > maxX)
            {
                maxX = platform.transform.position.x;
                finishCandidate = platform;
            }
        }

        var named = candidates.Find(p => p.name.ToLowerInvariant().Contains("finish"));
        var finish = named != null ? named : finishCandidate;
        if (finish != null)
        {
            finish.tag = "Finish";
            if (finish.GetComponent<FinishDetector>() == null) finish.AddComponent<FinishDetector>();
        }
    }

    private bool TryLoadJsonData(out Vector3 startPosition)
    {
        startPosition = Vector3.zero;
        var data = LevelLoader.LoadLevelData(LevelIndex);
        if (data == null || data.platforms == null || data.platforms.Count == 0) return false;

        foreach (var platformData in data.platforms)
        {
            Platforms.Add(PlatformCreator.CreatePlatform(platformData, runtimeRoot));
        }

        startPosition = data.playerStartPos;
        return Platforms.Count > 0;
    }

    private void PlacePlayer(Vector3 position)
    {
        var playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null) return;

        var controller = playerObject.GetComponent<PlayerController>();
        if (controller != null) controller.ResetForLevel(position);
        else playerObject.transform.position = position;
    }

    private void ClearPlatforms()
    {
        foreach (var platform in Platforms)
        {
            if (platform != null) Object.Destroy(platform);
        }
        Platforms.Clear();

        if (levelInstance != null)
        {
            Object.Destroy(levelInstance);
            levelInstance = null;
        }
    }
}
