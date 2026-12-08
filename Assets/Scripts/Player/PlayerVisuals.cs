using UnityEngine;
using QFramework;

/// <summary>
/// 角色外观与动画状态机。
/// 原始 player1.FBX 的蒙皮绑定带错误缩放，任何导入方式都渲染成散块，
/// 因此这里用基本体构建可读性稳定的跑者，并用程序化动画驱动：
/// Run（跑步摆臂摆腿）/ JumpStart（起跳）/ JumpHold（滞空）/ Land（落地缓冲）。
/// </summary>
public class PlayerVisuals : MonoBehaviour
{
    private enum VisualState { Run, JumpStart, JumpHold, Land }

    [SerializeField] private float bodyScale = 1f;

    private Transform visualRoot;
    private Transform torso;
    private Transform head;
    private Transform leftArm;
    private Transform rightArm;
    private Transform leftLeg;
    private Transform rightLeg;

    private VisualState state = VisualState.Run;
    private float stateTimer;
    private float runPhase;
    private float landTimer;
    private bool wasPlaying;
    private int lastColor = -1;
    private PlayerModel cachedModel;
    private Material characterMaterial;
    private Material limbMaterial;
    private Material visorMaterial;

    private void Awake()
    {
        BuildVisual();
        EnterState(VisualState.Run);
    }

    /// <summary>用基本体拼一个比例清晰的跑者：躯干、头、双臂、双腿。</summary>
    private void BuildVisual()
    {
        // 场景环境光很弱，角色改用 Unlit 材质；再用三档色阶区分躯干、四肢和面罩，
        // 否则各部件颜色一样会糊成一团。
        Shader shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Standard");
        characterMaterial = new Material(shader) { name = "RuntimeCharacter", color = ColorData.Blue };
        limbMaterial = new Material(shader) { name = "RuntimeCharacterLimb", color = ColorData.Blue * 0.72f };
        visorMaterial = new Material(shader) { name = "RuntimeCharacterVisor", color = Color.white };

        visualRoot = new GameObject("CharacterVisual").transform;
        visualRoot.SetParent(transform, false);
        visualRoot.localPosition = Vector3.zero;
        visualRoot.localRotation = Quaternion.identity;
        visualRoot.localScale = Vector3.one * bodyScale;

        // 朝向 +X：肩膀沿 Z 展开、身体前后厚度在 X，否则看起来像侧着身子。
        torso = Box("Torso", visualRoot, new Vector3(0f, 1.05f, 0f), new Vector3(0.42f, 0.72f, 0.62f), characterMaterial);
        head = Box("Head", visualRoot, new Vector3(0f, 1.62f, 0f), new Vector3(0.42f, 0.44f, 0.46f), characterMaterial);

        // 深色面罩贴在头的 +X 正面，正面一眼能认出朝向。
        Box("Visor", head, new Vector3(0.23f, 0.02f, 0f), new Vector3(0.09f, 0.13f, 0.3f), visorMaterial);

        leftArm = Box("ArmL", visualRoot, new Vector3(0f, 1.33f, 0.36f), new Vector3(0.17f, 0.5f, 0.17f), limbMaterial);
        rightArm = Box("ArmR", visualRoot, new Vector3(0f, 1.33f, -0.36f), new Vector3(0.17f, 0.5f, 0.17f), limbMaterial);

        leftLeg = Box("LegL", visualRoot, new Vector3(0f, 0.42f, 0.15f), new Vector3(0.2f, 0.62f, 0.2f), limbMaterial);
        rightLeg = Box("LegR", visualRoot, new Vector3(0f, 0.42f, -0.15f), new Vector3(0.2f, 0.62f, 0.2f), limbMaterial);
    }

