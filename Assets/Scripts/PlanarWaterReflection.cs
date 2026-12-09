using UnityEngine;

/// <summary>Built-in pipeline reflection for a flat XZ mesh with its pivot on the waterline.</summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Renderer))]
public sealed class PlanarWaterReflection : MonoBehaviour
{
    [Tooltip("Defaults to the camera tagged MainCamera.")] public Camera sourceCamera;
    public LayerMask reflectionMask = ~0;
    [Range(0.1f, 1f)] public float resolutionScale = 0.75f;
    [Min(0f)] public float clipPlaneOffset = 0.025f;

    static readonly int TextureId = Shader.PropertyToID("_ReflectionTex");
    static readonly int ReadyId = Shader.PropertyToID("_ReflectionReady");
    static bool renderingReflection;
    Camera mirror;
    Skybox mirrorSky;
    RenderTexture target;
    Renderer surface;
    MaterialPropertyBlock block;

    void OnEnable()
    {
        surface = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
    }

    void OnWillRenderObject()
    {
        if (!isActiveAndEnabled || renderingReflection) return;
        Camera src = Camera.current;
        if (!src || src != (sourceCamera ? sourceCamera : Camera.main)) return;
        bool oldCull = GL.invertCulling;
        renderingReflection = true;
        try
        {
            EnsureCamera();
            mirror.CopyFrom(src);
            mirror.enabled = false;
            mirror.stereoTargetEye = StereoTargetEyeMask.None;
            mirror.useOcclusionCulling = false;
            mirror.allowMSAA = false;
            mirror.allowDynamicResolution = false;
            var sky = src.GetComponent<Skybox>();
            mirrorSky.material = sky && sky.enabled ? sky.material : null;
            mirrorSky.enabled = mirrorSky.material != null;
            if (!EnsureTarget(src)) { Bind(false); return; }
            mirror.targetTexture = target;
            mirror.rect = new Rect(0, 0, 1, 1);
            if (mirror.clearFlags == CameraClearFlags.Depth || mirror.clearFlags == CameraClearFlags.Nothing)
                mirror.clearFlags = CameraClearFlags.SolidColor;
            mirror.cullingMask = src.cullingMask & reflectionMask.value & ~LayerMask.GetMask("Water");

            Vector3 p = transform.position, n = transform.up;
            if (Vector3.Dot(n, src.transform.position - p) < 0) n = -n;
            // Reflect points across n.x = n.p, without moving the actual water plane.
            Matrix4x4 reflection = Matrix4x4.identity;
            for (int r = 0; r < 3; ++r)
            {
                for (int c = 0; c < 3; ++c) reflection[r,c] -= 2f * n[r] * n[c];
                reflection[r,3] = 2f * n[r] * Vector3.Dot(n, p);
            }
            mirror.transform.SetPositionAndRotation(reflection.MultiplyPoint3x4(src.transform.position),
                Quaternion.LookRotation(reflection.MultiplyVector(src.transform.forward), reflection.MultiplyVector(src.transform.up)));
            Matrix4x4 view = src.worldToCameraMatrix * reflection;
            mirror.worldToCameraMatrix = view;
            Vector3 point = view.MultiplyPoint3x4(p + n * Mathf.Max(0f, clipPlaneOffset));
            Vector3 normal = view.MultiplyVector(n).normalized;
            mirror.projectionMatrix = src.projectionMatrix;
            mirror.projectionMatrix = mirror.CalculateObliqueMatrix(new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal)));
            mirror.ResetCullingMatrix();
            GL.invertCulling = !oldCull;
            mirror.Render();
            target.GenerateMips();
            Bind(true);
        }
        finally
        {
            GL.invertCulling = oldCull;
            renderingReflection = false;
        }
    }

    void EnsureCamera()
    {
        if (mirror) return;
        var go = new GameObject("Planar reflection (hidden)") { hideFlags = HideFlags.HideAndDontSave };
        mirror = go.AddComponent<Camera>();
        mirror.enabled = false;
        mirrorSky = go.AddComponent<Skybox>();
    }

    bool EnsureTarget(Camera src)
    {
        float scale = Mathf.Clamp(resolutionScale, 0.1f, 1f);
        int w = Mathf.Clamp(Mathf.RoundToInt(src.pixelWidth * scale), 1, SystemInfo.maxTextureSize);
        int h = Mathf.Clamp(Mathf.RoundToInt(src.pixelHeight * scale), 1, SystemInfo.maxTextureSize);
        bool hdr = src.allowHDR && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
        var format = hdr ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
        if (!target || target.width != w || target.height != h || target.format != format)
        {
            ReleaseTarget();
            target = new RenderTexture(w, h, 24, format) {
                name = "Water planar reflection", hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear,
                useMipMap = true, autoGenerateMips = false
            };
        }
        return target.IsCreated() || target.Create();
    }

    void Bind(bool ready)
    {
        if (!surface || block == null) return;
        surface.GetPropertyBlock(block);
        block.SetTexture(TextureId, ready ? (Texture)target : Texture2D.blackTexture);
        block.SetFloat(ReadyId, ready ? 1f : 0f);
        surface.SetPropertyBlock(block);
    }

    void ReleaseTarget()
    {
        if (mirror) mirror.targetTexture = null;
        if (!target) return;
        target.Release();
        Dispose(target);
        target = null;
    }

    void OnDisable()
    {
        Bind(false);
        ReleaseTarget();
        if (mirror) Dispose(mirror.gameObject);
        mirror = null;
        mirrorSky = null;
    }

    static void Dispose(Object obj)
    {
        if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
    }
}
