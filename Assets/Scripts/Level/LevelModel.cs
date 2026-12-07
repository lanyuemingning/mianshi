using UnityEngine;
using System.Collections.Generic;
using QFramework;

/// <summary>读取 Resources/Level/LevelN.json 并生成平台。</summary>
public class LevelModel : IModel
{
    private IArchitecture architecture;
    private Transform runtimeRoot;
    public int LevelIndex { get; private set; } = 1;
    public bool IsPlaying { get; set; }
    public List<GameObject> Platforms { get; } = new List<GameObject>();
    public IArchitecture GetArchitecture() => architecture;
    public void SetArchitecture(IArchitecture value) => architecture = value;
    public bool Initialized { get; set; }

    public void Init()
    {
        Initialized = true;
        runtimeRoot = new GameObject("RuntimeLevel").transform;
        LoadLevel(1);
    }
    public void Deinit() { ClearPlatforms(); if (runtimeRoot != null) Object.Destroy(runtimeRoot.gameObject); Initialized = false; }

    public void LoadLevel(int index)
    {
        LevelIndex = Mathf.Max(1, index);
        ClearPlatforms();
        var data = LevelLoader.LoadLevelData(LevelIndex);
        runtimeRoot = runtimeRoot != null ? runtimeRoot : new GameObject("RuntimeLevel").transform;
        runtimeRoot.name = $"RuntimeLevel_{LevelIndex}";
        if (data == null || data.platforms == null || data.platforms.Count == 0)
        {
            Debug.LogError($"关卡 {LevelIndex} 没有有效平台数据。请在 Assets/Resources/Level/Level{LevelIndex}.json 配置关卡。");
            return;
        }
        foreach (var platform in data.platforms)
            Platforms.Add(PlatformCreator.CreatePlatform(platform, runtimeRoot));
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            player.transform.position = data.playerStartPos;
            var controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            if (controller != null) controller.enabled = true;
        }
        IsPlaying = false;
    }

    private void ClearPlatforms()
    {
        foreach (var platform in Platforms) if (platform != null) Object.Destroy(platform);
        Platforms.Clear();
    }
}
