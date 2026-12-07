using UnityEngine;
using QFramework;

/// <summary>自动跑动、普通跳/长跳、平台颜色判定和掉落判定。</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float forwardSpeed = 7f;
    [SerializeField] private float jumpSpeed = 8.5f;
    [SerializeField] private float longJumpSpeed = 11f;
    [SerializeField] private float gravity = -22f;
    [SerializeField] private float deathHeight = -8f;
    [Header("Presentation")]
    [SerializeField] private Renderer playerRenderer;
    [SerializeField] private Animator animator;

    private CharacterController controller;
    private Vector3 velocity;
    private int lastColor = -1;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (playerRenderer == null) playerRenderer = GetComponentInChildren<Renderer>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        gameObject.tag = "Player";
    }

    private void Update()
    {
        var state = GameArchitecture.Interface.GetSystem<GameStateSystem>();
        if (state.CurrentState != GameStateSystem.GameState.Playing) return;
        var input = GameArchitecture.Interface.GetSystem<InputSystem>();
        var model = GameArchitecture.Interface.GetModel<PlayerModel>();

        bool grounded = controller.isGrounded;
        if (grounded && velocity.y < 0f) velocity.y = -2f;
        if (input.JumpPressed && grounded)
        {
            velocity.y = input.IsLongJumpPressed() ? longJumpSpeed : jumpSpeed;
            model.IsJumping = true;
        }
        velocity.y += gravity * Time.deltaTime;
        controller.Move((Vector3.right * forwardSpeed + Vector3.up * velocity.y) * Time.deltaTime);
        model.Position = transform.position;
        model.IsGrounded = controller.isGrounded;
        model.Velocity = velocity;
        model.IsJumping = !controller.isGrounded;
        UpdatePresentation(model, input);
        if (transform.position.y < deathHeight) model.TakeDamage("角色掉入平台缝隙");
        input.ResetJump();
    }

    private void UpdatePresentation(PlayerModel model, InputSystem input)
    {
        if (playerRenderer != null)
        {
            if (lastColor != model.ColorIndex)
            {
                playerRenderer.material = new Material(playerRenderer.sharedMaterial) { color = model.Color };
                lastColor = model.ColorIndex;
            }
        }
        if (animator != null)
        {
            animator.SetBool("isGrounded", controller.isGrounded);
            animator.SetFloat("verticalSpeed", velocity.y);
            animator.SetFloat("speed", forwardSpeed);
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!hit.collider.CompareTag("Platform") && !hit.collider.CompareTag("Finish")) return;
        var matcher = hit.collider.GetComponent<PlatformColorMatcher>();
        var model = GameArchitecture.Interface.GetModel<PlayerModel>();
        if (matcher != null && matcher.PlatformColorType.HasValue && matcher.PlatformColorType.Value != (PlatformColor)model.ColorIndex)
        {
            model.TakeDamage("角色颜色与跑道颜色不一致");
            return;
        }
        if (hit.collider.CompareTag("Finish")) model.MarkFinished();
    }
}
