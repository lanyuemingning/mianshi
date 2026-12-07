using UnityEngine;
using UnityEngine.UI;
using System;
using QFramework;

/// <summary>运行时生成主菜单、HUD、暂停、失败和通关 UI。</summary>
public class GameUIController : MonoBehaviour
{
    private Canvas canvas;
    private GameObject menu, hud, pause, result;
    private Text timerText, levelText, colorText, resultText;
    private float elapsed;
    private GameStateSystem state;
    private LevelModel levels;

    private void Start()
    {
        state = GameArchitecture.Interface.GetSystem<GameStateSystem>();
        levels = GameArchitecture.Interface.GetModel<LevelModel>();
        BuildUI();
        ShowMenu();
    }

    private void Update()
    {
        if (state == null) return;
        if (state.CurrentState == GameStateSystem.GameState.Playing)
        {
            elapsed += Time.deltaTime;
            timerText.text = $"{elapsed:00.0}s";
            levelText.text = $"LEVEL {levels.LevelIndex:00}";
            var p = GameArchitecture.Interface.GetModel<PlayerModel>();
            colorText.text = ColorData.GetColorName(p.ColorIndex);
            colorText.color = p.Color;
        }
        else if (state.CurrentState == GameStateSystem.GameState.GameOver && result.activeSelf == false)
            ShowResult(false);
        else if (state.CurrentState == GameStateSystem.GameState.GameWin && result.activeSelf == false)
            ShowResult(true);
        if (Input.GetKeyDown(KeyCode.Escape) && state.CurrentState == GameStateSystem.GameState.Playing) ShowPause();
    }

    private void BuildUI()
    {
        var canvasGo = new GameObject("GameCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080);
        menu = Panel("MainMenu", new Color(.025f,.08f,.13f,.94f));
        Label(menu.transform,"六次方",64, new Vector2(0,.23f),new Vector2(1,.75f),Color.white);
        Label(menu.transform,"COLOR RUNNER",22,new Vector2(0,.18f),new Vector2(1,.35f),new Color(.3f,.85f,1));
        Label(menu.transform,"跳过缺口 · 匹配颜色 · 冲向终点",24,new Vector2(.08f,.42f),new Vector2(.92f,.55f),Color.white);
        Button(menu.transform,"开始游戏",new Vector2(.36f,.25f),new Vector2(.64f,.36f),StartGame);
        Label(menu.transform,"Space 跳跃 / 长按长跳     1 蓝 · 2 黄 · 3 红     Esc 暂停",18,new Vector2(.1f,.08f),new Vector2(.9f,.17f),new Color(.7f,.82f,.88f));
        hud = new GameObject("HUD",typeof(RectTransform)); hud.transform.SetParent(canvas.transform,false);
        timerText=Label(hud.transform,"00.0s",26,new Vector2(.78f,.88f),new Vector2(.96f,.98f),Color.white);
        levelText=Label(hud.transform,"LEVEL 01",22,new Vector2(.03f,.88f),new Vector2(.22f,.98f),Color.white);
        colorText=Label(hud.transform,"蓝色",22,new Vector2(.4f,.88f),new Vector2(.6f,.98f),Color.cyan);
        Button(hud.transform,"暂停",new Vector2(.87f,.04f),new Vector2(.97f,.12f),ShowPause);
        pause=Panel("PausePanel",new Color(.01f,.04f,.08f,.9f));
        Label(pause.transform,"已暂停",48,new Vector2(.1f,.65f),new Vector2(.9f,.82f),Color.white);
        Button(pause.transform,"继续",new Vector2(.34f,.48f),new Vector2(.66f,.58f),Resume);
        Button(pause.transform,"重新开始",new Vector2(.34f,.34f),new Vector2(.66f,.44f),Restart);
        Button(pause.transform,"返回标题",new Vector2(.34f,.2f),new Vector2(.66f,.3f),ShowMenu);
        result=Panel("ResultPanel",new Color(.01f,.04f,.08f,.92f));
        resultText=Label(result.transform,"",42,new Vector2(.08f,.56f),new Vector2(.92f,.78f),Color.white);
        Button(result.transform,"继续",new Vector2(.34f,.38f),new Vector2(.66f,.49f),NextOrRetry);
        Button(result.transform,"返回标题",new Vector2(.34f,.22f),new Vector2(.66f,.33f),ShowMenu);
    }

    private GameObject Panel(string name,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(canvas.transform,false);
        var rt=(RectTransform)go.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
        go.GetComponent<Image>().color=color;return go;
    }
    private Text Label(Transform parent,string text,int size,Vector2 min,Vector2 max,Color color)
    {
        var go=new GameObject("Label",typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
        var rt=(RectTransform)go.transform;rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var t=go.GetComponent<Text>();t.text=text;t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.color=color;t.resizeTextForBestFit=true;t.horizontalOverflow=HorizontalWrapMode.Wrap;return t;
    }
    private void Button(Transform parent,string text,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction click)
    {
        var go=new GameObject(text+"Button",typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
        var rt=(RectTransform)go.transform;rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var image=go.GetComponent<Image>();image.color=new Color(.05f,.48f,.62f,.96f);
        var b=go.GetComponent<Button>();b.targetGraphic=image;b.onClick.AddListener(click);
        Label(go.transform,text,23,new Vector2(0,0),new Vector2(1,1),Color.white);
    }
    private void ShowMenu(){Time.timeScale=1;state.SetState(GameStateSystem.GameState.Menu);menu.SetActive(true);hud.SetActive(false);pause.SetActive(false);result.SetActive(false);timerRunning=false;}
    private void StartGame(){menu.SetActive(false);pause.SetActive(false);result.SetActive(false);hud.SetActive(true);elapsed=0;levels.LoadLevel(levels.LevelIndex);GameArchitecture.Interface.GetModel<PlayerModel>().Reset();state.ToPlaying();levels.IsPlaying=true;}
    private void ShowPause(){if(state.CurrentState!=GameStateSystem.GameState.Playing)return;pause.SetActive(true);result.SetActive(false);state.ToPaused();Time.timeScale=0;}
    private void Resume(){pause.SetActive(false);state.SetState(GameStateSystem.GameState.Playing);Time.timeScale=1;}
    private void Restart(){Time.timeScale=1;StartGame();}
    private void ShowResult(bool won){Time.timeScale=0;result.SetActive(true);pause.SetActive(false);resultText.text=won?$"第 {levels.LevelIndex} 关完成\n用时 {elapsed:0.0} 秒":"挑战失败\n"+GameArchitecture.Interface.GetModel<PlayerModel>().DeathReason;state.SetState(won?GameStateSystem.GameState.GameWin:GameStateSystem.GameState.GameOver);}
    private void NextOrRetry(){if(state.CurrentState==GameStateSystem.GameState.GameWin)levels.LoadLevel(levels.LevelIndex==1?2:1);StartGame();}
}
