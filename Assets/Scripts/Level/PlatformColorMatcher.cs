using UnityEngine;

/// <summary>平台的颜色标记与碰撞对象绑定。</summary>
public class PlatformColorMatcher : MonoBehaviour
{
    [SerializeField] private PlatformColor platformColorType;
    public PlatformColor? PlatformColorType
    {
        get => platformColorType;
        set { if (value.HasValue) platformColorType = value.Value; }
    }
}
