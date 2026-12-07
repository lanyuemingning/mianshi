using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using QFramework;

/// <summary>运行时生成主菜单、HUD、暂停、失败和通关界面，并处理关卡循环。</summary>
public class GameUIController : MonoBehaviour
{
    private Canvas canvas;
    private GameObject menu, hud, pause, result;
    private Text timerText, levelText, colorText, resultText, resultHint;
    private float elapsed;
    private GameStateSystem state;
    private LevelModel levels;
    private int pendingLevel = -1;
    private static Font cachedFont;

    private void Start()
    {
        state = GameArchitecture.Interface.GetSystem<GameStateSystem>();
        levels = GameArchitecture.Interface.GetModel<LevelModel>();
        EnsureEventSystem();
        BuildUI();
        ShowMenu();
    }

    private void Update()
    {
        if (state == null) return;

        if (state.CurrentState == GameStateSystem.GameState.Playing)
        {
            elapsed += Time.deltaTime;
            if (timerText != null) timerText.text = $"{elapsed:00.0}s";
            if (levelText != null) levelText.text = $"LEVEL {levels.LevelIndex:00}";
            var player = GameArchitecture.Interface.GetModel<PlayerModel>();
            if (player != null && colorText != null)
            {
                colorText.text = ColorData.GetColorName(player.ColorIndex);
                colorText.color = player.Color;
            }
        }
        else if (state.CurrentState == GameStateSystem.GameState.GameOver)
        {
            if (result != null && !result.activeSelf) ShowResult(false);
        }
        else if (state.CurrentState == GameStateSystem.GameState.GameWin)
        {
            if (result != null && !result.activeSelf) ShowResult(true);
        }

        if (Input.GetKeyDown(KeyCode.Escape) && state.CurrentState == GameStateSystem.GameState.Playing) ShowPause();
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        go.transform.SetParent(transform, false);
    }

    private void BuildUI()
    {
        var canvasGo = new GameObject("GameCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        menu = Panel("MainMenu", new Color(0.025f, 0.08f, 0.13f, 0.94f));
        Label(menu.transform, "六次方", 64, new Vector2(0f, 0.62f), new Vector2(1f, 0.80f), Color.white);
        Label(menu.transform, "COLOR RUNNER", 22, new Vector2(0f, 0.56f), new Vector2(1f, 0.62f), new Color(0.3f, 0.85f, 1f));
        Label(menu.transform, "跳过缺口 · 匹配颜色 · 冲向终点", 24, new Vector2(0.08f, 0.46f), new Vector2(0.92f, 0.54f), Color.white);
        Button(menu.transform, "开始游戏", new Vector2(0.36f, 0.30f), new Vector2(0.64f, 0.40f), StartGame);
        Label(menu.transform, "Space 跳跃 / 长按长跳    1 蓝 · 2 黄 · 3 红    Esc 暂停", 18,
            new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.18f), new Color(0.7f, 0.82f, 0.88f));

        hud = new GameObject("HUD", typeof(RectTransform));
        hud.transform.SetParent(canvas.transform, false);
        timerText = Label(hud.transform, "00.0s", 26, new Vector2(0.78f, 0.88f), new Vector2(0.96f, 0.98f), Color.white);
        levelText = Label(hud.transform, "LEVEL 01", 22, new Vector2(0.03f, 0.88f), new Vector2(0.22f, 0.98f), Color.white);
        colorText = Label(hud.transform, "蓝色", 22, new Vector2(0.40f, 0.88f), new Vector2(0.60f, 0.98f), Color.cyan);
        Button(hud.transform, "暂停", new Vector2(0.86f, 0.03f), new Vector2(0.97f, 0.11f), ShowPause);

        pause = Panel("PausePanel", new Color(0.01f, 0.04f, 0.08f, 0.9f));
        Label(pause.transform, "已暂停", 48, new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.78f), Color.white);
        Button(pause.transform, "继续", new Vector2(0.34f, 0.48f), new Vector2(0.66f, 0.57f), Resume);
        Button(pause.transform, "重新开始", new Vector2(0.34f, 0.35f), new Vector2(0.66f, 0.44f), Restart);
        Button(pause.transform, "返回标题", new Vector2(0.34f, 0.22f), new Vector2(0.66f, 0.31f), ShowMenu);

