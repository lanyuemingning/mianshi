using UnityEngine;

namespace SixSquare
{
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "SixSquare/Player Config")]
    public sealed class PlayerConfig : ScriptableObject
    {
        public enum AirAbility { None, Glide, ChargedLongJump }

        [Header("角色能力")]
        [SerializeField] AirAbility airAbility = AirAbility.None;
        [Tooltip("滑翔时允许的最大下落速度。")]
        [SerializeField, Min(0.1f)] float glideFallSpeed = 2f;
        [Tooltip("按住跳跃键时的最大额外上升时间。")]
        [SerializeField, Min(0f)] float longJumpHoldTime = 0.45f;
        [Tooltip("按住跳跃键时的向上推力加速度，会抵消基础重力。")]
        [SerializeField, Min(0f)] float longJumpLift = 18f;

        [Header("移动与落地")]
        [SerializeField, Min(0f)] float moveSpeed = 8.5f;
        [SerializeField, Min(0.01f)] float gravity = 34f;
        [Tooltip("离开平台后仍允许补第一跳的时间。设为 0 可关闭。")]
        [SerializeField, Min(0f)] float coyoteTime = 0.15f;

        [Header("第一跳")]
        [SerializeField, Min(0.01f)] float jumpHeight = 1.0876471f;
        [Tooltip("起跳和落地处于同一高度时的水平距离。")]
        [SerializeField, Min(0f)] float jumpDistance = 4.3f;

        [Header("二段跳")]
        [SerializeField] bool canDoubleJump = true;
        [SerializeField, Min(0.01f)] float doubleJumpHeight = 0.9888235f;
        [Tooltip("二段跳后回到起跳高度时期望的水平距离。低于奔跑速度时仍保持奔跑速度。")]
        [SerializeField, Min(0f)] float doubleJumpDistance = 4.1f;

        public float MoveSpeed => moveSpeed;
        public float Gravity => gravity;
        public float CoyoteTime => coyoteTime;
        public bool CanDoubleJump => airAbility == AirAbility.None && canDoubleJump;
        public AirAbility Ability => airAbility;
        public float GlideFallSpeed => glideFallSpeed;
        public float LongJumpHoldTime => longJumpHoldTime;
        public float LongJumpLift => longJumpLift;
        public float LongJumpDistance => jumpDistance + doubleJumpDistance;
        public float LongJumpAirTime
        {
            get
            {
                float hold = LongJumpHoldTime;
                float initialSpeed = JumpSpeed(JumpKind.First);
                float holdAcceleration = LongJumpLift - Gravity;
                float heightAtRelease = initialSpeed * hold + 0.5f * holdAcceleration * hold * hold;
                float speedAtRelease = initialSpeed + holdAcceleration * hold;
                float fallTime = (speedAtRelease + Mathf.Sqrt(speedAtRelease * speedAtRelease + 2f * Gravity * heightAtRelease)) / Gravity;
                return hold + fallTime;
            }
        }
        public float LongJumpHeightAtRelease(float heldTime)
        {
            float hold = Mathf.Clamp(heldTime, 0f, LongJumpHoldTime);
            float initialSpeed = JumpSpeed(JumpKind.First);
            float holdAcceleration = LongJumpLift - Gravity;
            return initialSpeed * hold + 0.5f * holdAcceleration * hold * hold;
        }

        public float LongJumpSpeedAtRelease(float heldTime)
        {
            float hold = Mathf.Clamp(heldTime, 0f, LongJumpHoldTime);
            return JumpSpeed(JumpKind.First) + (LongJumpLift - Gravity) * hold;
        }

        public float LongJumpAirSpeed(float heldTime)
        {
            float hold = Mathf.Clamp(heldTime, 0f, LongJumpHoldTime);
            float riseSpeed = LongJumpSpeedAtRelease(hold);
            float height = Mathf.Max(0f, LongJumpHeightAtRelease(hold));
            float fallTime = (riseSpeed + Mathf.Sqrt(riseSpeed * riseSpeed + 2f * Gravity * height)) / Gravity;
            float airTime = Mathf.Max(0.01f, hold + fallTime);
            float chargeFraction = LongJumpHoldTime > 0f ? hold / LongJumpHoldTime : 0f;
            float targetDistance = jumpDistance + doubleJumpDistance * chargeFraction;
            return Mathf.Max(MoveSpeed, targetDistance / airTime);
        }

        public float JumpSpeed(JumpKind kind)
        {
            float height = kind == JumpKind.Double ? doubleJumpHeight : jumpHeight;
            return Mathf.Sqrt(2f * Gravity * height);
        }

        public float AirSpeed(JumpKind kind)
        {
            if (kind == JumpKind.None) return MoveSpeed;
            float distance = kind == JumpKind.Double ? doubleJumpDistance : jumpDistance;
            float hangTime = 2f * JumpSpeed(kind) / Gravity;
            float ballistic = hangTime > 0.01f ? distance / hangTime : MoveSpeed;
            // Double jump used to derive ~8 m/s from its shorter hop and drop below the 12 m/s run.
            return Mathf.Max(MoveSpeed, ballistic);
        }
    }
}
