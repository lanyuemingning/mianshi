using UnityEngine;

namespace SixSquare
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class RunnerDepthOfField : MonoBehaviour
    {
        [SerializeField] private Shader depthOfFieldShader;
        [SerializeField] private Transform focusTarget;
        [Tooltip("Focus point in the target's local space.")]
        [SerializeField] private Vector3 focusOffset = new Vector3(0f, 1.25f, 0f);
        [Tooltip("Focus distance in metres when no target is assigned.")]
        [SerializeField, Min(0.01f)] private float focusDistance = 12f;
        [Tooltip("Distance in metres kept sharp on either side of the focus plane.")]
        [SerializeField, Min(0f)] private float sharpRange = 1.2f;
        [Tooltip("Distance beyond the sharp range over which blur reaches full strength.")]
        [SerializeField, Min(0.01f)] private float falloff = 7f;
        [SerializeField, Range(0f, 1f)] private float intensity = 0.8f;
        [Tooltip("Maximum radius in pixels at 1080p.")]
        [SerializeField, Range(0f, 6f)] private float blurRadius = 4f;

        private static readonly int FocusParams = Shader.PropertyToID("_FocusParams");
        private Camera view;
        private Material material;

        private void OnEnable()
        {
            view = GetComponent<Camera>();
            // Depth can also be requested by other effects on this camera.
            view.depthTextureMode |= DepthTextureMode.Depth;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            float distance = focusDistance;
            float strength = intensity;
            if (focusTarget)
            {
                // Evaluate after Cinemachine has set the final pose for this frame.
                distance = view.WorldToViewportPoint(focusTarget.TransformPoint(focusOffset)).z;
                strength *= Mathf.SmoothStep(0f, 1f, (distance - view.nearClipPlane) / Mathf.Max(1f, sharpRange));
            }

            if (strength <= 0f || blurRadius <= 0f || !depthOfFieldShader || !depthOfFieldShader.isSupported ||
                !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth))
            {
                Graphics.Blit(source, destination);
                return;
            }

            if (!material)
                material = new Material(depthOfFieldShader) { hideFlags = HideFlags.HideAndDontSave };
            else if (material.shader != depthOfFieldShader)
                material.shader = depthOfFieldShader;

            material.SetVector(FocusParams, new Vector4(distance, sharpRange, 1f / Mathf.Max(0.01f, falloff),
                blurRadius * strength * source.height / 1080f));
            Graphics.Blit(source, destination, material, 0);
        }

        private void OnDisable()
        {
            if (!material) return;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
            material = null;
        }
    }
}
