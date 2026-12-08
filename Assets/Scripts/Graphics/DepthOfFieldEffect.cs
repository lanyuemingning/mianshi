using UnityEngine;

[RequireComponent(typeof(Camera))]
public class DepthOfFieldEffect : MonoBehaviour
{
    [SerializeField] private Shader depthOfFieldShader;
    [SerializeField] private float focusDistance = 12f;
    [SerializeField] private float focusRange = 8f;
    [SerializeField, Range(0f, 4f)] private float blurStrength = 0f;

    private Material material;
    private static readonly int FocusDistance = Shader.PropertyToID("_FocusDistance");
    private static readonly int FocusRange = Shader.PropertyToID("_FocusRange");
    private static readonly int BlurStrength = Shader.PropertyToID("_BlurStrength");

    private void OnEnable()
    {
        GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;
        if (depthOfFieldShader == null) depthOfFieldShader = Shader.Find("Hidden/SixSquare/DepthOfField");
        if (depthOfFieldShader != null) material = new Material(depthOfFieldShader);
    }

    private void OnDisable()
    {
        if (material != null) DestroyImmediate(material);
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null || blurStrength <= 0f)
        {
            Graphics.Blit(source, destination);
            return;
        }

        material.SetFloat(FocusDistance, focusDistance);
        material.SetFloat(FocusRange, Mathf.Max(0.1f, focusRange));
        material.SetFloat(BlurStrength, blurStrength);
        Graphics.Blit(source, destination, material);
    }
}