    private Transform Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = size;
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        return go.transform;
    }

    private void Update()
    {
        if (visualRoot == null) return;

        IArchitecture architecture = GameArchitecture.Interface;
        if (architecture == null) return;

        GameStateSystem.GameState gameState = architecture.GetSystem<GameStateSystem>().CurrentState;
        bool frozen = gameState == GameStateSystem.GameState.Paused
                      || gameState == GameStateSystem.GameState.GameOver
                      || gameState == GameStateSystem.GameState.GameWin;

        cachedModel ??= architecture.GetModel<PlayerModel>();
        if (cachedModel != null) ApplyColor(cachedModel);

        if (frozen)
        {
            Animate(0f);
            return;
        }

        if (gameState == GameStateSystem.GameState.Menu)
        {
            if (state != VisualState.Run) EnterState(VisualState.Run);
            wasPlaying = false;
            Animate(Time.deltaTime * 0.6f);
            return;
        }

        if (!wasPlaying)
        {
            wasPlaying = true;
            EnterState(VisualState.Run);
        }

        bool grounded = cachedModel == null || cachedModel.IsGrounded;
        stateTimer += Time.deltaTime;

        switch (state)
        {
            case VisualState.Run:
                if (!grounded) EnterState(VisualState.JumpStart);
                break;

            case VisualState.JumpStart:
                if (grounded) EnterState(VisualState.Land);
                else if (stateTimer > 0.16f) EnterState(VisualState.JumpHold);
                break;

            case VisualState.JumpHold:
                if (grounded) EnterState(VisualState.Land);
                break;

            case VisualState.Land:
                landTimer += Time.deltaTime;
                if (landTimer > 0.16f) EnterState(grounded ? VisualState.Run : VisualState.JumpHold);
                break;
        }

        Animate(Time.deltaTime);
    }

    private void EnterState(VisualState next)
    {
        state = next;
        stateTimer = 0f;
        if (next == VisualState.Land) landTimer = 0f;
    }

    /// <summary>程序化动画：跑步摆腿摆臂、起跳蹬腿、滞空收腿、落地缓冲。</summary>
    private void Animate(float deltaTime)
    {
        float swing = 0f;
        float armSwing = 0f;
        float legBend = 0f;
        float bodyTilt = 0f;
        float bodyDrop = 0f;

        switch (state)
        {
            case VisualState.Run:
                runPhase += deltaTime * 11f;
                float s = Mathf.Sin(runPhase);
                swing = s * 34f;
                armSwing = -s * 30f;
                legBend = Mathf.Abs(Mathf.Cos(runPhase)) * 8f;
                bodyTilt = 6f;
                bodyDrop = Mathf.Abs(s) * 0.045f;
                break;

            case VisualState.JumpStart:
                swing = -18f;
                armSwing = -55f;
                legBend = 26f;
                bodyTilt = -6f;
                break;

            case VisualState.JumpHold:
                swing = 12f;
                armSwing = -38f;
                legBend = 34f;
                bodyTilt = 4f;
                break;

            case VisualState.Land:
                float t = Mathf.Clamp01(landTimer / 0.16f);
                swing = Mathf.Lerp(-14f, 0f, t);
                armSwing = Mathf.Lerp(20f, 0f, t);
                legBend = Mathf.Lerp(30f, 0f, t);
                bodyDrop = (1f - t) * 0.16f;
                break;
        }

        // 角色朝 +X 前进，前后摆动是绕 Z 轴；绕 X 会变成左右摇摆。
        if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(0f, 0f, swing + legBend);
        if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(0f, 0f, -swing + legBend);
        if (leftArm != null) leftArm.localRotation = Quaternion.Euler(0f, 0f, armSwing);
        if (rightArm != null) rightArm.localRotation = Quaternion.Euler(0f, 0f, -armSwing);

        if (visualRoot != null)
        {
            visualRoot.localPosition = new Vector3(0f, -bodyDrop, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, 0f);
        }
        if (torso != null) torso.localRotation = Quaternion.Euler(0f, 0f, -bodyTilt);
        if (head != null) head.localRotation = Quaternion.Euler(0f, 0f, -bodyTilt * 0.5f);
    }

    private void ApplyColor(PlayerModel model)
    {
        if (lastColor == model.ColorIndex || characterMaterial == null) return;
        lastColor = model.ColorIndex;
        Color tint = Color.Lerp(model.Color, Color.white, 0.2f);
        characterMaterial.color = tint;
        characterMaterial.SetColor("_Color", tint);
        if (limbMaterial != null)
        {
            Color limb = tint * 0.72f;
            limb.a = 1f;
            limbMaterial.color = limb;
            limbMaterial.SetColor("_Color", limb);
        }
    }
}