        result = Panel("ResultPanel", new Color(0.01f, 0.04f, 0.08f, 0.92f));
        resultText = Label(result.transform, "", 42, new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.76f), Color.white);
        resultHint = Label(result.transform, "", 20, new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.56f), new Color(0.6f, 0.8f, 0.9f));
        Button(result.transform, "继续", new Vector2(0.34f, 0.34f), new Vector2(0.66f, 0.44f), NextOrRetry);
        Button(result.transform, "返回标题", new Vector2(0.34f, 0.20f), new Vector2(0.66f, 0.30f), ShowMenu);
    }

    private GameObject Panel(string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = color;
        return go;
    }

    private Text Label(Transform parent, string text, int size, Vector2 min, Vector2 max, Color color)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var label = go.GetComponent<Text>();
        label.text = text;
        label.font = GetFont();
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 10;
        label.resizeTextMaxSize = size;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        return label;
    }

    private void Button(Transform parent, string text, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject($"{text}Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var image = go.GetComponent<Image>();
        image.color = new Color(0.05f, 0.48f, 0.62f, 0.96f);

        var button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        Label(go.transform, text, 23, Vector2.zero, Vector2.one, Color.white);
    }

    private static Font GetFont()
    {
        if (cachedFont != null) return cachedFont;
        cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (cachedFont == null)
        {
            var fonts = Resources.FindObjectsOfTypeAll<Font>();
            if (fonts != null && fonts.Length > 0) cachedFont = fonts[0];
        }
        return cachedFont;
    }

    private void ShowMenu()
    {
        Time.timeScale = 1f;
        pendingLevel = -1;
        if (state != null) state.SetState(GameStateSystem.GameState.Menu);
        SetPanels(menu, null);
    }

    private void StartGame()
    {
        Time.timeScale = 1f;
        elapsed = 0f;
        int index = pendingLevel > 0 ? pendingLevel : 1;
        pendingLevel = -1;

        var level = levels;
        if (level != null)
        {
            level.LoadLevel(index);
            level.IsPlaying = true;
        }

        var player = GameArchitecture.Interface.GetModel<PlayerModel>();
        if (player != null) player.Reset();

        if (state != null) state.SetState(GameStateSystem.GameState.Playing);
        SetPanels(null, hud);
        if (timerText != null) timerText.text = "00.0s";
    }

    private void ShowPause()
    {
        if (state == null || state.CurrentState != GameStateSystem.GameState.Playing) return;
        state.SetState(GameStateSystem.GameState.Paused);
        Time.timeScale = 0f;
        pause.SetActive(true);
        result.SetActive(false);
    }

    private void Resume()
    {
        pause.SetActive(false);
        Time.timeScale = 1f;
        if (state != null) state.SetState(GameStateSystem.GameState.Playing);
    }

    private void Restart()
    {
        pendingLevel = levels != null ? levels.LevelIndex : 1;
        pause.SetActive(false);
        result.SetActive(false);
        StartGame();
    }

    private void ShowResult(bool won)
    {
        Time.timeScale = 0f;
        result.SetActive(true);
        pause.SetActive(false);

        if (won)
        {
            int next = levels.LevelIndex == 1 ? 2 : 1;
            pendingLevel = next;
            resultText.text = $"第 {levels.LevelIndex} 关完成";
            if (resultHint != null) resultHint.text = $"用时 {elapsed:0.0} 秒 · 点击继续进入第 {next} 关";
        }
        else
        {
            pendingLevel = -1;
            var reason = GameArchitecture.Interface.GetModel<PlayerModel>().DeathReason;
            resultText.text = "挑战失败";
            if (resultHint != null) resultHint.text = $"{reason} · 用时 {elapsed:0.0} 秒";
        }

        if (state != null)
        {
            state.SetState(won
                ? GameStateSystem.GameState.GameWin
                : GameStateSystem.GameState.GameOver);
        }
    }

    private void NextOrRetry()
    {
        Time.timeScale = 1f;
        result.SetActive(false);
        StartGame();
    }

    private void SetPanels(GameObject visibleFullscreen, GameObject visibleHud)
    {
        if (menu != null) menu.SetActive(visibleFullscreen == menu);
        if (pause != null) pause.SetActive(visibleFullscreen == pause);
        if (result != null) result.SetActive(visibleFullscreen == result);
        if (hud != null) hud.SetActive(visibleHud == hud);
    }
}
