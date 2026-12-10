using UnityEngine;

namespace SixSquare
{
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerVisuals : MonoBehaviour
    {
        [Tooltip("Only these renderers receive the gameplay tint.")]
        public Renderer[] colorTargets;
        static readonly int Run = Animator.StringToHash("Base Layer.Run"), First = Animator.StringToHash("Base Layer.JumpStart"), Air = Animator.StringToHash("Base Layer.JumpHolding"), Double = Animator.StringToHash("Base Layer.JumpTumble");
        static readonly int Change = Animator.StringToHash("ColorOverlay.ChangeColor");
        const float ColorFadeIn = 0.045f, ColorFadeOut = 0.09f;
        // The Generic clip keys the whole rig. Keep locomotion visible under the gesture.
        const float ColorPeakWeight = 0.7f;
        int colorLayer = -1;
        bool colorActive;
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
            if (!colorActive) return;
            var state = anim.GetCurrentAnimatorStateInfo(colorLayer);
            bool finished = !anim.IsInTransition(colorLayer) && state.fullPathHash == Change && state.normalizedTime >= 1f;
            float target = finished ? 0f : ColorPeakWeight;
            float dt = anim.updateMode == AnimatorUpdateMode.UnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float step = ColorPeakWeight * dt * anim.speed / (finished ? ColorFadeOut : ColorFadeIn);
            float weight = Mathf.MoveTowards(anim.GetLayerWeight(colorLayer), target, step);
            anim.SetLayerWeight(colorLayer, weight);
            if (finished && weight == 0f) colorActive = false;
        }
        public void PlayRun() => State(Run);
        public void PlayAir() { if (current != First && current != Double) State(Air); }
        public void PlayFirstJump() => State(First, true);
        public void PlayDoubleJump() => State(Double, true);
        public void PlayColorChange()
        {
            if (!anim) anim = GetComponent<Animator>();
            if (!anim.runtimeAnimatorController) return;
            colorLayer = anim.GetLayerIndex("ColorOverlay");
            if (colorLayer < 0 || !anim.HasState(colorLayer, Change)) return;
            colorActive = true;
            // Activate the layer for the Animator evaluation before LateUpdate ramps its weight.
            if (anim.GetLayerWeight(colorLayer) <= 0f) anim.SetLayerWeight(colorLayer, 0.001f);
            anim.CrossFadeInFixedTime(Change, ColorFadeIn, colorLayer, 0f);
        }

        void OnEnable()
        {
            // A fresh run should not resume a gesture frozen at failure or finish.
            if (colorActive && anim && colorLayer >= 0 && colorLayer < anim.layerCount)
                anim.SetLayerWeight(colorLayer, 0f);
            colorActive = false;
        }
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
