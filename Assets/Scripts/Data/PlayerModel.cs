using UnityEngine;
using System.Collections.Generic;
using QFramework;

/// <summary>
/// 玩家模型 - 存储玩家数据
/// </summary>
public class PlayerModel : IModel
{
    private IArchitecture _architecture;
    public IArchitecture GetArchitecture() => _architecture;
    public void SetArchitecture(IArchitecture value) => _architecture = value;
    public bool Initialized { get; set; }
    
    [Header("Base Attributes")]
    public float speed = 8.0f;
    public float moveSpeed = 6.0f;
    public float jumpForce = 12.0f;
    public float longJumpForce = 16.0f;
    public float gravity = -18.0f;
    
    // 位置和速度
    public Vector3 Position { get; set; } = Vector3.zero;
    public Vector3 Velocity { get; set; } = Vector3.zero;
    
    // 状态
    public bool IsGrounded { get; set; } = false;
    public bool IsJumping { get; set; } = false;
    public bool IsLongJumping { get; set; } = false;
    public int JumpCount { get; set; } = 0;
    
    // 颜色
    public Color Color { get; set; } = Color.blue;
    public int ColorIndex { get; set; } = 0;
    
    // 游戏状态
    public bool IsDead { get; set; } = false;
    public string DeathReason { get; private set; } = "角色掉入平台缝隙";
    public bool HasFinished { get; set; } = false;
    public float GameTime { get; set; } = 0f;
    
    public void Init()
    {
        Reset();
    }
    
    public void Deinit()
    {
    }
    
    public void Reset()
    {
        Position = Vector3.zero;
        Velocity = Vector3.zero;
        IsGrounded = false;
        IsJumping = false;
        IsLongJumping = false;
        JumpCount = 0;
        Color = ColorData.AllColors[0];
        ColorIndex = 0;
        IsDead = false;
        DeathReason = "角色掉入平台缝隙";
        HasFinished = false;
        GameTime = 0f;
    }
    
    public void Move(float x)
    {
        var nextVelocity = Velocity;
        nextVelocity.x = x;
        Velocity = nextVelocity;
        var nextPosition = Position;
        nextPosition.x += x * Time.deltaTime;
        Position = nextPosition;
    }
    
    public void Jump(float force)
    {
        if (!IsJumping)
        {
            IsJumping = true;
            var nextVelocity = Velocity;
            nextVelocity.y = force;
            Velocity = nextVelocity;
            JumpCount++;
        }
    }
    
    public void ApplyGravity()
    {
        if (!IsGrounded)
        {
            var nextVelocity = Velocity;
            nextVelocity.y += gravity * Time.deltaTime;
            Velocity = nextVelocity;
        }
    }
    
    public void Land()
    {
        IsGrounded = true;
        IsJumping = false;
        IsLongJumping = false;
        JumpCount = 0;
        var nextVelocity = Velocity;
        nextVelocity.y = 0f;
        Velocity = nextVelocity;
    }
    
    public void TakeDamage(string reason)
    {
        IsDead = true;
        DeathReason = string.IsNullOrEmpty(reason) ? "角色掉入平台缝隙" : reason;
    }
    
    public void MarkFinished()
    {
        HasFinished = true;
    }
}
