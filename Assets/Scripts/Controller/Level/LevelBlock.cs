using UnityEngine;

namespace SixSquare
{
    [DisallowMultipleComponent]
    public sealed class LevelBlock : MonoBehaviour
    {
        [SerializeField] BlockColor blockColor = BlockColor.Red;
        [Tooltip("Optional. Defaults to the Renderer on this object.")]
        [SerializeField] Renderer target;
        public BlockColor Color => blockColor;
        public bool Matches(GameColor player) => (blockColor == BlockColor.Red && player == GameColor.Red) || (blockColor == BlockColor.Blue && player == GameColor.Blue);

        void OnEnable() => ApplyColor();
#if UNITY_EDITOR
        void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall -= RefreshPreview;
            UnityEditor.EditorApplication.delayCall += RefreshPreview;
        }
        void RefreshPreview() { if (this && gameObject.scene.IsValid()) ApplyColor(); }
#endif
        public void SetColor(BlockColor value) { blockColor = value; ApplyColor(); }
        void ApplyColor()
        {
            var r = target ? target : GetComponent<Renderer>();
            if (!r) return;
            var properties = new MaterialPropertyBlock();
            r.GetPropertyBlock(properties);
            Color32 c = blockColor == BlockColor.Red ? GameDefine.RedColor : blockColor == BlockColor.Blue ? GameDefine.BlueColor : (Color32)UnityEngine.Color.black;
            properties.SetColor("_BaseColor", c);
            properties.SetColor("_Color", c);
            r.SetPropertyBlock(properties);
        }
    }
}
