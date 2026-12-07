using UnityEngine;

/// <summary>
/// 颜色配置 - 定义三种可变色
/// </summary>
public static class ColorData
{
    public static readonly Color Blue = new Color(0.215f, 0.725f, 0.984f);
    public static readonly Color Yellow = new Color(0.988f, 0.839f, 0.278f);
    public static readonly Color Red = new Color(0.988f, 0.333f, 0.463f);
    
    public static Color[] AllColors = { Blue, Yellow, Red };
    
    public static string GetColorName(int index)
    {
        return index switch
        {
            0 => "蓝色",
            1 => "黄色",
            2 => "红色",
            _ => "蓝色"
        };
    }
}
