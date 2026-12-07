using UnityEngine;
using UnityEngine.UI;
using QFramework;

/// <summary>兼容旧场景引用的 UI 管理器。实际运行时 UI 由 GameUIController 生成。</summary>
public class UIManager : MonoBehaviour
{
    public GameObject mainMenuPanel;
    public GameObject gameHUDPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public GameObject gameWinPanel;
    public Text levelText;
    public Text timeText;
    public Text colorText;
    public Text messageText;
    public Text finalTimeText;

    public void StartGame()
    {
        SetPanels(false, true, false, false, false);
        GameArchitecture.Interface.GetSystem<GameStateSystem>().ToPlaying();
    }
    public void PauseGame() { if (pausePanel != null) pausePanel.SetActive(true); GameArchitecture.Interface.GetSystem<GameStateSystem>().ToPaused(); Time.timeScale = 0f; }
    public void ResumeGame() { if (pausePanel != null) pausePanel.SetActive(false); GameArchitecture.Interface.GetSystem<GameStateSystem>().SetState(GameStateSystem.GameState.Playing); Time.timeScale = 1f; }
    public void GameOver(string reason) { if (messageText != null) messageText.text = reason; SetPanels(false, false, false, true, false); Time.timeScale = 0f; }
    public void GameWin() { SetPanels(false, false, false, false, true); Time.timeScale = 0f; }
    public void ReturnToMenu() { SetPanels(true, false, false, false, false); Time.timeScale = 1f; }
    private void SetPanels(bool menu, bool hud, bool paused, bool over, bool win)
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(menu); if (gameHUDPanel != null) gameHUDPanel.SetActive(hud); if (pausePanel != null) pausePanel.SetActive(paused); if (gameOverPanel != null) gameOverPanel.SetActive(over); if (gameWinPanel != null) gameWinPanel.SetActive(win);
    }
}
