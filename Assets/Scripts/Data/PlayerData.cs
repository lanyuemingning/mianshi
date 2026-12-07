using UnityEngine;

/// <summary>
/// 角色数据模型 - 存储玩家状态
/// </summary>
[System.Serializable]
public class PlayerData
{
    // 基础属性
    public float speed = 8.0f;
    public float moveSpeed = 6.0f;
    public float jumpForce = 12.0f;
    public float longJumpForce = 16.0f;
    public float gravity = -18.0f;
    
    // 状态
    public Vector3 position;
    public Vector3 velocity;
    public bool isGrounded = false;
    public bool isJumping = false;
    public bool isLongJumping = false;
    public int jumpCount = 0;
    
    // 颜色
    public Color color = Color.blue;
    public int colorIndex = 0;
    
    // 动画参数
    public float animSpeed = 1.0f;
    public float animDirection = 1.0f;
}
