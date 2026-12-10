using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace SixSquare
{
    public sealed class RunnerPanel : UIPanel
    {
        [SerializeField] GameObject mainView;
        [SerializeField] GameObject modeView;
        [SerializeField] GameObject selectionView;
        [SerializeField] Button endlessModeButton;
        [SerializeField] Button campaignModeButton;
        [SerializeField] Button modeContinueButton;
        [SerializeField] Button modeBackButton;
        [SerializeField] Text modeInfoText;
        [SerializeField] GameObject[] modeMarkers;
        [SerializeField] GameObject pauseView;
        [SerializeField] GameObject resultView;
        [SerializeField] GameObject hudView;
        [SerializeField] Text distanceText;
        [SerializeField] Text modeHudText;
        [SerializeField] Text resultTitleText;
        [SerializeField] Button selectionBackButton;
        [SerializeField] Button pauseReturnButton;
        [SerializeField] string completedTitle = "关卡完成";
        [SerializeField] string failedTitle = "游戏失败";
        [SerializeField] string distanceFormat = "距离  {0:0.0} m";
        [SerializeField] string resultDistanceFormat = "本次奔跑：{0:0.0} 米";
        [SerializeField] Text characterInfoText;
        [SerializeField] GameObject[] selectionMarkers;
        [SerializeField] Text resultDistanceText;
        [SerializeField] Text rankingText;
        [SerializeField] InputField playerNameInput;
        [SerializeField] Button startButton;
        [SerializeField] Button standardButton;
        [SerializeField] Button glideButton;
        [SerializeField] Button longJumpButton;
        [SerializeField] Button confirmCharacterButton;
        [SerializeField] Button pauseButton;
        [SerializeField] Button resumeButton;
        [SerializeField] Button retryButton;
        [SerializeField] Button submitScoreButton;
        [SerializeField] Button returnMenuButton;
        RunnerGameFlow flow;
        bool submitted;

        protected override void OnOpen(IUIData uiData)
        {
            flow = FindObjectOfType<RunnerGameFlow>();
            Bind(startButton, OnStart);
            Bind(endlessModeButton, () => flow?.SelectMode(0));
            Bind(campaignModeButton, () => flow?.SelectMode(1));
            Bind(modeContinueButton, OnContinueMode);
            Bind(modeBackButton, () => ShowMain());
            if (playerNameInput) playerNameInput.onValueChanged.RemoveListener(OnNameChanged);
            Bind(standardButton, () => OnChoose(0));
            Bind(glideButton, () => OnChoose(1));
            Bind(longJumpButton, () => OnChoose(2));
            Bind(confirmCharacterButton, OnConfirmCharacter);
            Bind(pauseButton, () => flow?.Pause());
            Bind(resumeButton, () => flow?.Resume());
            Bind(retryButton, OnRetry);
            Bind(submitScoreButton, OnSubmitScore);
            Bind(returnMenuButton, OnReturnMenu);
            Bind(selectionBackButton, OnReturnMenu);
            Bind(pauseReturnButton, OnReturnMenu);
            if (playerNameInput) playerNameInput.onValueChanged.AddListener(OnNameChanged);
            if (playerNameInput) OnNameChanged(playerNameInput.text);
            if (flow) flow.AttachPanel(this);
            ShowMain();
        }

        void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (!button) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        void OnStart() { if (flow) flow.OpenModeSelection(); }
        void OnContinueMode() { if (flow) flow.ContinueToCharacterSelection(); }
        public void ShowModeSelection()
        {
            SetView(modeView);
            if (flow) UpdateModeSelection(flow.SelectedModeIndex);
        }
        public void UpdateModeSelection(int mode)
        {
            if (modeInfoText) modeInfoText.text = mode == 0
                ? "无尽生成 · 路线不断延伸，挑战你的最远距离"
                : "关卡循环 · Level 1 与 Level 2 交替挑战";
            if (endlessModeButton) endlessModeButton.interactable = mode != 0;
            if (campaignModeButton) campaignModeButton.interactable = mode != 1;
            if (modeMarkers != null)
                for (int i = 0; i < modeMarkers.Length; i++)
                    if (modeMarkers[i]) modeMarkers[i].SetActive(i == mode);
        }
        void OnChoose(int index)
        {
            if (!flow) return;
            flow.SelectCharacter(index);
            RefreshCharacterInfo();
        }
        void OnConfirmCharacter()
        {
            if (!flow) return;
            flow.StartSelected();
            if (flow) ShowHud();
        }
        void OnRetry()
        {
            if (!flow) return;
            flow.Retry();
            if (flow) ShowHud();
        }
        void OnNameChanged(string value)
        {
            if (submitScoreButton) submitScoreButton.interactable = !submitted && !string.IsNullOrWhiteSpace(value);
        }

        void OnSubmitScore()
        {
            if (submitted || !flow || !playerNameInput || string.IsNullOrWhiteSpace(playerNameInput.text)) return;
            submitted = true;
            var name = playerNameInput.text.Trim();
            flow.SubmitScore(name);
            if (submitScoreButton) submitScoreButton.interactable = false;
            if (rankingText) rankingText.text = flow.GetRankingText();
        }
        void OnReturnMenu()
        {
            if (!flow) return;
            flow.ReturnToMenu();
        }

        public void ShowMain()
        {
            SetView(mainView);

        }
        public void ShowSelection()
        {
            SetView(selectionView);
            RefreshCharacterInfo();
        }
        public void ShowHud()
        {
            SetView(null);

        }
        public void ShowPause()
        {
            SetView(pauseView);

        }
        public void ShowResult(float distance, bool finished)
        {
            submitted = false;
            SetView(resultView);
            if (resultTitleText) resultTitleText.text = finished ? completedTitle : failedTitle;
            if (resultDistanceText) resultDistanceText.text = string.Format(resultDistanceFormat, distance);
            if (rankingText && flow) rankingText.text = flow.GetRankingText();
            if (playerNameInput) playerNameInput.text = string.Empty;
            if (submitScoreButton) submitScoreButton.interactable = false;
        }
        public void UpdateDistance(float distance)
        {
            if (distanceText) distanceText.text = string.Format(distanceFormat, distance);
        }
        public void UpdateModeHud(string label)
        {
            if (modeHudText) modeHudText.text = label;
        }

        void RefreshCharacterInfo()
        {
            if (!flow) return;
            if (characterInfoText) characterInfoText.text = flow.GetSelectedCharacterInfo();
            if (selectionMarkers == null) return;
            for (int i = 0; i < selectionMarkers.Length; i++)
                if (selectionMarkers[i]) selectionMarkers[i].SetActive(i == flow.SelectedCharacterIndex);
        }
        void SetView(GameObject active)
        {
            if (mainView) mainView.SetActive(mainView == active);
            if (modeView) modeView.SetActive(modeView == active);
            if (selectionView) selectionView.SetActive(selectionView == active);
            if (pauseView) pauseView.SetActive(pauseView == active);
            if (resultView) resultView.SetActive(resultView == active);
            if (hudView) hudView.SetActive(active == null || active == pauseView);
            if (distanceText) distanceText.gameObject.SetActive(active == null || active == pauseView);
        }
        protected override void OnClose() { }
    }
}
