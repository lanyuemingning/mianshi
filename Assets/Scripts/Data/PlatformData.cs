using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 平台数据 - 用于关卡配置
/// </summary>
[System.Serializable]
public class PlatformData
{
    // 平台位置和大小
    public Vector3 position;
    public Vector3 scale = new Vector3(1, 1, 1);
    
    // 颜色类型
    public PlatformColor colorType = PlatformColor.Blue;
    
    // 是否是终点平台
    public bool isFinish = false;
    
    // 平台类型
    public PlatformType type = PlatformType.Normal;
}

/// <summary>
/// 平台颜色枚举 - 对应三种可变色
/// </summary>
public enum PlatformColor
{
    Blue,    // 0
    Yellow,  // 1
    Red      // 2
}

/// <summary>
/// 平台类型
/// </summary>
public enum PlatformType
{
    Normal,    // 普通平台
    Moving,    // 移动平台（预留）
    Breakable  // 破碎平台（预留）
}
