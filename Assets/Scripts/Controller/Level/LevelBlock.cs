using System.Collections;
using UnityEngine;

namespace SixSquare
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class LevelBlock : MonoBehaviour
    {
        [Tooltip("方块颜色。Rainbow 可由任意玩家颜色踩踏。")]
        [SerializeField] BlockColor blockColor = BlockColor.Red;
        [Tooltip("勾选后，玩家落地时方块裂开消失，并将玩家向上弹起。")]
        [SerializeField] bool shatterOnLanding;
        [Tooltip("碎裂完成前的时长（秒）。")]
        [SerializeField, Min(0.05f)] float shatterDuration = 0.32f;
        [Tooltip("可选碎裂 Shader；为空时使用方块材质的碎裂属性。")]
        [SerializeField] Shader fractureShader;
        [Tooltip("Optional. Defaults to the Renderer on this object.")]
        [SerializeField] Renderer target;
        bool consumed;

        static readonly int RainbowMode = Shader.PropertyToID("_RainbowMode");
        static readonly int ShatterProgress = Shader.PropertyToID("_ShatterProgress");
        static readonly int ShatterSeed = Shader.PropertyToID("_ShatterSeed");

        public BlockColor Color => blockColor;
        public bool ShatterOnLanding => shatterOnLanding;
        public bool IsRainbow => blockColor == BlockColor.Rainbow;
        public bool Matches(GameColor player) => IsRainbow ||
            (blockColor == BlockColor.Red && player == GameColor.Red) ||
            (blockColor == BlockColor.Blue && player == GameColor.Blue);

        void OnEnable()
        {
            consumed = false;
            ApplyColor();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall -= RefreshPreview;
            UnityEditor.EditorApplication.delayCall += RefreshPreview;
        }
        void RefreshPreview() { if (this && gameObject.scene.IsValid()) ApplyColor(); }
#endif

        public void SetColor(BlockColor value) { blockColor = value; ApplyColor(); }

        public bool TryLand(PlayerController player)
        {
            if (!shatterOnLanding || consumed || !player) return false;
            consumed = true;
            if (player) player.BounceFromBlock();
            StartCoroutine(ShatterAndRemove());
            return true;
        }

        void ApplyColor()
        {
            var renderer = target ? target : GetComponent<Renderer>();
            if (!renderer) return;
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            bool rainbow = IsRainbow;
            UnityEngine.Color color = blockColor == BlockColor.Red ? GameDefine.RedColor :
                blockColor == BlockColor.Blue ? GameDefine.BlueColor :
                blockColor == BlockColor.Black ? UnityEngine.Color.black : UnityEngine.Color.white;
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_Color", color);
            properties.SetFloat(RainbowMode, rainbow ? 1f : 0f);
            properties.SetFloat(ShatterProgress, 0f);
            renderer.SetPropertyBlock(properties);
        }

        IEnumerator ShatterAndRemove()
        {
            var renderer = target ? target : GetComponent<Renderer>();
            var collider = GetComponent<Collider>();
            if (collider) collider.enabled = false;

            if (renderer)
            {
                if (fractureShader && renderer.sharedMaterial.shader != fractureShader)
                {
                    var material = new Material(fractureShader);
                    material.CopyPropertiesFromMaterial(renderer.sharedMaterial);
                    renderer.material = material;
                }
                var properties = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(properties);
                properties.SetFloat(ShatterSeed, Random.value * 1000f);
                renderer.SetPropertyBlock(properties);
                float elapsed = 0f;
                while (elapsed < shatterDuration)
                {
                    elapsed += Time.deltaTime;
                    properties.SetFloat(ShatterProgress, Mathf.Clamp01(elapsed / shatterDuration));
                    renderer.SetPropertyBlock(properties);
                    yield return null;
                }
            }
            gameObject.SetActive(false);
        }
    }
}
