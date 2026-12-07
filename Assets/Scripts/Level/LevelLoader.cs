using System.Collections.Generic;
using UnityEngine;
using System.IO;
using System.Linq;

/// <summary>
/// 关卡加载器 - 读取 JSON 关卡数据
/// </summary>
public static class LevelLoader
{
    /// <summary>
    /// 从 Resources 加载关卡数据
    /// </summary>
    public static LevelData LoadLevelData(int levelIndex)
    {
        // 首先尝试加载 JSON 文件
        var jsonLevelData = LoadJsonLevelData(levelIndex);
        if (jsonLevelData != null)
        {
            return ConvertToLevelData(jsonLevelData);
        }
        
        // 如果 JSON 不存在，使用默认关卡
        return CreateDefaultLevelData(levelIndex);
    }
    
    /// <summary>
    /// 从 Resources 加载 JSON 关卡数据
    /// </summary>
    private static JsonLevelData LoadJsonLevelData(int levelIndex)
    {
        string jsonString;
        TextAsset textAsset = Resources.Load<TextAsset>($"Level/Level{levelIndex}");
        
        if (textAsset != null)
        {
            jsonString = textAsset.text;
        }
        else
        {
            // 尝试直接读取文件
            string filePath = Path.Combine(Application.dataPath, "Resources", "Level", $"Level{levelIndex}.json");
            if (File.Exists(filePath))
            {
                jsonString = File.ReadAllText(filePath);
            }
            else
            {
                return null;
            }
        }
        
        return JsonUtility.FromJson<JsonLevelData>(jsonString);
    }
    
    /// <summary>
    /// 转换 JSON 数据为 LevelData
    /// </summary>
    private static LevelData ConvertToLevelData(JsonLevelData jsonLevel)
    {
        var levelData = new LevelData
        {
            levelName = jsonLevel.levelName,
            levelIndex = jsonLevel.levelIndex,
            platforms = new List<PlatformData>(),
            playerStartPos = jsonLevel.playerStartPos,
            cameraStartPos = jsonLevel.cameraStartPos,
            backgroundColor = jsonLevel.backgroundColor
        };
        
        foreach (var platform in jsonLevel.platforms)
        {
            levelData.platforms.Add(new PlatformData
            {
                position = platform.position,
                scale = platform.scale,
                colorType = ParseColorType(platform.colorType),
                isFinish = platform.isFinish,
                type = ParsePlatformType(platform.type)
            });
        }
        
        return levelData;
    }
    
    private static PlatformColor ParseColorType(string colorType)
    {
        switch (colorType?.ToLower())
        {
            case "blue": return PlatformColor.Blue;
            case "yellow": return PlatformColor.Yellow;
            case "red": return PlatformColor.Red;
            default: return PlatformColor.Blue;
        }
    }
    
    private static PlatformType ParsePlatformType(string platformType)
    {
        switch (platformType?.ToLower())
        {
            case "moving": return PlatformType.Moving;
            case "breakable": return PlatformType.Breakable;
            default: return PlatformType.Normal;
        }
    }
    
    /// <summary>
    /// 创建默认关卡数据
    /// </summary>
    private static LevelData CreateDefaultLevelData(int levelIndex)
    {
        var data = new LevelData
        {
            levelName = $"Level {levelIndex}",
            levelIndex = levelIndex,
            platforms = new List<PlatformData>(),
            playerStartPos = new Vector3(-5, 2, 0),
            cameraStartPos = new Vector3(-5, 3, -8),
            backgroundColor = new Color(0.027f, 0.082f, 0.125f)
        };
        
        // 生成基础平台序列
        float xPos = -5f;
        for (int i = 0; i < 8; i++)
        {
            data.platforms.Add(new PlatformData
            {
                position = new Vector3(xPos, 0, 0),
                scale = new Vector3(4f, 1, 1),
                colorType = (PlatformColor)(i % 3),
                isFinish = i == 7,
                type = PlatformType.Normal
            });
            xPos += Random.Range(2f, 5f);
        }
        
        return data;
    }
}
