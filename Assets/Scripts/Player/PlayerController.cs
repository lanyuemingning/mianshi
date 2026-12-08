using UnityEngine;
using QFramework;

/// <summary>角色控制：自动前进、普通跳与长跳、落地颜色与终点判定、掉落失败。</summary>
[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(-50)]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    // 手感目标：普通跳约 1.1 米高、4.3 米远；长按加力到约 5.4 米；二段跳用于救场和远缺口。
    // 重力偏大是为了让起落干脆，避免“飘”起来没有跑酷感。
    [SerializeField] private float forwardSpeed = 8.5f;
    [SerializeField] private float jumpSpeed = 8.6f;
    [SerializeField] private float doubleJumpSpeed = 8.2f;
    [SerializeField] private float longJumpSpeedMultiplier = 1.28f;
    [SerializeField] private float longJumpHoldTime = 0.12f;
    [SerializeField] private float gravity = -34f;
    [SerializeField] private float deathHeight = -8f;

    [Header("Ground Check")]
    [SerializeField] private float groundProbeDistance = 1.4f;
    [SerializeField] private LayerMask groundLayers = ~0;

    private CharacterController controller;
    private Vector3 velocity;
    private float holdTimer;
    private bool longJumpBoosted;
    private int jumpsUsed;
    private bool externalJumpRequested;
    private bool externalJumpHold;
    private float airSpeedMultiplier = 1f;
    private bool wasGrounded = true;

    /// <summary>供自动测试用：请求一次跳跃，等效于按下跳跃键。</summary>
    public void RequestJump(bool hold = false)
    {
        externalJumpRequested = true;
        externalJumpHold = hold;
    }

    public float CurrentSpeed => forwardSpeed;
    public float Gravity => gravity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        var architecture = GameArchitecture.Interface;
        if (architecture.GetSystem<GameStateSystem>().CurrentState != GameStateSystem.GameState.Playing) return;

        var model = architecture.GetModel<PlayerModel>();
        if (model == null || model.IsDead) return;

        var input = architecture.GetSystem<InputSystem>();
        bool grounded = controller.isGrounded;
        if (grounded)
        {
            if (velocity.y < 0f) velocity.y = -2f;
            jumpsUsed = 0;
            airSpeedMultiplier = 1f;
        }

        bool jumpPressed = input.ConsumeJump() || externalJumpRequested;
        bool jumpHeld = input.IsJumpHeld() || externalJumpHold;
        externalJumpRequested = false;
        if (!jumpHeld) externalJumpHold = false;

        if (jumpPressed)
        {
            if (grounded)
            {
                velocity.y = jumpSpeed;
                jumpsUsed = 1;
                holdTimer = 0f;
                longJumpBoosted = false;
            }
            else if (jumpsUsed < 2)
            {
                // 空中再按一次是二段跳：不叠加当前上升速度，保证力度可预期。
                velocity.y = doubleJumpSpeed;
                jumpsUsed = 2;
                longJumpBoosted = true;
            }
        }

        if (jumpHeld && !longJumpBoosted && velocity.y > 0f)
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= longJumpHoldTime)
            {
                // 长跳只加水平速度，几乎不加高度：跳得更远，但不会“飘”在空中。
                longJumpBoosted = true;
                airSpeedMultiplier = longJumpSpeedMultiplier;
            }
        }
        else if (!jumpHeld)
        {
            holdTimer = 0f;
        }

        velocity.y += gravity * Time.deltaTime;
        float horizontalSpeed = forwardSpeed * airSpeedMultiplier;
        controller.Move((Vector3.right * horizontalSpeed + Vector3.up * velocity.y) * Time.deltaTime);

        model.Position = transform.position;
        model.Velocity = velocity;
        model.IsGrounded = controller.isGrounded;
        model.IsJumping = !controller.isGrounded;

        // 颜色只在“落地那一刻”判定：站在跑道上换色不会立刻判死，空中换色才是正确玩法。
        bool justLanded = controller.isGrounded && !wasGrounded;
        wasGrounded = controller.isGrounded;
        CheckGround(model, justLanded);

        if (transform.position.y < deathHeight) model.TakeDamage("角色掉入平台间隙");
    }

    private void CheckGround(PlayerModel model, bool justLanded)
    {
        if (!controller.isGrounded) return;
        Ray ray = new Ray(transform.position + Vector3.up * 0.2f, Vector3.down);
        if (!Physics.Raycast(ray, out RaycastHit hit, groundProbeDistance, groundLayers, QueryTriggerInteraction.Ignore)) return;

        if (justLanded)
        {
            var matcher = hit.collider.GetComponentInParent<PlatformColorMatcher>();
            if (matcher != null && matcher.PlatformColorType.HasValue
                && matcher.PlatformColorType.Value != (PlatformColor)model.ColorIndex)
            {
                model.TakeDamage("角色颜色与跑道颜色不一致");
                return;
            }
        }

        if (hit.collider.CompareTag("Finish")) model.MarkFinished();
    }

    /// <summary>关卡开始时重置物理状态并放置到起点。</summary>
    public void ResetForLevel(Vector3 position)
    {
        velocity = Vector3.zero;
        holdTimer = 0f;
        longJumpBoosted = false;
        airSpeedMultiplier = 1f;
        jumpsUsed = 0;
        if (controller == null) controller = GetComponent<CharacterController>();
        if (controller == null) return;
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
    }
}
