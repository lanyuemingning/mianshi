using UnityEngine;
using QFramework;

/// <summary>
/// 运行时场景搭建：天空盒（素材包 6 面贴图）、镜面地面、光照与相机兜底。
/// 避免依赖手写场景 YAML 中的材质引用。
/// </summary>
[DefaultExecutionOrder(-200)]
public class GameBootstrap : MonoBehaviour
{
    [SerializeField] private bool buildSkybox = true;
    [SerializeField] private bool buildGround = true;
    [SerializeField] private bool ensureLight = true;
    [SerializeField] private bool ensureCamera = true;
    [SerializeField] private bool enableDepthOfField = false;
    [SerializeField] private Color groundBaseColor = new Color(0.04f, 0.12f, 0.16f, 1f);

    private void Awake()
    {
        if (ensureCamera && Camera.main == null)
        {
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<AudioListener>();
            cameraGo.transform.position = new Vector3(-15f, 6f, -7f);
        }

        if (ensureLight && FindObjectOfType<Light>() == null)
        {
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
        }

        if (buildSkybox) ApplySkybox();
        else ApplyFallbackBackground();
        if (buildGround) BuildMirrorGround();
        if (enableDepthOfField) EnsureDepthOfField();
        SetupBackgroundMusic();
    }

    /// <summary>若 Resources/Audio/bgm 存在则循环播放；素材包未附带音频，缺失时只提示一次。</summary>
    private void SetupBackgroundMusic()
    {
        var clip = Resources.Load<AudioClip>("Audio/bgm");
        if (clip == null)
        {
            Debug.Log("[GameBootstrap] 未找到 Resources/Audio/bgm，背景音乐未播放（可自行放入任意音频后重新运行）。");
            return;
        }

        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.volume = 0.5f;
        source.spatialBlend = 0f;
        source.Play();
    }

    private void ApplyFallbackBackground()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.055f, 0.11f, 0.17f, 1f);
        var camera = Camera.main;
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.018f, 0.06f, 0.11f, 1f);
        }
    }

    private void ApplySkybox()
    {
        var shader = Shader.Find("Skybox/6 Sided");
        if (shader == null)
        {
            Debug.LogWarning("[GameBootstrap] 找不到 Skybox/6 Sided 着色器，保留当前天空盒。");
            return;
        }

        var front = Resources.Load<Texture2D>("Skybox/front");
        var back = Resources.Load<Texture2D>("Skybox/back");
        var left = Resources.Load<Texture2D>("Skybox/left");
        var right = Resources.Load<Texture2D>("Skybox/right");
        var up = Resources.Load<Texture2D>("Skybox/up");
        var down = Resources.Load<Texture2D>("Skybox/down");

        if (front == null || back == null || left == null || right == null || up == null || down == null)
        {
            Debug.LogWarning("[GameBootstrap] 天空盒贴图不全，已切换为深色纯色背景。");
            ApplyFallbackBackground();
            return;
        }

        var material = new Material(shader) { name = "RuntimeSkybox" };
        material.SetTexture("_FrontTex", front);
        material.SetTexture("_BackTex", back);
        material.SetTexture("_LeftTex", left);
        material.SetTexture("_RightTex", right);
        material.SetTexture("_UpTex", up);
        material.SetTexture("_DownTex", down);
        RenderSettings.skybox = material;
        DynamicGI.UpdateEnvironment();
    }

    private void BuildMirrorGround()
    {
        var ground = GameObject.Find("Mirror Ground");
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Mirror Ground";
            ground.transform.position = new Vector3(45f, -2f, 0f);
            ground.transform.localScale = new Vector3(18f, 1f, 4f);
        }

        var shader = Shader.Find("SixSquare/MirrorGround");

        var groundCollider = ground.GetComponent<Collider>();
        if (groundCollider != null) groundCollider.enabled = false;

        var renderer = ground.GetComponent<Renderer>();
        if (shader != null)
        {
            var material = new Material(shader) { name = "RuntimeMirrorGround" };
            material.SetColor("_BaseColor", groundBaseColor);
            material.SetFloat("_ReflectionStrength", 0.55f);
            renderer.sharedMaterial = material;
            if (ground.GetComponent<PlanarMirrorReflection>() == null)
                ground.AddComponent<PlanarMirrorReflection>();
        }
        else
        {
            renderer.sharedMaterial.color = groundBaseColor;
        }
    }

    private void EnsureDepthOfField()
    {
        var camera = Camera.main;
        if (camera == null) return;
        var effect = camera.GetComponent<DepthOfFieldEffect>();
        if (effect == null) camera.gameObject.AddComponent<DepthOfFieldEffect>();
    }
}
