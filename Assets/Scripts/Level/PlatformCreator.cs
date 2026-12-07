using UnityEngine;

/// <summary>按关卡数据创建带颜色、碰撞体的平台，并标记终点。</summary>
public static class PlatformCreator
{
    public static GameObject CreatePlatform(PlatformData data, Transform parent = null)
    {
        var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.name = data.isFinish ? "FinishPlatform" : $"Platform_{data.colorType}";

        if (parent != null) platform.transform.SetParent(parent, true);
        platform.transform.position = data.position;
        platform.transform.localScale = data.scale;
        platform.tag = data.isFinish ? "Finish" : "Platform";

        var matcher = platform.AddComponent<PlatformColorMatcher>();
        matcher.PlatformColorType = data.colorType;

        var renderer = platform.GetComponent<Renderer>();
        if (renderer != null)
        {
            var color = data.colorType switch
            {
                PlatformColor.Yellow => ColorData.Yellow,
                PlatformColor.Red => ColorData.Red,
                _ => ColorData.Blue
            };
            renderer.material.color = color;
            renderer.material.SetColor("_BaseColor", color);
        }

        return platform;
    }
}
