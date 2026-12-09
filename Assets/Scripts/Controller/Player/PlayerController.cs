using QFramework;
using UnityEngine;

namespace SixSquare
{
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour, IController
    {
        [SerializeField] PlayerConfig config;
        [SerializeField] PlayerVisuals visuals;

        readonly JumpCommand jump = new JumpCommand();
        readonly JumpCommand coyoteJump = new JumpCommand(true);
        readonly JumpCommand singleJump = new JumpCommand(canDoubleJump: false);
        readonly JumpCommand singleCoyoteJump = new JumpCommand(true, false);
        readonly SelectColorCommand red = new SelectColorCommand(GameColor.Red);
        readonly SelectColorCommand blue = new SelectColorCommand(GameColor.Blue);
        readonly SetGroundedCommand landed = new SetGroundedCommand(true);
        readonly SetGroundedCommand leftGround = new SetGroundedCommand(false);
        IPlayerModel model;
        CharacterController motor;
        float verticalSpeed;
        JumpKind activeJump;
        bool hasFailed;
        float airborneSeconds;
        float coyoteDeadline;

        public IArchitecture GetArchitecture() => GameArchitecture.Interface;
        public bool IsGrounded => model.IsGrounded;
        public int JumpsUsed => model.JumpsUsed;
        public GameColor CurrentColor => model.CurrentColor;
        public bool HasFailed => hasFailed;
        public bool HasFinished { get; private set; }
        bool IsRunOver => hasFailed || HasFinished;
        public PlayerFailureReason FailureReason { get; private set; }

        void Awake()
        {
            motor = GetComponent<CharacterController>();
            if (!visuals) visuals = GetComponentInChildren<PlayerVisuals>(true);
            model = this.GetModel<IPlayerModel>();
        }

        void OnEnable()
        {
            if (!config)
            {
                Debug.LogError("PlayerController requires a PlayerConfig asset.", this);
                enabled = false;
                return;
            }

            activeJump = JumpKind.None;
            airborneSeconds = 0f;
            coyoteDeadline = float.NegativeInfinity;
            hasFailed = false;
            HasFinished = false;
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
            if (!IsRunOver) this.SendCommand(new ResetPlayerCommand(grounded));
            if (!visuals || IsRunOver) return;
            if (grounded) visuals.PlayRun();
            else visuals.PlayAir();
        }

        void Update()
        {
            if (IsRunOver) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Input.GetKeyDown(KeyCode.Space)) TryJump();
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectColor(GameColor.Red);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectColor(GameColor.Blue);
            else if (Input.GetKeyDown(KeyCode.F))
                SelectColor(CurrentColor == GameColor.Red ? GameColor.Blue : GameColor.Red);
            if (IsRunOver) return;

            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (IsGrounded) verticalSpeed = -2f;
            float gravity = config.Gravity;
            float distanceY = verticalSpeed * dt - 0.5f * gravity * dt * dt;
            verticalSpeed -= gravity * dt;
            var flags = motor.Move(forward * (config.AirSpeed(activeJump) * dt) + Vector3.up * distanceY);
            if (IsRunOver) return;
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
            bool grounded = distanceY <= 0f && (flags & CollisionFlags.Below) != 0;
            if (grounded) activeJump = JumpKind.None;
            airborneSeconds = grounded ? 0f : airborneSeconds + dt;
            if (airborneSeconds > config.MaxAirborneSeconds)
            {
                Fail(PlayerFailureReason.AirborneTimeout);
                return;
            }
            if (grounded == IsGrounded) return;
            // Leaving a platform opens the coyote window; a normal jump already consumed it.
            // Landing or any airborne state clears stale windows before the next edge.
            if (grounded) coyoteDeadline = float.NegativeInfinity;
            else if (IsGrounded && JumpsUsed == 0 && config.CoyoteTime > 0f) coyoteDeadline = Time.time + config.CoyoteTime;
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
            if (IsRunOver || !collider) return;
            var block = collider.GetComponent<LevelBlock>();
            if (!block) block = collider.GetComponentInParent<LevelBlock>();
            if (block && !block.Matches(CurrentColor)) Fail(PlayerFailureReason.ColorMismatch);
        }

        void Fail(PlayerFailureReason reason)
        {
            if (IsRunOver) return;
            hasFailed = true;
            FailureReason = reason;
            this.SendCommand(leftGround);
            StopMotion();
            GetArchitecture().SendEvent(new PlayerFailedEvent(gameObject, reason));
        }

        internal void ReachFinish(LevelFinish finish)
        {
            if (IsRunOver || !isActiveAndEnabled) return;
            HasFinished = true;
            StopMotion();
            GetArchitecture().SendEvent(new LevelCompletedEvent(gameObject, finish));
        }

        void StopMotion()
        {
            verticalSpeed = 0f;
            if (visuals)
            {
                visuals.enabled = false;
                visuals.GetComponent<Animator>().speed = 0f;
            }
        }

        public JumpKind TryJump()
        {
            if (IsRunOver || !isActiveAndEnabled) return JumpKind.None;
            bool withinCoyoteTime = Time.time <= coyoteDeadline;
            JumpCommand command = config.CanDoubleJump
                ? (withinCoyoteTime ? coyoteJump : jump)
                : (withinCoyoteTime ? singleCoyoteJump : singleJump);
            var kind = this.SendCommand<JumpKind>(command);
            if (kind == JumpKind.None) return kind;
            coyoteDeadline = float.NegativeInfinity;
            activeJump = kind;
            verticalSpeed = config.JumpSpeed(kind);
            if (visuals)
            {
                if (kind == JumpKind.First) visuals.PlayFirstJump();
                else visuals.PlayDoubleJump();
            }
            return kind;
        }

        public bool SelectColor(GameColor color)
        {
            if (IsRunOver) return false;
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
