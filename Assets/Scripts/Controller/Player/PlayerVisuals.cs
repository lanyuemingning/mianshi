using UnityEngine;

namespace SixSquare
{
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerVisuals : MonoBehaviour
    {
        [Tooltip("Only these renderers receive the gameplay tint.")]
        public Renderer[] colorTargets;
        static readonly int Run = Animator.StringToHash("Base Layer.Run"), First = Animator.StringToHash("Base Layer.JumpStart"), Air = Animator.StringToHash("Base Layer.JumpHolding"), Double = Animator.StringToHash("Base Layer.JumpTumble"), Change = Animator.StringToHash("Base Layer.ChangeColor");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), MainColor = Shader.PropertyToID("_Color");
        Animator anim;
        MaterialPropertyBlock block;
        int current;
        bool InClip => anim && !anim.IsInTransition(0) && anim.GetCurrentAnimatorStateInfo(0).fullPathHash == current && anim.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f;
        void Awake() { anim = GetComponent<Animator>(); anim.applyRootMotion = false; }
        void State(int state, bool restart = false)
        {
            if (!anim) anim = GetComponent<Animator>();
            if ((!restart && current == state) || !anim.runtimeAnimatorController) return;
            current = state;
            anim.CrossFadeInFixedTime(state, 0.045f, 0, 0f);
        }
        void LateUpdate()
        {
            if ((current == First || current == Double) && InClip) State(Air);
            else if (current == Change && InClip) State(Run);
        }
        public void PlayRun() => State(Run);
        public void PlayAir() { if (current != First && current != Double) State(Air); }
        public void PlayFirstJump() => State(First, true);
        public void PlayDoubleJump() => State(Double, true);
        public void PlayColorChange() => State(Change, true);
        public void SetColor(GameColor value)
        {
            if (colorTargets == null) return;
            block = block ?? new MaterialPropertyBlock();
            foreach (var renderer in colorTargets)
            {
                if (!renderer) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var m = materials[i]; if (!m) continue;
                    renderer.GetPropertyBlock(block, i);
                    var tint = GameDefine.DisplayColor(value);
                    if (m.HasProperty(MainColor)) block.SetColor(MainColor, tint);
                    if (m.HasProperty(BaseColor)) block.SetColor(BaseColor, tint);
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
