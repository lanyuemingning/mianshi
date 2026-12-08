using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class PlanarMirrorReflection : MonoBehaviour
{
    [SerializeField] private int textureSize = 1024;
    [SerializeField] private float clipPlaneOffset = 0.08f;
    [SerializeField] private float reflectionDistance = 120f;
    [SerializeField] private bool reflectSkybox = true;

    private Camera reflectionCamera;
    private RenderTexture reflectionTexture;
    private Renderer targetRenderer;
    private static readonly int ReflectionTex = Shader.PropertyToID("_ReflectionTex");
    private static readonly int ReflectionVP = Shader.PropertyToID("_ReflectionVP");

    private void Awake()
    {
        targetRenderer = GetComponent<Renderer>();
        gameObject.layer = 4;
    }

    private void OnDisable()
    {
        if (reflectionTexture != null) DestroyImmediate(reflectionTexture);
        if (reflectionCamera != null) DestroyImmediate(reflectionCamera.gameObject);
    }

    private void OnWillRenderObject()
    {
        var sourceCamera = Camera.current;
        if (sourceCamera == null || sourceCamera == reflectionCamera || targetRenderer == null) return;
        if (!sourceCamera.CompareTag("MainCamera")) return;

        EnsureResources(sourceCamera);
        var plane = new Vector3(0f, transform.position.y, 0f);
        var normal = Vector3.up;
        var reflection = Matrix4x4.zero;
        CalculateReflectionMatrix(ref reflection, new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, plane) - clipPlaneOffset));

        var oldPosition = sourceCamera.transform.position;
        var sourceForward = sourceCamera.transform.forward;
        var sourceUp = sourceCamera.transform.up;
        if (sourceForward.sqrMagnitude < 0.0001f || sourceUp.sqrMagnitude < 0.0001f) return;
        reflectionCamera.CopyFrom(sourceCamera);
        reflectionCamera.targetTexture = reflectionTexture;
        reflectionCamera.cullingMask = sourceCamera.cullingMask & ~(1 << gameObject.layer);
        reflectionCamera.farClipPlane = Mathf.Min(sourceCamera.farClipPlane, reflectionDistance);
        reflectionCamera.clearFlags = reflectSkybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        reflectionCamera.enabled = false;
        reflectionCamera.transform.position = reflection.MultiplyPoint(oldPosition);
        var reflectedForward = reflection.MultiplyVector(sourceForward);
        var reflectedUp = reflection.MultiplyVector(sourceUp);
        if (reflectedForward.sqrMagnitude < 0.0001f || reflectedUp.sqrMagnitude < 0.0001f) return;
        reflectionCamera.transform.rotation = Quaternion.LookRotation(reflectedForward.normalized, reflectedUp.normalized);
        reflectionCamera.worldToCameraMatrix = sourceCamera.worldToCameraMatrix * reflection;
        reflectionCamera.projectionMatrix = sourceCamera.projectionMatrix;
        var previousInvertCulling = GL.invertCulling;
        GL.invertCulling = !previousInvertCulling;
        reflectionCamera.Render();
        GL.invertCulling = previousInvertCulling;

        var material = targetRenderer.material;
        material.SetTexture(ReflectionTex, reflectionTexture);
        material.SetMatrix(ReflectionVP, reflectionCamera.projectionMatrix * reflectionCamera.worldToCameraMatrix);
        Shader.SetGlobalTexture(ReflectionTex, reflectionTexture);
    }

    private void EnsureResources(Camera sourceCamera)
    {
        if (reflectionTexture == null || reflectionTexture.width != textureSize)
        {
            if (reflectionTexture != null) DestroyImmediate(reflectionTexture);
            reflectionTexture = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.ARGB32)
            {
                name = "PlanarMirrorReflection",
                filterMode = FilterMode.Bilinear,
                useMipMap = false
            };
            reflectionTexture.Create();
        }

        if (reflectionCamera != null) return;
        var go = new GameObject("Mirror Reflection Camera");
        go.hideFlags = HideFlags.HideAndDontSave;
        reflectionCamera = go.AddComponent<Camera>();
        reflectionCamera.enabled = false;
        reflectionCamera.allowHDR = sourceCamera.allowHDR;
        reflectionCamera.allowMSAA = false;
    }

    private static void CalculateReflectionMatrix(ref Matrix4x4 matrix, Vector4 plane)
    {
        matrix.m00 = 1F - 2F * plane[0] * plane[0];
        matrix.m01 = -2F * plane[0] * plane[1];
        matrix.m02 = -2F * plane[0] * plane[2];
        matrix.m03 = -2F * plane[3] * plane[0];
        matrix.m10 = -2F * plane[1] * plane[0];
        matrix.m11 = 1F - 2F * plane[1] * plane[1];
        matrix.m12 = -2F * plane[1] * plane[2];
        matrix.m13 = -2F * plane[3] * plane[1];
        matrix.m20 = -2F * plane[2] * plane[0];
        matrix.m21 = -2F * plane[2] * plane[1];
        matrix.m22 = 1F - 2F * plane[2] * plane[2];
        matrix.m23 = -2F * plane[3] * plane[2];
        matrix.m30 = 0F;
        matrix.m31 = 0F;
        matrix.m32 = 0F;
        matrix.m33 = 1F;
    }
}
