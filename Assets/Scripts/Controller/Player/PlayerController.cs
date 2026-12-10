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
        float runStartZ;
        float maxRunDistance;
        const int WaterLayer = 4; // Unity built-in Water layer.
        float coyoteDeadline;
        float longJumpHoldRemaining;
        float longJumpHeldTime;
        float longJumpHorizontalSpeed;
        bool longJumpHolding;
        float runSpeedMultiplier = 1f;
        Animator motionAnimator;
        LevelBlock landingBlock;

        public float RunSpeedMultiplier => runSpeedMultiplier;
        public void SetRunSpeedMultiplier(float value) => runSpeedMultiplier = Mathf.Max(0.1f, value);

        public IArchitecture GetArchitecture() => GameArchitecture.Interface;
        public bool IsGrounded => model != null && model.IsGrounded;
        public int JumpsUsed => model != null ? model.JumpsUsed : 0;
        public GameColor CurrentColor => model != null ? model.CurrentColor : GameDefine.StartingColor;
        public bool HasFailed => hasFailed;
        public bool HasFinished { get; private set; }
        public float RunStartZ => runStartZ;
        public float RunDistance => maxRunDistance;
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
            runStartZ = transform.position.z;
            maxRunDistance = 0f;
            if (model == null) model = this.GetModel<IPlayerModel>();
            if (!config)
            {
                Debug.LogError("PlayerController requires a PlayerConfig asset.", this);
                enabled = false;
                return;
            }

            activeJump = JumpKind.None;
            coyoteDeadline = float.NegativeInfinity;
            hasFailed = false;
            HasFinished = false;
            FailureReason = PlayerFailureReason.None;
            verticalSpeed = 0f;
            longJumpHoldRemaining = 0f;
            longJumpHeldTime = 0f;
            longJumpHorizontalSpeed = 0f;
            longJumpHolding = false;
            runSpeedMultiplier = 1f;
            this.SendCommand(new ResetPlayerCommand(false));
            // Reset first: Move may synchronously invoke collision callbacks.
            if (visuals)
            {
                visuals.enabled = true;
                motionAnimator = visuals.GetComponent<Animator>();
                if (motionAnimator) motionAnimator.speed = 1f;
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
            maxRunDistance = Mathf.Max(maxRunDistance, Mathf.Max(0f, transform.position.z - runStartZ));
            if (IsRunOver) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool startedJump = Input.GetKeyDown(KeyCode.Space) && TryJump() != JumpKind.None;
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectColor(GameColor.Red);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectColor(GameColor.Blue);
            else if (Input.GetKeyDown(KeyCode.F))
                SelectColor(CurrentColor == GameColor.Red ? GameColor.Blue : GameColor.Red);
            if (IsRunOver) return;

            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (IsGrounded && !startedJump)
            {
                verticalSpeed = -2f;
                longJumpHoldRemaining = 0f;
                longJumpHeldTime = 0f;
                longJumpHorizontalSpeed = 0f;
                longJumpHolding = false;
            }
            float gravity = config.Gravity;
            bool holdLongJump = config.Ability == PlayerConfig.AirAbility.ChargedLongJump && longJumpHolding && Input.GetKey(KeyCode.Space);
            float movementDt = dt;
            float frameStartSpeed = verticalSpeed;
            if (config.Ability == PlayerConfig.AirAbility.Glide && !IsGrounded && activeJump == JumpKind.First && Input.GetKey(KeyCode.Space))
                frameStartSpeed = Mathf.Max(frameStartSpeed, -config.GlideFallSpeed);
            float distanceY;
            if (config.Ability == PlayerConfig.AirAbility.ChargedLongJump && activeJump == JumpKind.First)
            {
                if (holdLongJump)
                {
                    float holdDt = Mathf.Min(dt, longJumpHoldRemaining);
                    float liftAcceleration = config.LongJumpLift - gravity;
                    distanceY = verticalSpeed * holdDt + 0.5f * liftAcceleration * holdDt * holdDt;
                    verticalSpeed += liftAcceleration * holdDt;
                    longJumpHoldRemaining -= holdDt;
                    longJumpHeldTime += holdDt;
                    float fallDt = dt - holdDt;
                    distanceY += verticalSpeed * fallDt - 0.5f * gravity * fallDt * fallDt;
                    verticalSpeed -= gravity * fallDt;
                    if (longJumpHoldRemaining <= 0f) longJumpHolding = false;
                }
                else
                {
                    longJumpHolding = false;
                    distanceY = verticalSpeed * dt - 0.5f * gravity * dt * dt;
                    verticalSpeed -= gravity * dt;
                    longJumpHorizontalSpeed = config.LongJumpAirSpeed(longJumpHeldTime);
                }
            }
            else
            {
                float fallStartSpeed = frameStartSpeed;
                if (config.Ability == PlayerConfig.AirAbility.Glide && !IsGrounded && activeJump == JumpKind.First && Input.GetKey(KeyCode.Space))
                    fallStartSpeed = Mathf.Max(fallStartSpeed, -config.GlideFallSpeed);
                distanceY = fallStartSpeed * dt - 0.5f * gravity * dt * dt;
                verticalSpeed = fallStartSpeed - gravity * dt;
            }
            var airSpeed = config.Ability == PlayerConfig.AirAbility.ChargedLongJump && activeJump == JumpKind.First
                ? (longJumpHorizontalSpeed > 0f ? longJumpHorizontalSpeed : config.LongJumpAirSpeed(longJumpHeldTime))
                : config.AirSpeed(activeJump);
            if (motionAnimator) motionAnimator.speed = runSpeedMultiplier;
            landingBlock = null;
            var flags = motor.Move(forward * (airSpeed * runSpeedMultiplier * dt) + Vector3.up * distanceY);
            if (IsRunOver) return;
            bool landedThisFrame = distanceY <= 0f && (flags & CollisionFlags.Below) != 0;
            bool bounced = landedThisFrame && landingBlock && landingBlock.Matches(CurrentColor) && landingBlock.TryLand(this);
            landingBlock = null;
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
            bool grounded = distanceY <= 0f && (flags & CollisionFlags.Below) != 0;
            if (bounced)
            {
                grounded = false;
                activeJump = JumpKind.None;
                longJumpHolding = false;
                longJumpHoldRemaining = 0f;
                longJumpHeldTime = 0f;
                longJumpHorizontalSpeed = 0f;
                coyoteDeadline = float.NegativeInfinity;
            }
            else if (grounded)
            {
                activeJump = JumpKind.None;
                longJumpHolding = false;
                longJumpHoldRemaining = 0f;
                longJumpHeldTime = 0f;
                longJumpHorizontalSpeed = 0f;
            }
            if (grounded == IsGrounded && !bounced) return;
            // Leaving a platform opens the coyote window; a normal jump already consumed it.
            // Landing or any airborne state clears stale windows before the next edge.
            if (grounded) coyoteDeadline = float.NegativeInfinity;
            else if (IsGrounded && JumpsUsed == 0 && config.CoyoteTime > 0f) coyoteDeadline = Time.time + config.CoyoteTime;
            else coyoteDeadline = float.NegativeInfinity;
            this.SendCommand(grounded ? landed : leftGround);
            if (!visuals || bounced) return;
            if (grounded) visuals.PlayRun();
            else visuals.PlayAir();
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            CheckBlock(hit.collider);
            var block = hit.collider.GetComponent<LevelBlock>() ?? hit.collider.GetComponentInParent<LevelBlock>();
            if (block && block.ShatterOnLanding && block.Matches(CurrentColor) && hit.normal.y > 0.7f)
                landingBlock = block;
        }

        void OnTriggerEnter(Collider other) { CheckBlock(other); }
        void OnTriggerStay(Collider other) { CheckBlock(other); }

        void CheckBlock(Collider collider)
        {
            if (IsRunOver || !isActiveAndEnabled || !collider) return;
            var block = collider.GetComponent<LevelBlock>();
            if (!block) block = collider.GetComponentInParent<LevelBlock>();
            if (collider.gameObject.layer == WaterLayer)
            {
                Fail(PlayerFailureReason.WaterContact);
                return;
            }
            if (block && !block.Matches(CurrentColor)) Fail(PlayerFailureReason.ColorMismatch);
        }

        void Fail(PlayerFailureReason reason)
        {
            if (IsRunOver) return;
            hasFailed = true;
            maxRunDistance = Mathf.Max(maxRunDistance, Mathf.Max(0f, transform.position.z - runStartZ));
            FailureReason = reason;
            this.SendCommand(leftGround);
            StopMotion();
            GetArchitecture().SendEvent(new PlayerFailedEvent(gameObject, reason));
        }

        internal void ReachFinish(LevelFinish finish)
        {
            if (IsRunOver || !isActiveAndEnabled) return;
            HasFinished = true;
            maxRunDistance = Mathf.Max(maxRunDistance, Mathf.Max(0f, transform.position.z - runStartZ));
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

        internal void BounceFromBlock()
        {
            if (IsRunOver || !isActiveAndEnabled) return;
            activeJump = JumpKind.First;
            longJumpHolding = false;
            longJumpHoldRemaining = 0f;
            verticalSpeed = config.JumpSpeed(JumpKind.First);
            coyoteDeadline = float.NegativeInfinity;
            this.SendCommand(new ResetJumpForBounceCommand());
            if (!IsGrounded) this.SendCommand(leftGround);
            if (visuals)
            {
                visuals.enabled = true;
                var animator = visuals.GetComponent<Animator>();
                if (animator) animator.speed = 1f;
                visuals.PlayFirstJump();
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
            if (kind == JumpKind.First && config.Ability == PlayerConfig.AirAbility.ChargedLongJump)
            {
                longJumpHolding = true;
                longJumpHeldTime = 0f;
                longJumpHorizontalSpeed = 0f;
                longJumpHoldRemaining = config.LongJumpHoldTime;
            }
            else
            {
                longJumpHolding = false;
                longJumpHoldRemaining = 0f;
            }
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
                visuals.PlayColorChange();
            }

            return changed;
        }
    }
}
