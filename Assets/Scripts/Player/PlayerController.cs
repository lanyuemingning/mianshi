using UnityEngine;
using QFramework;

/// <summary>角色控制：自动前进、普通跳与长跳、落地颜色与终点判定、掉落失败。</summary>
[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(-50)]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float forwardSpeed = 7f;
    [SerializeField] private float jumpSpeed = 7.2f;
    [SerializeField] private float doubleJumpSpeed = 6.4f;
    [SerializeField] private float longJumpBonus = 1.8f;
    [SerializeField] private float longJumpHoldTime = 0.22f;
    [SerializeField] private float gravity = -24f;
    [SerializeField] private float deathHeight = -8f;

    [Header("Ground Check")]
    [SerializeField] private float groundProbeDistance = 1.4f;
    [SerializeField] private LayerMask groundLayers = ~0;

    private CharacterController controller;
    private Vector3 velocity;
    private float holdTimer;
    private bool longJumpBoosted;
    private int jumpsUsed;
    private int appliedColor = -1;
    private MaterialPropertyBlock colorBlock;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        colorBlock = new MaterialPropertyBlock();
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
        }

        if (input.ConsumeJump() && (grounded || jumpsUsed < 2))
        {
            bool isSecondJump = !grounded;
            velocity.y = isSecondJump ? doubleJumpSpeed : jumpSpeed;
            jumpsUsed = isSecondJump ? 2 : 1;
            holdTimer = 0f;
            longJumpBoosted = false;
        }

        if (input.IsJumpHeld() && !longJumpBoosted && velocity.y > 0f)
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= longJumpHoldTime)
            {
                velocity.y += longJumpBonus;
                longJumpBoosted = true;
            }
        }
        else if (!input.IsJumpHeld())
        {
            holdTimer = 0f;
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move((Vector3.right * forwardSpeed + Vector3.up * velocity.y) * Time.deltaTime);

        model.Position = transform.position;
        model.Velocity = velocity;
        model.IsGrounded = controller.isGrounded;
        model.IsJumping = !controller.isGrounded;

        CheckGround(model);
        ApplyColor(model);

        if (transform.position.y < deathHeight) model.TakeDamage("角色掉入平台间隙");
    }

    private void CheckGround(PlayerModel model)
    {
        if (!controller.isGrounded) return;
        Ray ray = new Ray(transform.position + Vector3.up * 0.2f, Vector3.down);
        if (!Physics.Raycast(ray, out RaycastHit hit, groundProbeDistance, groundLayers, QueryTriggerInteraction.Ignore)) return;

        var matcher = hit.collider.GetComponentInParent<PlatformColorMatcher>();
        if (matcher != null && matcher.PlatformColorType.HasValue
            && matcher.PlatformColorType.Value != (PlatformColor)model.ColorIndex)
        {
            model.TakeDamage("角色颜色与跑道颜色不一致");
            return;
        }

        if (hit.collider.CompareTag("Finish")) model.MarkFinished();
    }

    private void ApplyColor(PlayerModel model)
    {
        if (colorBlock == null || appliedColor == model.ColorIndex) return;
        appliedColor = model.ColorIndex;
        // 提亮一些，避免角色蓝色贴在深蓝跑道上时糊成一团。
        Color tint = Color.Lerp(model.Color, Color.white, 0.35f);
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            renderer.GetPropertyBlock(colorBlock);
            colorBlock.SetColor("_Color", tint);
            colorBlock.SetColor("_BaseColor", tint);
            renderer.SetPropertyBlock(colorBlock);
        }
    }

    /// <summary>关卡开始时重置物理状态并放置到起点。</summary>
    public void ResetForLevel(Vector3 position)
    {
        velocity = Vector3.zero;
        holdTimer = 0f;
        longJumpBoosted = false;
        jumpsUsed = 0;
        appliedColor = -1;
        if (controller == null) controller = GetComponent<CharacterController>();
        if (controller == null) return;
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
    }
}
