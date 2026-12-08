using UnityEngine;
using UnityEngine.SceneManagement;
using System.Reflection;
using System.Text;

/// <summary>
/// 仅在命令行带 -selftest 时启用的运行时自检：自动开始游戏并自动起跳，跑完整关后退出。
/// 正常游玩完全不受影响。
/// </summary>
public class RuntimeSelfTest : MonoBehaviour
{
    private const float Duration = 60f;

    private float elapsed;
    private bool started;
    private float startX;
    private int jumps;
    private int samples;
    private float maxJumpRise;
    private float lastJumpY;
    private bool airborne;
    private bool finished;
    private int wins;
    private string endReason = "timeout";
    private Camera cam;
    private PlayerController player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        foreach (var arg in System.Environment.GetCommandLineArgs())
        {
            if (arg != "-selftest") continue;
            var go = new GameObject("RuntimeSelfTest");
            DontDestroyOnLoad(go);
            go.AddComponent<RuntimeSelfTest>();
            return;
        }
    }

    private void Awake()
    {
        cam = Camera.main;
        player = FindObjectOfType<PlayerController>();
        Debug.Log($"[SelfTest] scene='{SceneManager.GetActiveScene().name}' player={(player != null)} camera={(cam != null)}");
    }

    private void Update()
    {
        if (!started)
        {
            started = true;
            var ui = FindObjectOfType<GameUIController>();
            var method = typeof(GameUIController).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.NonPublic);
            if (ui != null && method != null)
            {
                method.Invoke(ui, null);
                Debug.Log("[SelfTest] StartGame invoked");
            }
            else Debug.LogError("[SelfTest] 无法调用 StartGame");
        }

        elapsed += Time.deltaTime;
        if (player == null) player = FindObjectOfType<PlayerController>();
        if (player == null) { Finish("no-player"); return; }

        var state = GameArchitecture.Interface.GetSystem<GameStateSystem>();
        var model = GameArchitecture.Interface.GetModel<PlayerModel>();
        var level = GameArchitecture.Interface.GetModel<LevelModel>();
        var p = player.transform.position;
        if (startX == 0f) startX = p.x;

        if (state.CurrentState == GameStateSystem.GameState.GameWin)
        {
            wins++;
            Debug.Log($"[SelfTest] 第 {level.LevelIndex} 关通关，累计 {wins} 关");
            if (level.LevelIndex >= 3) { finished = true; Finish("win-all"); return; }
            AdvanceLevel();
            return;
        }
        if (state.CurrentState == GameStateSystem.GameState.GameOver) { Finish("dead:" + model.DeathReason); return; }

        // 自动跳：脚下没有地面但前方平台存在时起跳；长按以获得长跳距离。
        if (state.CurrentState == GameStateSystem.GameState.Playing && model.IsGrounded)
        {
            if (airborne)
            {
                airborne = false;
                maxJumpRise = Mathf.Max(maxJumpRise, p.y - lastJumpY);
            }

            MatchColorAhead(model, p);

            if (GapAhead(p))
            {
                player.RequestJump(hold: true);
                jumps++;
                lastJumpY = p.y;
                airborne = true;
            }
        }

        if (airborne) maxJumpRise = Mathf.Max(maxJumpRise, p.y - lastJumpY);

        if (Time.frameCount % 120 == 0)
        {
            Debug.Log($"[SelfTest] x={p.x:F2} y={p.y:F2} platforms={level.Platforms.Count} jumps={jumps} " +
                      $"state={state.CurrentState} cam=({cam.transform.position.x:F1},{cam.transform.position.y:F1})");
        }

        samples++;
        if (elapsed >= Duration) Finish("timeout");
    }

    private bool GapAhead(Vector3 position)
    {
        // 前方 1.4~2.2 米内往下 3 米没有跑道，说明马上要出界。
        for (float ahead = 1.4f; ahead <= 2.2f; ahead += 0.4f)
        {
            var origin = position + Vector3.right * ahead + Vector3.up * 0.6f;
            if (Physics.Raycast(origin, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore)) return false;
        }
        return true;
    }

    /// <summary>按前方落点平台的颜色切色，模拟玩家正常操作。</summary>
    private void MatchColorAhead(PlayerModel model, Vector3 position)
    {
        for (float ahead = 2.0f; ahead <= 6.5f; ahead += 0.5f)
        {
            var origin = position + Vector3.right * ahead + Vector3.up * 1.5f;
            if (!Physics.Raycast(origin, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore)) continue;
            var matcher = Physics.Raycast(origin, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<PlatformColorMatcher>()
                : null;
            if (matcher == null || !matcher.PlatformColorType.HasValue) return;
            var target = (int)matcher.PlatformColorType.Value;
            if (model.ColorIndex == target) return;
            model.ColorIndex = target;
            model.Color = ColorData.AllColors[target];
            return;
        }
    }

    /// <summary>点击通关面板的“继续”，进入下一关。</summary>
    private void AdvanceLevel()
    {
        var ui = FindObjectOfType<GameUIController>();
        if (ui == null) { Finish("no-ui"); return; }
        var method = typeof(GameUIController).GetMethod("AdvanceToNextLevel", BindingFlags.Instance | BindingFlags.Public);
        if (method == null) { Finish("no-next"); return; }
        method.Invoke(ui, null);

        // 新关卡从起点开始，重置本关统计。
        startX = 0f;
        jumps = 0;
        airborne = false;
        lastJumpY = 0f;
        maxJumpRise = 0f;
        if (player != null) lastJumpY = player.transform.position.y;
        Debug.Log("[SelfTest] 进入下一关");
    }

    private void Finish(string reason)
    {
        if (elapsed <= 0f) return;
        endReason = reason;
        var p = player != null ? player.transform.position : Vector3.zero;
        var level = GameArchitecture.Interface.GetModel<LevelModel>();
        Debug.Log($"[SelfTest] RESULT reason={endReason} win={finished} moved={p.x - startX:F2} finalX={p.x:F2} " +
                  $"jumps={jumps} platforms={level.Platforms.Count} maxJumpRise={maxJumpRise:F2} samples={samples}");
        Application.Quit(finished ? 0 : 4);
    }
}
