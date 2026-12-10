using System;
using System.Collections;
using System.Text;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SixSquare
{
    [DisallowMultipleComponent]
    public sealed class RunnerGameFlow : MonoBehaviour, IController
    {
        [SerializeField] string[] characterPrefabPaths =
        {
            "Prefabs/Player/Player",
            "Prefabs/Player/Variants/GlidePlayer",
            "Prefabs/Player/Variants/LongJumpPlayer"
        };
        [SerializeField] string[] characterNames = { "标准跑者", "滑翔跑者", "大跳跑者" };
        [SerializeField] string[] characterDescriptions =
        {
            "普通起跳并可进行二段跳。",
            "单次起跳；空中按住 Space 减缓下落。",
            "按住空格蓄力提升，松开后继续跃出更远距离；最长蓄力约 15.5 米。"
        };
        [SerializeField] Transform gameplayCameraTarget;
        [SerializeField] GameObject[] scenePlayerTemplates;
        [SerializeField] RunnerCourseManager courseManager;
        [SerializeField] int selectedMode;
        int selectedLevel;
        PlayerController menuCameraTemplate;
        Camera menuCamera;
        Cinemachine.CinemachineBrain menuCameraBrain;
        [SerializeField] string mainSceneName = "MainScene";
        string mainScenePath;
        IRunnerGameSessionSystem sessionSystem;
        AsyncOperation reloadOperation;
        bool waitingForReload;
        bool scoreSubmitted;
        bool showResultNextFrame;
        IPanelLoaderPool originalPanelLoaderPool;
        RunnerPanelLoaderPool runnerPanelLoaderPool;
        PlayerController player;
        RunnerPanel panel;
        Vector3 spawnPosition;
        Quaternion spawnRotation;
        float startZ;
        float finalDistance;
        float distanceBeforeCurrentLevel;
        bool resultShown;
        bool transitioningLevel;
        bool retryingSession;
        const string RetryPendingKey = "SixSquare.RetryPending";
        const string RetryModeKey = "SixSquare.RetryMode";
        const string RetryLevelKey = "SixSquare.RetryLevel";
        int selectedCharacter;
        public int SelectedCharacterIndex => selectedCharacter;
        public int SelectedModeIndex => selectedMode;
        public string CurrentModeName => selectedMode == 0 ? "无尽模式" : "关卡模式";
        float previousTimeScale = 1f;
        public IArchitecture GetArchitecture() => GameArchitecture.Interface;

        void Awake()
        {
            mainScenePath = SceneManager.GetActiveScene().path;
            if (!courseManager) courseManager = FindObjectOfType<RunnerCourseManager>();
            sessionSystem = this.GetSystem<IRunnerGameSessionSystem>();
            var session = sessionSystem.Session;
            retryingSession = PlayerPrefs.GetInt(RetryPendingKey, 0) == 1 && session.State == RunnerSessionState.Result;
            if (retryingSession)
            {
                selectedMode = PlayerPrefs.GetInt(RetryModeKey, selectedMode);
                selectedLevel = Mathf.Clamp(PlayerPrefs.GetInt(RetryLevelKey, 0), 0, 1);
                if (courseManager && selectedMode == 1)
                    courseManager.Configure(false, selectedLevel);
            }
            PlayerPrefs.DeleteKey(RetryPendingKey);
            PlayerPrefs.DeleteKey(RetryModeKey);
            PlayerPrefs.DeleteKey(RetryLevelKey);
            selectedCharacter = ResolveSelectedCharacter(session.SelectedPrefabId);
            if (session.State == RunnerSessionState.MainMenu && PlayerPrefs.HasKey("SixSquare.SelectedCharacter"))
                selectedCharacter = Mathf.Clamp(PlayerPrefs.GetInt("SixSquare.SelectedCharacter", selectedCharacter), 0, characterPrefabPaths.Length - 1);
            this.RegisterEvent<PlayerFailedEvent>(OnPlayerFailed);
            this.RegisterEvent<LevelCompletedEvent>(OnLevelCompleted);
            var scenePlayers = FindObjectsOfType<PlayerController>();
            if (scenePlayers.Length > 0)
            {
                var template = scenePlayers[scenePlayers.Length - 1];
                spawnPosition = template.transform.position;
                spawnRotation = template.transform.rotation;
                if (!gameplayCameraTarget) gameplayCameraTarget = template.transform;
                scenePlayerTemplates = new GameObject[scenePlayers.Length];
                menuCameraTemplate = template;
                PrepareMenuCameraTemplate(template);
                for (int i = 0; i < scenePlayers.Length; i++)
                {
                    scenePlayerTemplates[i] = scenePlayers[i].gameObject;
                    if (scenePlayers[i] != template) scenePlayers[i].gameObject.SetActive(false);
                }
            }
            var uiRoot = UIKit.Root;
            uiRoot.ScreenSpaceCameraRenderMode();
            uiRoot.SetResolution(1280, 720, 0.5f);
            OpenRunnerPanel();
            Time.timeScale = 1f;
            if (retryingSession)
                StartCoroutine(RetryAfterPanelOpens());
        }

        sealed class RunnerPanelLoaderPool : AbstractPanelLoaderPool, IPanelLoaderPool
        {
            readonly IPanelLoaderPool previousPool;
            public RunnerPanelLoaderPool(IPanelLoaderPool previousPool) { this.previousPool = previousPool; }
            protected override IPanelLoader CreatePanelLoader() => new RunnerPanelLoader(previousPool);
            void IPanelLoaderPool.RecycleLoader(IPanelLoader panelLoader)
            {
                if (panelLoader is RunnerPanelLoader runnerLoader && runnerLoader.UsesFallback && previousPool != null)
                    previousPool.RecycleLoader(runnerLoader.DetachFallback());
                else base.RecycleLoader(panelLoader);
            }
        }

        sealed class RunnerPanelLoader : IPanelLoader
        {
            readonly IPanelLoader fallback;
            public RunnerPanelLoader(IPanelLoaderPool previousPool)
            {
                fallback = previousPool is RunnerPanelLoaderPool || previousPool == null
                    ? new DefaultPanelLoaderPool.DefaultPanelLoader()
                    : previousPool.AllocateLoader();
            }
            GameObject loaded;
            bool usesFallback;
            public bool UsesFallback => usesFallback;
            public IPanelLoader DetachFallback() => fallback;
            public GameObject LoadPanelPrefab(PanelSearchKeys keys)
            {
                loaded = Resources.Load<GameObject>("RunnerPanel");
                usesFallback = !loaded;
                return loaded ? loaded : fallback.LoadPanelPrefab(keys);
            }
            public void LoadPanelPrefabAsync(PanelSearchKeys keys, Action<GameObject> onLoad)
            {
                var request = Resources.LoadAsync<GameObject>("RunnerPanel");
                request.completed += _ =>
                {
                    loaded = request.asset as GameObject;
                    usesFallback = !loaded;
                    if (loaded) onLoad(loaded);
                    else fallback.LoadPanelPrefabAsync(keys, onLoad);
                };
            }
            public void Unload()
            {
                loaded = null;
                if (usesFallback) fallback.Unload();
                usesFallback = false;
            }
        }

        void OpenRunnerPanel()
        {
            if (!(UIKit.Config.PanelLoaderPool is RunnerPanelLoaderPool))
            {
                originalPanelLoaderPool = UIKit.Config.PanelLoaderPool;
                runnerPanelLoaderPool = new RunnerPanelLoaderPool(originalPanelLoaderPool);
                UIKit.Config.PanelLoaderPool = runnerPanelLoaderPool;
            }
            UIKit.OpenPanel<RunnerPanel>(UILevel.Common, prefabName: "RunnerPanel");
        }

        void PrepareMenuCameraTemplate(PlayerController template)
        {
            if (!template) return;
            template.enabled = false;
            foreach (var collider in template.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var renderer in template.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            menuCamera = template.GetComponentInChildren<Camera>(true);
            if (menuCamera)
            {
                menuCamera.gameObject.SetActive(true);
                menuCamera.enabled = true;
                var listener = menuCamera.GetComponent<AudioListener>();
                if (listener) listener.enabled = true;
                menuCameraBrain = menuCamera.GetComponent<Cinemachine.CinemachineBrain>();
                if (menuCameraBrain) menuCameraBrain.enabled = true;
            }
            var transition = template.GetComponentInChildren<OpeningCameraTransition>(true);
            if (transition) transition.enabled = false;
            foreach (var virtualCamera in template.GetComponentsInChildren<Cinemachine.CinemachineVirtualCamera>(true))
                virtualCamera.enabled = false;
        }

        void SetMenuCameraActive(bool active)
        {
            if (menuCamera)
            {
                menuCamera.gameObject.SetActive(active);
                menuCamera.enabled = active;
                var listener = menuCamera.GetComponent<AudioListener>();
                if (listener) listener.enabled = active;
            }
            if (menuCameraBrain) menuCameraBrain.enabled = active;
        }

        static int ResolveSelectedCharacter(string prefabId)
        {
            if (string.IsNullOrEmpty(prefabId)) return 0;
            for (int i = 0; i < 3; i++)
            {
                string path = i == 0 ? "Prefabs/Player/Player" : i == 1 ? "Prefabs/Player/Variants/GlidePlayer" : "Prefabs/Player/Variants/LongJumpPlayer";
                if (string.Equals(prefabId, path, StringComparison.Ordinal)) return i;
            }
            return 0;
        }

        IEnumerator RetryAfterPanelOpens()
        {
            yield return null;
            if (sessionSystem == null || !panel) yield break;
            SpawnSelected(isRetry: true);
        }

        void OnPlayerFailed(PlayerFailedEvent e)
        {
            if (transitioningLevel) return;
            if (player && e.Player == player.gameObject) ShowResult(false);
        }
        void OnLevelCompleted(LevelCompletedEvent e)
        {
            if (!player || e.Player != player.gameObject) return;
            if (selectedMode == 1 && courseManager)
            {
                if (transitioningLevel) return;
                transitioningLevel = true;
                StartCoroutine(ContinueToNextLevelAfterPhysics());
                return;
            }
            ShowResult(true);
        }

        IEnumerator ContinueToNextLevelAfterPhysics()
        {
            yield return null;
            ContinueToNextLevel();
        }

        void ContinueToNextLevel()
        {
            if (!player || !courseManager)
            {
                transitioningLevel = false;
                return;
            }
            float traveled = distanceBeforeCurrentLevel + player.RunDistance;
            selectedLevel = courseManager.AdvanceLevel();
            Physics.SyncTransforms();
            float nextLevelZ = spawnPosition.z;
            var replacement = Resources.Load<GameObject>(characterPrefabPaths[selectedCharacter]);
            if (!replacement)
            {
                transitioningLevel = false;
                ShowResult(true);
                return;
            }

            var previousPlayer = player.gameObject;
            previousPlayer.SetActive(false);
            Destroy(previousPlayer);

            player = Instantiate(replacement, new Vector3(spawnPosition.x, spawnPosition.y, nextLevelZ), spawnRotation).GetComponent<PlayerController>();
            if (!player)
            {
                transitioningLevel = false;
                ShowResult(true);
                return;
            }
            ActivatePlayerCamera(player.transform);
            BeginOpeningCamera(player.transform);

            distanceBeforeCurrentLevel = traveled;
            resultShown = false;
            showResultNextFrame = false;
            transitioningLevel = false;
            Time.timeScale = 1f;
            if (panel) { panel.ShowHud(); panel.UpdateDistance(traveled); panel.UpdateModeHud(courseManager.CurrentLevelName); }
        }
        void OnDestroy()
        {
            this.UnRegisterEvent<PlayerFailedEvent>(OnPlayerFailed);
            this.UnRegisterEvent<LevelCompletedEvent>(OnLevelCompleted);
            Time.timeScale = 1f;
        }

        void Update()
        {
            EnsureRenderingCamera();
            if (waitingForReload && reloadOperation != null && reloadOperation.isDone)
            {
                waitingForReload = false;
                reloadOperation = null;
                Time.timeScale = 1f;
                return;
            }
            if (transitioningLevel) return;
            bool loopsCampaign = selectedMode == 1 && courseManager != null;
            if (showResultNextFrame)
            {
                showResultNextFrame = false;
                if (player && (player.HasFailed || (player.HasFinished && !loopsCampaign))) ShowResult(player.HasFinished);
            }
            if (!player || !player.gameObject.activeInHierarchy) return;
            var distance = sessionSystem.Session.State == RunnerSessionState.Running
                ? sessionSystem.UpdateRunDistance(startZ + distanceBeforeCurrentLevel + player.RunDistance)
                : sessionSystem.Session.RunDistance;
            if (!resultShown && panel) panel.UpdateDistance(distance);
            if (Input.GetKeyDown(KeyCode.Escape) && !resultShown)
            {
                if (Time.timeScale > 0f) Pause();
                else Resume();
            }
            if (!resultShown && (player.HasFailed || (player.HasFinished && !loopsCampaign))) ShowResult(player.HasFinished);
        }

        void EnsureRenderingCamera()
        {
            var cameras = Camera.allCameras;
            if (cameras != null && cameras.Length > 0) return;
            if (player && player.gameObject.activeInHierarchy)
            {
                var playerCamera = player.GetComponentInChildren<Camera>(true);
                if (playerCamera)
                {
                    playerCamera.gameObject.SetActive(true);
                    playerCamera.enabled = true;
                    var brain = playerCamera.GetComponent<Cinemachine.CinemachineBrain>();
                    if (brain) brain.enabled = true;
                    Debug.LogWarning("No rendering camera was active; restored the selected player's camera.", player);
                    return;
                }
            }
            if (menuCameraTemplate)
            {
                menuCameraTemplate.gameObject.SetActive(true);
                SetMenuCameraActive(true);
                Debug.LogWarning("No rendering camera was active; restored the menu camera.", this);
            }
            else Debug.LogError("No active rendering camera is available in the current scene or player prefab.", this);
        }

        public void AttachPanel(RunnerPanel value)
        {
            panel = value;
            if (player && (player.HasFailed || player.HasFinished)) ShowResult(player.HasFinished);
        }
        public void OpenModeSelection()
        {
            if (sessionSystem.Session.State != RunnerSessionState.MainMenu) return;
            if (panel) panel.ShowModeSelection();
        }
        public void SelectMode(int index)
        {
            selectedMode = Mathf.Clamp(index, 0, 1);
            if (panel) panel.UpdateModeSelection(selectedMode);
        }
        public void ContinueToCharacterSelection()
        {
            if (sessionSystem.Session.State != RunnerSessionState.MainMenu) return;
            sessionSystem.EnterCharacterSelection();
            sessionSystem.SelectCharacter(characterPrefabPaths[selectedCharacter]);
            if (panel) panel.ShowSelection();
        }
        public void OpenSelection() => OpenModeSelection();
        public void SelectCharacter(int index)
        {
            selectedCharacter = Mathf.Clamp(index, 0, characterPrefabPaths.Length - 1);
            if (!sessionSystem.SelectCharacter(characterPrefabPaths[selectedCharacter])) return;
            PlayerPrefs.SetInt("SixSquare.SelectedCharacter", selectedCharacter);
            PlayerPrefs.Save();
        }
        public string GetSelectedCharacterInfo()
        {
            int index = Mathf.Clamp(selectedCharacter, 0, characterNames.Length - 1);
            return $"{characterNames[index]}\n{characterDescriptions[index]}";
        }
        public void StartSelected()
        {
            Time.timeScale = 1f;
            SpawnSelected(isRetry: false);
        }
        public void Retry()
        {
            if (waitingForReload || !resultShown) return;
            PlayerPrefs.SetInt(RetryPendingKey, 1);
            PlayerPrefs.SetInt(RetryModeKey, selectedMode);
            PlayerPrefs.SetInt(RetryLevelKey, selectedLevel);
            PlayerPrefs.Save();
            UIKit.ClosePanel<RunnerPanel>();
            reloadOperation = string.IsNullOrEmpty(mainScenePath)
                ? SceneManager.LoadSceneAsync(mainSceneName, LoadSceneMode.Single)
                : SceneManager.LoadSceneAsync(mainScenePath, LoadSceneMode.Single);
            if (reloadOperation == null)
            {
                Debug.LogError("Unable to reload gameplay scene: " + (string.IsNullOrEmpty(mainScenePath) ? mainSceneName : mainScenePath), this);
                return;
            }
            waitingForReload = true;
            reloadOperation.allowSceneActivation = true;
            Time.timeScale = 1f;
        }
        void SpawnSelected(bool isRetry)
        {
            var prefab = Resources.Load<GameObject>(characterPrefabPaths[selectedCharacter]);
            if (!prefab)
            {
                Debug.LogError("Missing player prefab at Resources/" + characterPrefabPaths[selectedCharacter], this);
                return;
            }
            if (courseManager)
            {
                if (selectedMode == 0) courseManager.Configure(true, 0);
                else
                {
                    if (!isRetry) selectedLevel = 0;
                    courseManager.Configure(false, selectedLevel);
                }
            }
            player = Instantiate(prefab, spawnPosition, spawnRotation).GetComponent<PlayerController>();
            if (!player)
            {
                Debug.LogError("Selected player prefab has no PlayerController.", this);
                return;
            }
            SetMenuCameraActive(false);
            ActivatePlayerCamera(player.transform);
            if (scenePlayerTemplates != null)
                foreach (var template in scenePlayerTemplates)
                    if (template && template != (menuCameraTemplate ? menuCameraTemplate.gameObject : null)) template.SetActive(false);
            BeginOpeningCamera(player.transform);
            startZ = player.RunStartZ;
            if (courseManager) courseManager.ResetForRun(player.transform, startZ);
            distanceBeforeCurrentLevel = 0f;
            finalDistance = 0f;
            resultShown = false;
            transitioningLevel = false;
            bool sessionStarted = isRetry
                ? sessionSystem.RetryRun(startZ)
                : sessionSystem.StartRun(startZ);
            if (!sessionStarted)
            {
                Debug.LogError("Runner session rejected the run start. State: " + sessionSystem.Session.State, this);
                Destroy(player.gameObject);
                player = null;
                return;
            }
            showResultNextFrame = true;
            if (panel) { panel.ShowHud(); panel.UpdateModeHud(courseManager ? courseManager.CurrentLevelName : CurrentModeName); }
        }
        void BeginOpeningCamera(Transform playerRoot)
        {
            if (!playerRoot) return;
            foreach (var virtualCamera in playerRoot.GetComponentsInChildren<Cinemachine.CinemachineVirtualCamera>(true))
                virtualCamera.enabled = true;
            var openingTransition = playerRoot.GetComponentInChildren<OpeningCameraTransition>(true);
            if (!openingTransition) return;
            openingTransition.enabled = true;
            openingTransition.BindPlayer(playerRoot);
            openingTransition.BeginGameplayShot();
        }

        void ActivatePlayerCamera(Transform playerRoot)
        {
            if (!playerRoot) return;
            var cameras = playerRoot.GetComponentsInChildren<Camera>(true);
            Camera selectedCamera = null;
            foreach (var camera in cameras)
            {
                if (camera && camera.CompareTag("MainCamera")) { selectedCamera = camera; break; }
            }
            if (!selectedCamera && cameras.Length > 0) selectedCamera = cameras[cameras.Length - 1];
            foreach (var camera in cameras)
            {
                if (!camera) continue;
                bool activeCamera = camera == selectedCamera;
                // The secondary Camera shares its GameObject with the gameplay virtual camera.
                // Disable only its render output so Cinemachine can still select that shot.
                camera.enabled = activeCamera;
                if (activeCamera) camera.gameObject.SetActive(true);
                var listener = camera.GetComponent<AudioListener>();
                if (listener) listener.enabled = activeCamera;
            }
            if (selectedCamera)
            {
                var brain = selectedCamera.GetComponent<Cinemachine.CinemachineBrain>();
                if (brain) brain.enabled = true;
                selectedCamera.tag = "MainCamera";
            }
        }
        public void Pause()
        {
            if (resultShown || !player || !sessionSystem.PauseRun()) return;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (panel) panel.ShowPause();
        }
        public void Resume()
        {
            if (!sessionSystem.ResumeRun()) return;
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            if (panel) panel.ShowHud();
        }
        void ShowResult(bool finished)
        {
            if (resultShown) return;
            resultShown = true;
            finalDistance = player ? distanceBeforeCurrentLevel + player.RunDistance : sessionSystem.Session.RunDistance;
            scoreSubmitted = false;
            sessionSystem.EndRun(startZ + finalDistance);
            Time.timeScale = 0f;
            if (panel) panel.ShowResult(finalDistance, finished);
        }
        public void SubmitScore(string playerName)
        {
            if (!resultShown || scoreSubmitted || string.IsNullOrWhiteSpace(playerName)) return;
            scoreSubmitted = sessionSystem.SubmitResultName(playerName);
        }
        public string GetRankingText()
        {
            var entries = sessionSystem.Scoreboard.Entries;
            var builder = new StringBuilder();
            for (int i = 0; i < entries.Count; i++)
                builder.Append(i + 1).Append(". ").Append(entries[i].PlayerName).Append("  ").Append(entries[i].Distance.ToString("0.0")).Append(" m\n");
            if (entries.Count == 0) builder.Append("还没有成绩");
            return builder.ToString();
        }
        public void ReturnToMenu()
        {
            if (waitingForReload) return;
            if (!resultShown && player)
            {
                ShowResult(player.HasFinished);
                return;
            }
            if (!sessionSystem.ReturnToMainMenu()) return;

            if (player)
            {
                player.gameObject.SetActive(false);
                Destroy(player.gameObject);
            }
            player = null;
            resultShown = false;
            transitioningLevel = false;
            scoreSubmitted = false;
            showResultNextFrame = false;
            Time.timeScale = 1f;
            if (courseManager) courseManager.ShowMenuBackdrop();
            SetMenuCameraActive(true);
            if (panel) panel.ShowMain();
        }
    }
}
