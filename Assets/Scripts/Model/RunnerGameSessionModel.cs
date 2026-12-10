using QFramework;
using UnityEngine;

namespace SixSquare
{
    public enum RunnerSessionState
    {
        MainMenu,
        CharacterSelection,
        Running,
        Paused,
        Result
    }

    /// <summary>Runtime-only run/session state. A retry deliberately keeps the selected character identifiers.</summary>
    public interface IRunnerGameSessionModel : IModel
    {
        /// <summary>Selected prefab Resources path or stable project asset id.</summary>
        string SelectedPrefabId { get; }
        /// <summary>Optional stable PlayerConfig id or Resources path.</summary>
        string SelectedConfigId { get; }
        RunnerSessionState State { get; }
        float RunDistance { get; }
        float RunStartZ { get; }
        bool ResultNameSubmitted { get; }
        void EnterCharacterSelection();
        bool SelectCharacter(string prefabId, string configId = null);
        bool StartRun(float playerStartZ);
        bool RetryRun(float playerStartZ);
        bool PauseRun();
        bool ResumeRun();
        float UpdateRunDistance(float playerZ);
        void EndRun(float playerZ);
        bool MarkResultNameSubmitted();
        bool ReturnToMainMenu();
    }

    public sealed class RunnerGameSessionModel : AbstractModel, IRunnerGameSessionModel
    {
        public string SelectedPrefabId { get; private set; }
        public string SelectedConfigId { get; private set; }
        public RunnerSessionState State { get; private set; } = RunnerSessionState.MainMenu;
        public float RunDistance { get; private set; }
        public float RunStartZ { get; private set; }
        public bool ResultNameSubmitted { get; private set; }

        protected override void OnInit()
        {
            State = RunnerSessionState.MainMenu;
            RunDistance = 0f;
            ResultNameSubmitted = false;
        }

        public void EnterCharacterSelection()
        {
            if (State == RunnerSessionState.MainMenu)
                State = RunnerSessionState.CharacterSelection;
        }

        public bool SelectCharacter(string prefabId, string configId = null)
        {
            if (State != RunnerSessionState.CharacterSelection || string.IsNullOrWhiteSpace(prefabId))
                return false;
            SelectedPrefabId = prefabId.Trim();
            SelectedConfigId = string.IsNullOrWhiteSpace(configId) ? null : configId.Trim();
            return true;
        }

        public bool StartRun(float playerStartZ)
        {
            if (State != RunnerSessionState.CharacterSelection || string.IsNullOrWhiteSpace(SelectedPrefabId))
                return false;
            BeginRun(playerStartZ);
            return true;
        }

        public bool RetryRun(float playerStartZ)
        {
            if (State != RunnerSessionState.Result || string.IsNullOrWhiteSpace(SelectedPrefabId))
                return false;
            BeginRun(playerStartZ);
            return true;
        }

        void BeginRun(float playerStartZ)
        {
            RunStartZ = playerStartZ;
            RunDistance = 0f;
            ResultNameSubmitted = false;
            State = RunnerSessionState.Running;
        }

        public bool PauseRun()
        {
            if (State != RunnerSessionState.Running) return false;
            State = RunnerSessionState.Paused;
            return true;
        }

        public bool ResumeRun()
        {
            if (State != RunnerSessionState.Paused) return false;
            State = RunnerSessionState.Running;
            return true;
        }

        public float UpdateRunDistance(float playerZ)
        {
            if (State != RunnerSessionState.Running && State != RunnerSessionState.Paused && State != RunnerSessionState.Result)
                return RunDistance;
            RunDistance = Mathf.Max(RunDistance, Mathf.Max(0f, playerZ - RunStartZ));
            return RunDistance;
        }

        public void EndRun(float playerZ)
        {
            if (State != RunnerSessionState.Running && State != RunnerSessionState.Paused) return;
            UpdateRunDistance(playerZ);
            State = RunnerSessionState.Result;
        }

        public bool MarkResultNameSubmitted()
        {
            if (State != RunnerSessionState.Result || ResultNameSubmitted) return false;
            ResultNameSubmitted = true;
            return true;
        }

        public bool ReturnToMainMenu()
        {
            if (State == RunnerSessionState.Running || State == RunnerSessionState.Paused) return false;
            State = RunnerSessionState.MainMenu;
            RunDistance = 0f;
            RunStartZ = 0f;
            ResultNameSubmitted = false;
            // Keep the selected character; changing it requires entering selection again.
            return true;
        }
    }
}
