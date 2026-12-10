using QFramework;

namespace SixSquare
{
    public interface IRunnerGameSessionSystem : ISystem
    {
        IRunnerGameSessionModel Session { get; }
        IRunnerScoreboardUtility Scoreboard { get; }
        void EnterCharacterSelection();
        bool SelectCharacter(string prefabId, string configId = null);
        bool StartRun(float playerStartZ);
        bool RetryRun(float playerStartZ);
        bool PauseRun();
        bool ResumeRun();
        float UpdateRunDistance(float playerZ);
        void EndRun(float playerZ);
        bool ReturnToMainMenu();
        bool SubmitResultName(string playerName);
    }

    public sealed class RunnerGameSessionSystem : AbstractSystem, IRunnerGameSessionSystem
    {
        public IRunnerGameSessionModel Session { get; private set; }
        public IRunnerScoreboardUtility Scoreboard { get; private set; }

        protected override void OnInit()
        {
            Session = this.GetModel<IRunnerGameSessionModel>();
            Scoreboard = this.GetUtility<IRunnerScoreboardUtility>();
        }

        public void EnterCharacterSelection() => Session.EnterCharacterSelection();
        public bool SelectCharacter(string prefabId, string configId = null) => Session.SelectCharacter(prefabId, configId);
        public bool StartRun(float playerStartZ) => Session.StartRun(playerStartZ);
        public bool RetryRun(float playerStartZ) => Session.RetryRun(playerStartZ);
        public bool PauseRun() => Session.PauseRun();
        public bool ResumeRun() => Session.ResumeRun();
        public float UpdateRunDistance(float playerZ) => Session.UpdateRunDistance(playerZ);
        public void EndRun(float playerZ) => Session.EndRun(playerZ);
        public bool ReturnToMainMenu() => Session.ReturnToMainMenu();

        /// <summary>Called only after the result UI has collected a name for this run.</summary>
        public bool SubmitResultName(string playerName)
        {
            if (Session.State != RunnerSessionState.Result || Session.ResultNameSubmitted ||
                string.IsNullOrWhiteSpace(playerName)) return false;
            if (!Scoreboard.Submit(playerName, Session.RunDistance)) return false;
            return Session.MarkResultNameSubmitted();
        }
    }
}
