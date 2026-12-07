using UnityEngine;

/// <summary>按 JSON 关卡数据创建有颜色、碰撞体和终点标记的平台。</summary>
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
        renderer.material.color = data.colorType switch
        {
            PlatformColor.Blue => ColorData.Blue,
            PlatformColor.Yellow => ColorData.Yellow,
            PlatformColor.Red => ColorData.Red,
            _ => Color.white
        };
        if (data.isFinish)
        {
            var finish = platform.AddComponent<FinishDetector>();
            var collider = platform.GetComponent<BoxCollider>();
            collider.isTrigger = false;
        }
        return platform;
    }
}
