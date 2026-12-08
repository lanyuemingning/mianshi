using UnityEngine;

/// <summary>
/// 角色外观：使用素材包 player1.FBX 及其内嵌 run / jump_start / jump_holding / change_color 动画。
/// 模型会按目标身高自动缩放并对齐脚底，避免因 FBX 单位或绑定姿态导致大小、位置异常。
/// </summary>
public class PlayerVisuals : MonoBehaviour
{
    [Header("Source")]
    [SerializeField] private string resourcePath = "Player/player1";
    [SerializeField] private bool useProvidedModel = true;
    [SerializeField] private bool fallbackToProcedural = true;

    [Header("Fitting")]
    [SerializeField] private float targetHeight = 1.8f;
    [SerializeField] private float facingYaw = 90f;

    private Animation legacyAnimation;
    private SkinnedMeshRenderer[] skinnedMeshes;
    private Renderer[] renderers;
    private AnimationClip runClip, jumpStartClip, jumpHoldClip, changeColorClip;
    private bool wasGrounded = true;
    private int lastColor = -1;

    private void Awake()
    {
        if (useProvidedModel && TryBuildProvidedModel()) return;
        if (fallbackToProcedural) BuildProceduralFallback();
        else Debug.LogError("[PlayerVisuals] 角色 FBX 不可用，且已关闭程序化备份。");
    }

    private bool TryBuildProvidedModel()
    {
        var prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null)
        {
            Debug.LogError($"[PlayerVisuals] 找不到 Resources/{resourcePath}.FBX，请确认素材已导入。");
            return false;
        }

        var model = Instantiate(prefab, transform);
        model.name = "ProvidedPlayerModel_player1";
        model.transform.localRotation = Quaternion.Euler(0f, facingYaw, 0f);
        model.transform.localScale = Vector3.one;
        model.transform.localPosition = Vector3.zero;

        renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0)
        {
            Debug.LogError("[PlayerVisuals] FBX 里没有可渲染的 Renderer。");
            Destroy(model);
            return false;
        }

        skinnedMeshes = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var mesh in skinnedMeshes) mesh.updateWhenOffscreen = true;

        FitModelToCharacter(model);

        legacyAnimation = model.GetComponent<Animation>() ?? model.GetComponentInChildren<Animation>();
        if (legacyAnimation != null)
        {
            legacyAnimation.playAutomatically = false;
            legacyAnimation.cullingType = AnimationCullingType.AlwaysAnimate;
            CollectLegacyClips();
            AddAndPlayLegacy(runClip, 0f);
        }

        var animator = model.GetComponent<Animator>() ?? model.GetComponentInChildren<Animator>();
        Debug.Log($"[PlayerVisuals] 已使用素材角色 {resourcePath}：Renderer={renderers.Length}，" +
                  $"Legacy={(legacyAnimation != null)}，Animator={(animator != null)}，" +
                  $"run={(runClip != null)}，jump_start={(jumpStartClip != null)}，jump_holding={(jumpHoldClip != null)}，change_color={(changeColorClip != null)}");
        return true;
    }

    /// <summary>按实际蒙皮包围盒缩放并对齐，脚底落在角色根节点，身高等于 targetHeight。</summary>
    private void FitModelToCharacter(GameObject model)
    {
        Bounds bounds = MeasureBounds(model);
        if (bounds.size.y <= 0.0001f)
        {
            Debug.LogWarning("[PlayerVisuals] 测量到的模型高度为 0，保持原始缩放。");
            return;
        }

        float scale = targetHeight / bounds.size.y;
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, -bounds.center.z * scale);

        Debug.Log($"[PlayerVisuals] 模型适配：原始高 {bounds.size.y:F2}，缩放 {scale:F3}，脚底偏移 {(-bounds.min.y * scale):F2}");
    }

    private Bounds MeasureBounds(GameObject model)
    {
        bool has = false;
        Bounds result = new Bounds();

        foreach (var smr in skinnedMeshes != null ? skinnedMeshes : new SkinnedMeshRenderer[0])
        {
            var mesh = new Mesh();
            smr.BakeMesh(mesh);
            var b = TransformBounds(mesh.bounds, smr.transform);
            Destroy(mesh);
            if (!has) { result = b; has = true; } else result.Encapsulate(b);
        }

        foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null) continue;
            var b = TransformBounds(filter.sharedMesh.bounds, filter.transform);
            if (!has) { result = b; has = true; } else result.Encapsulate(b);
        }

        if (!has) result = new Bounds(model.transform.position, Vector3.one);
        return result;
    }

    /// <summary>把局部包围盒转换到角色根节点空间（含旋转），得到轴对齐包围盒。</summary>
    private Bounds TransformBounds(Bounds local, Transform source)
    {
        var result = new Bounds();
        bool first = true;
        Vector3 center = local.center;
        Vector3 extents = local.extents;

        for (int i = 0; i < 8; i++)
        {
            var corner = center + new Vector3(
                ((i & 1) == 0 ? -1f : 1f) * extents.x,
                ((i & 2) == 0 ? -1f : 1f) * extents.y,
                ((i & 4) == 0 ? -1f : 1f) * extents.z);
            var world = source.TransformPoint(corner);
            var point = transform.InverseTransformPoint(world);
            if (first) { result = new Bounds(point, Vector3.zero); first = false; }
            else result.Encapsulate(point);
        }

        return result;
    }

    private void CollectLegacyClips()
    {
        // 只从 FBX 这一个资源里取子资源，避免把同目录下 AnimatorController 的剪辑也拉进来报错。
        foreach (var clip in Resources.LoadAll<AnimationClip>(resourcePath))
        {
            if (clip == null || !clip.legacy) continue;
            switch (clip.name.ToLowerInvariant())
            {
                case "run": runClip = clip; break;
                case "jump_start": jumpStartClip = clip; break;
                case "jump_holding": jumpHoldClip = clip; break;
                case "change_color": changeColorClip = clip; break;
            }
        }
    }

    private void Update()
    {
        var architecture = GameArchitecture.Interface;
        if (architecture == null || renderers == null) return;

        var player = architecture.GetModel<PlayerModel>();
        if (player == null) return;
        ApplyColor(player);

        if (architecture.GetSystem<GameStateSystem>().CurrentState != GameStateSystem.GameState.Playing) return;
        if (legacyAnimation == null) { wasGrounded = player.IsGrounded; return; }

        if (!player.IsGrounded)
        {
            var clip = wasGrounded && jumpStartClip != null ? jumpStartClip : jumpHoldClip;
            if (clip != null && !legacyAnimation.IsPlaying(clip.name)) AddAndPlayLegacy(clip, 0.05f);
        }
        else if (!wasGrounded && runClip != null)
        {
            AddAndPlayLegacy(runClip, 0.08f);
        }

        wasGrounded = player.IsGrounded;
    }

    private void AddAndPlayLegacy(AnimationClip clip, float fade)
    {
        if (legacyAnimation == null || clip == null || !clip.legacy) return;
        if (legacyAnimation.GetClip(clip.name) == null) legacyAnimation.AddClip(clip, clip.name);
        if (fade <= 0f) legacyAnimation.Play(clip.name);
        else legacyAnimation.CrossFade(clip.name, fade);
    }

    private void ApplyColor(PlayerModel player)
    {
        if (lastColor == player.ColorIndex || skinnedMeshes == null) return;
        lastColor = player.ColorIndex;

        var tint = Color.Lerp(player.Color, Color.white, 0.2f);
        foreach (var renderer in renderers)
        {
            if (renderer == null || renderer.sharedMaterial == null) continue;
            var material = renderer.material;
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
        }
    }

    private void BuildProceduralFallback()
    {
        Debug.LogWarning("[PlayerVisuals] 使用程序化备份角色；请检查 Assets/Resources/Player/player1.FBX 是否导入成功。");
        var mat = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Standard")) { color = ColorData.Blue };
        var root = new GameObject("ProceduralFallbackCharacter").transform;
        root.SetParent(transform, false);
        root.localPosition = Vector3.zero;

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "FallbackBody";
        body.transform.SetParent(root, false);
        body.transform.localScale = new Vector3(0.55f, 0.9f, 0.55f);
        body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        var collider = body.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        body.GetComponent<Renderer>().sharedMaterial = mat;

        renderers = new[] { body.GetComponent<Renderer>() };
        skinnedMeshes = new SkinnedMeshRenderer[0];
    }
}
