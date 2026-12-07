using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 关卡数据 - 存储关卡配置
/// </summary>
[System.Serializable]
public class LevelData
{
    public string levelName;
    public int levelIndex;
    public List<PlatformData> platforms = new List<PlatformData>();
    public Vector3 playerStartPos;
    public Vector3 cameraStartPos;
    public Color backgroundColor = new Color(0.027f, 0.082f, 0.125f);
}
