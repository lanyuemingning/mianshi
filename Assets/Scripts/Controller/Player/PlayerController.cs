using QFramework;
using UnityEngine;

namespace SixSquare
{
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour, IController
    {
        [SerializeField, Min(0f)] float runSpeed = 8.5f;
        [SerializeField, Min(0f)] float firstJumpSpeed = 8.6f;
        [SerializeField, Min(0f)] float doubleJumpSpeed = 8.2f;
        [SerializeField, Min(0.01f)] float gravity = 34f;
        [SerializeField] PlayerVisuals visuals;
        [SerializeField, Min(0.01f)] float maxAirborneSeconds = 3f;
        [SerializeField, Min(0f)] float coyoteTime = 0.15f;

        readonly JumpCommand jump = new JumpCommand();
        readonly JumpCommand coyoteJump = new JumpCommand(true);
        readonly SelectColorCommand red = new SelectColorCommand(GameColor.Red);
        readonly SelectColorCommand blue = new SelectColorCommand(GameColor.Blue);
        readonly SetGroundedCommand landed = new SetGroundedCommand(true);
        readonly SetGroundedCommand leftGround = new SetGroundedCommand(false);
        IPlayerModel model;
        CharacterController motor;
        float verticalSpeed;
        bool hasFailed;
        float airborneSeconds;
        float coyoteDeadline;

        public IArchitecture GetArchitecture() => GameArchitecture.Interface;
        public bool IsGrounded => model.IsGrounded;
        public int JumpsUsed => model.JumpsUsed;
        public GameColor CurrentColor => model.CurrentColor;
        public bool HasFailed => hasFailed;
        public PlayerFailureReason FailureReason { get; private set; }

        void Awake()
        {
            motor = GetComponent<CharacterController>();
            if (!visuals) visuals = GetComponentInChildren<PlayerVisuals>(true);
            model = this.GetModel<IPlayerModel>();
        }

        void OnEnable()
        {
            airborneSeconds = 0f;
            coyoteDeadline = float.NegativeInfinity;
            hasFailed = false;
            FailureReason = PlayerFailureReason.None;
            verticalSpeed = 0f;
            this.SendCommand(new ResetPlayerCommand(false));
            // Reset first: Move may synchronously invoke collision callbacks.
            if (visuals)
            {
                visuals.enabled = true;
                var animator = visuals.GetComponent<Animator>();
                if (animator) animator.speed = 1f;
                visuals.SetColor(CurrentColor);
            }
            float probe = Mathf.Max(0.02f, motor.skinWidth + motor.minMoveDistance);
            bool grounded = (motor.Move(Vector3.down * probe) & CollisionFlags.Below) != 0;
            if (!hasFailed) this.SendCommand(new ResetPlayerCommand(grounded));
            if (!visuals || hasFailed) return;
            if (grounded) visuals.PlayRun();
            else visuals.PlayAir();
        }

        void Update()
        {
            if (hasFailed) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Input.GetKeyDown(KeyCode.Space)) TryJump();
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectColor(GameColor.Red);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectColor(GameColor.Blue);
            if (hasFailed) return;

            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (IsGrounded) verticalSpeed = -2f;
            float distanceY = verticalSpeed * dt - 0.5f * gravity * dt * dt;
            verticalSpeed -= gravity * dt;
            var flags = motor.Move(forward * (runSpeed * dt) + Vector3.up * distanceY);
            if (hasFailed) return;
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
            bool grounded = distanceY <= 0f && (flags & CollisionFlags.Below) != 0;
            airborneSeconds = grounded ? 0f : airborneSeconds + dt;
            if (airborneSeconds > maxAirborneSeconds)
            {
                Fail(PlayerFailureReason.AirborneTimeout);
                return;
            }
            if (grounded == IsGrounded) return;
            // Leaving a platform opens the coyote window; a normal jump already consumed it.
            // Landing or any airborne state clears stale windows before the next edge.
            if (grounded) coyoteDeadline = float.NegativeInfinity;
            else if (IsGrounded && JumpsUsed == 0 && coyoteTime > 0f) coyoteDeadline = Time.time + coyoteTime;
            else coyoteDeadline = float.NegativeInfinity;
            this.SendCommand(grounded ? landed : leftGround);
            if (!visuals) return;
            if (grounded) visuals.PlayRun();
            else visuals.PlayAir();
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            CheckBlock(hit.collider);
        }

        void OnTriggerEnter(Collider other) { CheckBlock(other); }
        void OnTriggerStay(Collider other) { CheckBlock(other); }

        void CheckBlock(Collider collider)
        {
            if (hasFailed || !collider) return;
            var block = collider.GetComponent<LevelBlock>();
            if (!block) block = collider.GetComponentInParent<LevelBlock>();
            if (block && !block.Matches(CurrentColor)) Fail(PlayerFailureReason.ColorMismatch);
        }

        void Fail(PlayerFailureReason reason)
        {
            if (hasFailed) return;
            hasFailed = true;
            FailureReason = reason;
            verticalSpeed = 0f;
            this.SendCommand(new SetGroundedCommand(false));
            if (visuals)
            {
                visuals.enabled = false;
                visuals.GetComponent<Animator>().speed = 0f;
            }
            GetArchitecture().SendEvent(new PlayerFailedEvent(gameObject, reason));
        }

        public JumpKind TryJump()
        {
            if (hasFailed) return JumpKind.None;
            var kind = this.SendCommand<JumpKind>(Time.time <= coyoteDeadline ? coyoteJump : jump);
            if (kind == JumpKind.None) return kind;
            coyoteDeadline = float.NegativeInfinity;
            verticalSpeed = kind == JumpKind.First ? firstJumpSpeed : doubleJumpSpeed;
            if (visuals)
            {
                if (kind == JumpKind.First) visuals.PlayFirstJump();
                else visuals.PlayDoubleJump();
            }
            return kind;
        }

        public bool SelectColor(GameColor color)
        {
            if (hasFailed) return false;
            bool changed = this.SendCommand<bool>(color == GameColor.Red ? red : blue);
            if (changed && visuals)
            {
                visuals.enabled = true;
                visuals.SetColor(CurrentColor);
                if (IsGrounded) visuals.PlayColorChange();
            }

            return changed;
        }
    }
}
