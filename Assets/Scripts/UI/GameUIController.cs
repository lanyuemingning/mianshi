using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using QFramework;

/// <summary>运行时生成主菜单、HUD、暂停、失败和通关界面，并处理关卡循环。</summary>
public class GameUIController : MonoBehaviour
{
    private Canvas canvas;
    private GameObject menu, hud, pause, result;
    private Text timerText, levelText, colorText, tutorialText, resultText, resultHint;
    private Image tutorialBox, colorBox;
    private float elapsed;
    private GameStateSystem state;
    private LevelModel levels;
    private int pendingLevel = -1;
    private static Font cachedFont;

    // 优化的配色方案
    private static readonly Color PrimaryColor = new Color(0.2f, 0.7f, 1.0f);
    private static readonly Color SecondaryColor = new Color(0.9f, 0.45f, 0.2f);
    private static readonly Color AccentColor = new Color(0.25f, 0.85f, 0.75f);
    private static readonly Color BackgroundDark = new Color(0.02f, 0.04f, 0.06f);
    private static readonly Color PanelBackground = new Color(0.03f, 0.08f, 0.12f, 0.95f);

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
            if (timerText != null) timerText.text = $"{elapsed:00.00}s";
            if (levelText != null) levelText.text = $"LEVEL {levels.LevelIndex:00}";
            var player = GameArchitecture.Interface.GetModel<PlayerModel>();
            if (player != null && colorText != null)
            {
                colorText.text = ColorData.GetColorName(player.ColorIndex);
                colorText.color = player.Color;
                if (colorBox != null) colorBox.color = player.Color;
            }
            if (tutorialText != null)
            {
                tutorialText.text = GetTutorialText();
                if (tutorialBox != null)
                {
                    tutorialBox.color = levels.LevelIndex == 1 ? new Color(0.15f, 0.5f, 0.8f, 0.3f) : new Color(0.5f, 0.3f, 0.8f, 0.3f);
                }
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

    private string GetTutorialText()
    {
        if (levels.LevelIndex == 1)
        {
            if (elapsed < 5f) return "按 Space 进行跳跃";
            if (elapsed < 12f) return "空 中 按 Space 进行二段跳";
            return "掌握节奏：单跳 + 双跳";
        }
        if (levels.LevelIndex == 2) return "二段跳挑战：利用空中跳跃跨越更远";
        if (levels.LevelIndex == 3) return "连 续 节 奏：单跳与双跳交替使用";
        return "Space 跳跃 · 空中再按一次二段跳";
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
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        menu = Panel("MainMenu", PanelBackground);
        
        // 标题区域 - 渐变效果
        var titleContainer = new GameObject("TitleContainer", typeof(Image)).transform;
        titleContainer.SetParent(menu.transform, false);
        titleContainer.position = new Vector3(0, 0.7f);
        titleContainer.localScale = Vector3.one;
        
        // 标题背景
        var titleBg = AddImage(titleContainer, new Color(0.1f, 0.3f, 0.5f, 0.8f));
        titleBg.rectTransform.sizeDelta = new Vector2(600, 120);
        
        // 标题文字
        var titleText = AddText(titleContainer, "六次方", 82, new Vector2(0, 10), Color.white);
        titleText.fontStyle = FontStyles.Bold;
        
        var subText = AddText(titleContainer, "COLOR RUNNER", 32, new Vector2(0, -45), new Color(0.3f, 0.85f, 1f));
        subText.alignment = TextAnchor.MiddleCenter;
        subText.fontStyle = FontStyles.Italic;

        // 副标题
        Label(menu.transform, "跳过缺口 · 匹配颜色 · 冲向终点", 24, new Vector2(0.1f, 0.45f), new Vector2(0.9f, 0.52f), new Color(0.7f, 0.85f, 1f));

        // 按钮容器
        var buttonContainer = new GameObject("ButtonContainer", typeof(Image)).transform;
        buttonContainer.SetParent(menu.transform, false);
        buttonContainer.position = new Vector3(0, 0.25f);
        
        var buttonBg = AddImage(buttonContainer, new Color(0.05f, 0.1f, 0.15f, 0.6f));
        buttonBg.rectTransform.sizeDelta = new Vector2(400, 180);

        Button(menu.transform, "开始游戏", new Vector2(0.36f, 0.25f), new Vector2(0.64f, 0.35f), StartGame, PrimaryColor);
        Button(menu.transform, "重新开始", new Vector2(0.36f, 0.15f), new Vector2(0.64f, 0.25f), NextOrRetry, SecondaryColor);

        // 操作说明 - 优化排版
        var controls = Panel("Controls", new Color(0.02f, 0.04f, 0.06f, 0.8f));
        controls.transform.position = new Vector3(-0.3f, -0.35f);
        
        Label(controls.transform, "操作说明", 18, new Vector2(-0.45f, 0.4f), new Vector2(0.45f, 0.48f), Color.white);
        Label(controls.transform, "Space 一段跳", 16, new Vector2(-0.45f, 0.3f), new Vector2(0.45f, 0.36f), PrimaryColor);
        Label(controls.transform, "空中再次按 Space 二段跳", 16, new Vector2(-0.45f, 0.2f), new Vector2(0.45f, 0.26f), PrimaryColor);
        Label(controls.transform, "长按跳跃可延长距离", 16, new Vector2(-0.45f, 0.1f), new Vector2(0.45f, 0.16f), PrimaryColor);
        Label(controls.transform, "Esc 暂停游戏", 16, new Vector2(-0.45f, 0.0f), new Vector2(0.45f, 0.06f), PrimaryColor);
        Label(controls.transform, "1 蓝 · 2 黄 · 3 红", 16, new Vector2(-0.45f, -0.1f), new Vector2(0.45f, -0.04f), new Color(0.8f, 0.8f, 0.8f));

        // 颜色说明
        var colorContainer = new GameObject("ColorLegend", typeof(Image)).transform;
        colorContainer.SetParent(menu.transform, false);
        colorContainer.position = new Vector3(0.3f, -0.35f);
        
        var colorBg = AddImage(colorContainer, new Color(0.02f, 0.04f, 0.06f, 0.8f));
        colorBg.rectTransform.sizeDelta = new Vector2(200, 120);
        
        AddColorLegend(colorContainer, "蓝色", ColorData.Blue, new Vector2(0, 0.35f));
        AddColorLegend(colorContainer, "黄色", ColorData.Yellow, new Vector2(0, 0.15f));
        AddColorLegend(colorContainer, "红色", ColorData.Red, new Vector2(0, -0.05f));

        hud = Panel("GameHUD", new Color(0.02f, 0.04f, 0.06f, 0.7f));
        hud.transform.position = new Vector3(0, 0.45f);
        
        // HUD 顶部行
        var hudTop = new GameObject("HUDTop", typeof(Image)).transform;
        hudTop.SetParent(hud.transform, false);
        hudTop.position = new Vector3(0, 0.4f);
        
        var hudBg = AddImage(hudTop, new Color(0.05f, 0.1f, 0.15f, 0.5f));
        hudBg.rectTransform.sizeDelta = new Vector2(1000, 80);

        timerText = Label(hudTop, "00.00s", 28, new Vector2(-0.35f, 0), new Vector2(-0.15f, 0.05f), Color.white);
        levelText = Label(hudTop, "LEVEL 01", 28, new Vector2(0.35f, 0), new Vector2(0.55f, 0.05f), new Color(0.3f, 0.85f, 1f));
        
        // 颜色指示器
        var colorPanel = new GameObject("ColorIndicator", typeof(Image)).transform;
        colorPanel.SetParent(hudTop, false);
        colorPanel.position = new Vector3(0, 0);
        colorBox = AddImage(colorPanel, ColorData.Blue);
        colorBox.rectTransform.sizeDelta = new Vector2(120, 40);
        
        colorText = AddText(colorPanel, "蓝色", 22, new Vector2(0, 0), Color.white);
        colorText.alignment = TextAnchor.MiddleCenter;
        colorText.fontStyle = FontStyles.Bold;

        // 教学提示框
        tutorialBox = AddImage(hud, new Color(0.15f, 0.5f, 0.8f, 0.25f));
        tutorialBox.rectTransform.sizeDelta = new Vector2(1000, 60);
        tutorialBox.rectTransform.anchoredPosition = new Vector2(0, -0.3f);
        
        tutorialText = AddText(hud, "教学 1：按 Space 练习一段跳", 20, new Vector2(0, -0.3f), Color.white);
        tutorialText.alignment = TextAnchor.MiddleCenter;
        tutorialText.fontStyle = FontStyles.Bold;

        pause = Panel("PauseMenu", PanelBackground);
        Label(pause.transform, "已暂停", 64, new Vector2(-0.2f, 0.3f), new Vector2(0.2f, 0.4f), Color.white);
        Button(pause.transform, "继续游戏", new Vector2(0.36f, 0.15f), new Vector2(0.64f, 0.25f), ResumeGame, PrimaryColor);
        Button(pause.transform, "重新开始", new Vector2(0.36f, 0.05f), new Vector2(0.64f, 0.15f), NextOrRetry, SecondaryColor);
        Button(pause.transform, "返回主菜单", new Vector2(0.36f, -0.05f), new Vector2(0.64f, 0.05f), ReturnToMenu, AccentColor);

        result = Panel("ResultPanel", PanelBackground);
        resultText = AddText(result.transform, "挑战完成！", 64, new Vector2(0, 0.4f), Color.white);
        resultText.alignment = TextAnchor.MiddleCenter;
        resultText.fontStyle = FontStyles.Bold;
        
        resultHint = AddText(result.transform, "用时: 00.00s", 24, new Vector2(0, 0.25f), new Color(0.7f, 0.85f, 1f));
        resultHint.alignment = TextAnchor.MiddleCenter;

        Button(result.transform, "下一关", new Vector2(0.36f, 0.10f), new Vector2(0.64f, 0.20f), NextLevel, PrimaryColor);
        Button(result.transform, "重新挑战", new Vector2(0.36f, 0.0f), new Vector2(0.64f, 0.10f), NextOrRetry, SecondaryColor);
        Button(result.transform, "返回主菜单", new Vector2(0.36f, -0.10f), new Vector2(0.64f, 0.0f), ReturnToMenu, AccentColor);
    }

    private void AddColorLegend(Transform parent, string text, Color color, Vector2 position)
    {
        var colorEntry = new GameObject("ColorEntry", typeof(Image)).transform;
        colorEntry.SetParent(parent, false);
        colorEntry.position = position;
        
        var colorSwatch = AddImage(colorEntry, color);
        colorSwatch.rectTransform.sizeDelta = new Vector2(30, 30);
        colorSwatch.rectTransform.anchoredPosition = new Vector2(-50, 0);
        
        Label(parent, text, 16, new Vector2(-0.2f, position.y - 0.02f), new Vector2(0.2f, position.y + 0.04f), Color.white);
    }

    private void StartGame()
    {
        if (pendingLevel >= 0)
        {
            GameArchitecture.Interface.GetModel<LevelModel>().LoadLevel(pendingLevel);
            pendingLevel = -1;
        }
        SetPanels(null, hud);
        state.ToPlaying();
        elapsed = 0f;
        result.SetActive(false);
    }

    private void ShowMenu()
    {
        SetPanels(menu, null);
        state.SetState(GameStateSystem.GameState.Menu);
    }

    private void ShowPause()
    {
        SetPanels(pause, hud);
        state.SetState(GameStateSystem.GameState.Paused);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        SetPanels(null, hud);
        state.SetState(GameStateSystem.GameState.Playing);
        Time.timeScale = 1f;
    }

    public void ReturnToMenu()
    {
        ShowMenu();
    }

    private void NextLevel()
    {
        int nextLevel = levels.LevelIndex + 1;
        if (nextLevel <= 3)
        {
            pendingLevel = nextLevel;
            StartGame();
        }
        else
        {
            resultText.text = "全关卡通关！";
            resultHint.text = "恭喜完成所有关卡！";
            ShowResult(true);
        }
    }

    private void ShowResult(bool won)
    {
        SetPanels(result, null);
        
        if (won)
        {
            resultText.text = "关卡完成！";
            resultHint.text = $"用时: {elapsed:0.00} 秒";
        }
        else
        {
            var reason = GameArchitecture.Interface.GetModel<PlayerModel>().DeathReason;
            resultText.text = "挑战失败";
            resultHint.text = $"{reason} · 用时 {elapsed:0.00} 秒";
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

    // UI 辅助函数
    private GameObject Panel(string name, Color bgColor)
    {
        var panel = new GameObject(name, typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        var image = panel.GetComponent<Image>();
        image.color = bgColor;
        
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        
        return panel;
    }

    private Text Label(Transform parent, string text, int fontSize, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        var obj = new GameObject("Label", typeof(Text));
        obj.transform.SetParent(parent, false);
        obj.transform.localScale = Vector3.one;
        
        var textComp = obj.GetComponent<Text>();
        textComp.text = text;
        textComp.font = GetFont();
        textComp.fontSize = fontSize;
        textComp.color = color;
        textComp.alignment = TextAnchor.MiddleLeft;
        textComp.fontStyle = FontStyles.Normal;
        textComp.horizontalOverflow = HorizontalWrapMode.Overflow;
        textComp.verticalOverflow = VerticalWrapMode.Overflow;
        textComp.raycastTarget = false;
        
        var rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = Vector2.zero;
        
        return textComp;
    }

    private Text AddText(Transform parent, string text, int fontSize, Vector2 anchoredPosition, Color color)
    {
        var obj = new GameObject("Text", typeof(Text));
        obj.transform.SetParent(parent, false);
        obj.transform.localScale = Vector3.one;
        
        var textComp = obj.GetComponent<Text>();
        textComp.text = text;
        textComp.font = GetFont();
        textComp.fontSize = fontSize;
        textComp.color = color;
        textComp.alignment = TextAnchor.MiddleLeft;
        textComp.fontStyle = FontStyles.Normal;
        textComp.horizontalOverflow = HorizontalWrapMode.Overflow;
        textComp.verticalOverflow = VerticalWrapMode.Overflow;
        textComp.raycastTarget = false;
        
        var rect = obj.GetComponent<RectTransform>();
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(300, 50);
        
        return textComp;
    }

    private Image AddImage(Transform parent, Color color)
    {
        var obj = new GameObject("Image", typeof(Image));
        obj.transform.SetParent(parent, false);
        obj.transform.localScale = Vector3.one;
        
        var img = obj.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        
        var rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        
        return img;
    }

    private void Button(Transform parent, string text, Vector2 anchorMin, Vector2 anchorMax, System.Action onClick, Color? bgColor = null)
    {
        var btnObj = new GameObject("Button", typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);
        btnObj.transform.localScale = Vector3.one;
        
        var image = btnObj.GetComponent<Image>();
        image.color = bgColor ?? new Color(0.2f, 0.6f, 0.9f, 0.8f);
        image.raycastTarget = true;
        
        var btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(onClick);
        btn.transition = Selectable.Transition.ColorTint;
        btn.colors = new UnityEngine.UI.ColorBlock
        {
            normalColor = bgColor ?? new Color(0.2f, 0.6f, 0.9f, 0.8f),
            highlightedColor = bgColor ?? new Color(0.3f, 0.7f, 1f, 1f),
            pressedColor = new Color(0.15f, 0.45f, 0.7f, 1f),
            disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f),
            colorMultiplier = 1f,
            fadeDuration = 0.1f
        };
        
        var textObj = new GameObject("Text", typeof(Text));
        textObj.transform.SetParent(btnObj.transform, false);
        textObj.transform.localScale = Vector3.one;
        
        var textComp = textObj.GetComponent<Text>();
        textComp.text = text;
        textComp.font = GetFont();
        textComp.fontSize = 28;
        textComp.color = Color.white;
        textComp.alignment = TextAnchor.MiddleCenter;
        textComp.fontStyle = FontStyles.Bold;
        textComp.horizontalOverflow = HorizontalWrapMode.Wrap;
        textComp.verticalOverflow = VerticalWrapMode.Wrap;
        textComp.raycastTarget = false;
        
        var rect = textObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        
        var btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.anchorMin = anchorMin;
        btnRect.anchorMax = anchorMax;
        btnRect.sizeDelta = Vector2.zero;
    }

    private Font GetFont()
    {
        if (cachedFont != null) return cachedFont;
        var fonts = Font.GetOSInstalledFontNames();
        foreach (var fontName in fonts)
        {
            if (fontName.Contains("Microsoft") || fontName.Contains("SimSun") || fontName.Contains("Hei"))
            {
                cachedFont = Font.CreateDynamicFontFromOSFont(fontName, 14);
                if (cachedFont != null) return cachedFont;
            }
        }
        cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 14);
        return cachedFont;
    }
}
