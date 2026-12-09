using UnityEngine;

namespace SixSquare
{
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "SixSquare/Player Config")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [Header("移动与落地")]
        [SerializeField, Min(0f)] float moveSpeed = 8.5f;
        [SerializeField, Min(0.01f)] float gravity = 34f;
        [Tooltip("离开平台后仍允许补第一跳的时间。设为 0 可关闭。")]
        [SerializeField, Min(0f)] float coyoteTime = 0.15f;
        [Tooltip("连续离地超过此时间即判失败，落地后计时清零。")]
        [SerializeField, Min(0.01f)] float maxAirborneSeconds = 3f;

        [Header("第一跳")]
        [SerializeField, Min(0.01f)] float jumpHeight = 1.0876471f;
        [Tooltip("起跳和落地处于同一高度时的水平距离。")]
        [SerializeField, Min(0f)] float jumpDistance = 4.3f;

        [Header("二段跳")]
        [SerializeField] bool canDoubleJump = true;
        [SerializeField, Min(0.01f)] float doubleJumpHeight = 0.9888235f;
        [Tooltip("二段跳后回到二段跳起跳高度时的水平距离。")]
        [SerializeField, Min(0f)] float doubleJumpDistance = 4.1f;

        public float MoveSpeed => moveSpeed;
        public float Gravity => gravity;
        public float CoyoteTime => coyoteTime;
        public float MaxAirborneSeconds => maxAirborneSeconds;
        public bool CanDoubleJump => canDoubleJump;

        public float JumpSpeed(JumpKind kind)
        {
            float height = kind == JumpKind.Double ? doubleJumpHeight : jumpHeight;
            return Mathf.Sqrt(2f * Gravity * height);
        }

        public float AirSpeed(JumpKind kind)
        {
            if (kind == JumpKind.None) return MoveSpeed;
            float distance = kind == JumpKind.Double ? doubleJumpDistance : jumpDistance;
            return distance / (2f * JumpSpeed(kind) / Gravity);
        }
    }
}
