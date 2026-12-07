using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// JSON Level Data - 用于读取 JSON 关卡文件
/// </summary>
[System.Serializable]
public class JsonLevelData
{
    public string levelName;
    public int levelIndex;
    public List<JsonPlatformData> platforms;
    public JsonVector3 playerStartPos;
    public JsonVector3 cameraStartPos;
    public JsonColor backgroundColor;
}

[System.Serializable]
public class JsonPlatformData
{
    public JsonVector3 position;
    public JsonVector3 scale;
    public string colorType;
    public bool isFinish;
    public string type;
}

[System.Serializable]
public class JsonVector3
{
    public float x, y, z;
    
    public static implicit operator Vector3(JsonVector3 j) => new Vector3(j.x, j.y, j.z);
}

[System.Serializable]
public class JsonColor
{
    public float r, g, b;
    
    public static implicit operator Color(JsonColor j) => new Color(j.r, j.g, j.b);
}
