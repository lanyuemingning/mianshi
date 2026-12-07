using UnityEngine;

/// <summary>从 Resources 加载 FBX 角色并驱动素材包内的 legacy 动画剪辑。</summary>
public class PlayerVisuals : MonoBehaviour
{
    [SerializeField] private string resourcePath = "Player/player1";
    [SerializeField] private float visualScale = 0.01f;
    private Animation animationComponent;
    private Renderer[] renderers;
    private AnimationClip runClip, jumpStartClip, jumpHoldClip, colorClip;
    private bool wasGrounded = true;
    private int lastColor = -1;

    private void Awake()
    {
        var prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null)
        {
            Debug.LogError($"找不到角色资源 Resources/{resourcePath}.FBX");
            return;
        }
        var model = Instantiate(prefab, transform);
        model.name = "CharacterVisual";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * visualScale;
        animationComponent = model.GetComponentInChildren<Animation>();
        renderers = model.GetComponentsInChildren<Renderer>(true);
        var clips = prefab.GetComponent<Animation>() ?? prefab.GetComponentInChildren<Animation>();
        if (clips != null)
        {
            foreach (AnimationState state in clips)
            {
                if (state.clip == null) continue;
                switch (state.clip.name.ToLowerInvariant())
                {
                    case "run": runClip = state.clip; break;
                    case "jump_start": jumpStartClip = state.clip; break;
                    case "jump_holding": jumpHoldClip = state.clip; break;
                    case "change_color": colorClip = state.clip; break;
                }
            }
        }
        if (animationComponent != null)
        {
            animationComponent.playAutomatically = false;
            Play(runClip);
        }
    }

    private void Update()
    {
        if (animationComponent == null) return;
        var model = GameArchitecture.Interface.GetModel<PlayerModel>();
        var state = GameArchitecture.Interface.GetSystem<GameStateSystem>().CurrentState;
        if (state != GameStateSystem.GameState.Playing) return;
        if (lastColor != model.ColorIndex)
        {
            lastColor = model.ColorIndex;
            foreach (var renderer in renderers)
                foreach (var material in renderer.materials) material.color = model.Color;
            if (colorClip != null) Play(colorClip);
        }
        if (!model.IsGrounded)
        {
            var clip = wasGrounded && jumpStartClip != null ? jumpStartClip : jumpHoldClip;
            if (clip != null && !animationComponent.IsPlaying(clip.name)) Play(clip);
        }
        else if (!wasGrounded || !animationComponent.IsPlaying)
        {
            Play(runClip);
        }
        wasGrounded = model.IsGrounded;
    }

    private void Play(AnimationClip clip)
    {
        if (animationComponent == null || clip == null) return;
        if (!animationComponent.GetClip(clip.name)) animationComponent.AddClip(clip, clip.name);
        animationComponent.CrossFade(clip.name, 0.08f);
    }
}
