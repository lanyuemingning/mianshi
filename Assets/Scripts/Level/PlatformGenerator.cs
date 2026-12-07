using UnityEngine;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 平台生成器 - 用于 Editor 中生成测试平台
/// </summary>
[ExecuteAlways]
public class PlatformGenerator : MonoBehaviour
{
    [Header("Platform Settings")]
    public int platformCount = 8;
    public float minWidth = 3f;
    public float maxWidth = 6f;
    public float minHeight = 0f;
    public float maxHeight = 4f;
    public float minGap = 1.5f;
    public float maxGap = 4f;
    
    [Header("Colors")]
    public Color blueColor = new Color(0.215f, 0.725f, 0.984f);
    public Color yellowColor = new Color(0.988f, 0.839f, 0.278f);
    public Color redColor = new Color(0.988f, 0.333f, 0.463f);
    
    [Header("Properties")]
    public string platformTag = "Platform";
    
    void Update()
    {
#if UNITY_EDITOR
        if (Application.isPlaying) return;
        if (!EditorApplication.isPaused) GeneratePlatforms();
#endif
    }
    
    void OnValidate()
    {
        GeneratePlatforms();
    }
    
    void GeneratePlatforms()
    {
        // 清理现有平台
        foreach (Transform child in transform)
        {
            DestroyImmediate(child.gameObject);
        }
        
        float xPos = 0f;
        float yPos = 0f;
        
        for (int i = 0; i < platformCount; i++)
        {
            // 创建平台
            var platform = new GameObject($"Platform_{i}");
            platform.transform.SetParent(transform);
            
            // 设置位置
            var platformTransform = platform.transform;
            platformTransform.position = new Vector3(xPos, yPos, 0);
            
            // 设置大小
            var width = Random.Range(minWidth, maxWidth);
            var height = Random.Range(minHeight, maxHeight);
            var scale = new Vector3(width, 1, 1);
            platformTransform.localScale = scale;
            
            // 添加碰撞体
            var collider = platform.AddComponent<BoxCollider>();
            collider.size = new Vector3(width, 1, 1);
            
            // 设置颜色（循环三种颜色）
            var color = i % 3;
            var material = new Material(Shader.Find("Standard"));
            material.color = color switch
            {
                0 => blueColor,
                1 => yellowColor,
                2 => redColor,
                _ => blueColor
            };
            
            var renderer = platform.AddComponent<MeshRenderer>();
            renderer.material = material;
            
            // 添加标签
            platform.tag = platformTag;
            
            // 设置为终点
            if (i == platformCount - 1)
            {
                platform.tag = "Finish";
            }
            
            // 计算下一个平台位置
            var gap = Random.Range(minGap, maxGap);
            xPos += width / 2 + gap + width / 2;
            
            // 随机高度变化
            yPos += Random.Range(-1f, 1f);
            yPos = Mathf.Clamp(yPos, minHeight, maxHeight);
        }
    }
}
