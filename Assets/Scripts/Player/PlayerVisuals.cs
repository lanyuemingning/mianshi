using UnityEngine;

/// <summary>
/// 加载素材包中的角色模型，并用 legacy 动画剪辑驱动 run / jump_start / jump_holding / change_color。
/// 仅在剪辑确实是 legacy 时才播放，避免 Generic 剪辑塞进 Animation 导致的引擎断言。
/// </summary>
public class PlayerVisuals : MonoBehaviour
{
    [SerializeField] private string resourceFolder = "Player";
    [SerializeField] private string modelName = "player1";
    [SerializeField] private float visualScale = 0.036f;

    private Animation animationComponent;
    private AnimationClip runClip;
    private AnimationClip jumpStartClip;
    private AnimationClip jumpHoldClip;
    private AnimationClip colorClip;
    private bool wasGrounded = true;
    private int lastColor = -1;

    private void Awake()
    {
        var prefab = Resources.Load<GameObject>($"{resourceFolder}/{modelName}");
        if (prefab == null)
        {
            Debug.LogError($"[PlayerVisuals] 找不到角色模型 Resources/{resourceFolder}/{modelName}");
            return;
        }

        var model = Instantiate(prefab, transform);
        model.name = "CharacterVisual";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * visualScale;

        var clips = Resources.LoadAll<AnimationClip>(resourceFolder);
        foreach (var clip in clips)
        {
            if (clip == null || !clip.legacy) continue;
            switch (clip.name.ToLowerInvariant())
            {
                case "run": runClip = clip; break;
                case "jump_start": jumpStartClip = clip; break;
                case "jump_holding": jumpHoldClip = clip; break;
                case "change_color": colorClip = clip; break;
            }
        }

        animationComponent = model.GetComponent<Animation>();
        if (runClip == null && jumpHoldClip == null && colorClip == null)
        {
            Debug.LogWarning("[PlayerVisuals] 未找到 legacy 动画剪辑，角色将保持静止姿态。" +
                             "请确认 player1.FBX 的 Rig-Animation Type 为 Legacy。");
            return;
        }

        if (animationComponent == null) animationComponent = model.AddComponent<Animation>();
        animationComponent.playAutomatically = false;
        animationComponent.cullingType = AnimationCullingType.AlwaysAnimate;

        foreach (var clip in new[] { runClip, jumpStartClip, jumpHoldClip, colorClip })
        {
            if (clip != null && animationComponent.GetClip(clip.name) == null)
                animationComponent.AddClip(clip, clip.name);
        }

        if (runClip != null) Play(runClip, 0f);
    }

    private void Update()
    {
        if (animationComponent == null) return;
        var architecture = GameArchitecture.Interface;
        if (architecture == null) return;
        if (architecture.GetSystem<GameStateSystem>().CurrentState != GameStateSystem.GameState.Playing) return;

        var model = architecture.GetModel<PlayerModel>();
        if (model == null) return;

        if (lastColor != model.ColorIndex)
        {
            lastColor = model.ColorIndex;
            if (colorClip != null) Play(colorClip, 0.05f);
        }

        if (!model.IsGrounded)
        {
            var airborne = wasGrounded && jumpStartClip != null ? jumpStartClip : jumpHoldClip;
            if (airborne != null && !IsPlaying(airborne.name)) Play(airborne, 0.06f);
        }
        else if (!wasGrounded || !animationComponent.isPlaying)
        {
            Play(runClip, 0.08f);
        }

        wasGrounded = model.IsGrounded;
    }

    private bool IsPlaying(string clipName)
    {
        return animationComponent != null && animationComponent.IsPlaying(clipName);
    }

    private void Play(AnimationClip clip, float fade)
    {
        if (animationComponent == null || clip == null) return;
        if (!clip.legacy) return;
        if (animationComponent.GetClip(clip.name) == null) animationComponent.AddClip(clip, clip.name);
        animationComponent.CrossFade(clip.name, fade);
    }
}
