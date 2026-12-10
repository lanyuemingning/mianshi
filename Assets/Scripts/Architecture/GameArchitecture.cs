using QFramework;

namespace SixSquare
{
    /// <summary>
    /// 架构唯一入口：所有 Model / System / Utility 都只在这里注册。
    /// 其它层通过 GameArchitecture.Interface 取用，禁止自己 new，也禁止跨层直接持有引用。
    ///
    /// QF 分层规则（上层可以直接调下层，下层不能反过来）：
    ///   Controller（表现层，MonoBehaviour）
    ///       可以：GetSystem / GetModel / GetUtility、SendCommand、RegisterEvent
    ///   System（系统层：跨多个 Controller 共享的逻辑，如计时、状态机、关卡流程）
    ///       可以：GetModel / GetUtility / GetSystem、RegisterEvent、SendEvent
    ///   Model（数据层：只放数据与增删查改，状态变更通知用 Event / BindableProperty）
    ///       可以：GetUtility、SendEvent
    ///   Utility（工具层：存储、网络、音频等基础设施封装，最底层）
    ///       不依赖任何东西，也不允许反过来 Get 上层
    ///   Command（无状态的操作对象，所有“改状态”的行为都走它）
    ///       可以：GetSystem / GetModel / GetUtility、SendEvent、SendCommand
    /// </summary>
    public class GameArchitecture : Architecture<GameArchitecture>
    {
        protected override void Init()
        {
            // ---------------- Utility 工具层（最底层，先注册便于阅读） ----------------
            // RegisterUtility<IStorageUtility>(new StorageUtility());
            // RegisterUtility<IAudioUtility>(new AudioUtility());
            RegisterUtility<IRunnerScoreboardUtility>(new RunnerScoreboardUtility());

            // ---------------- Model 数据层 ----------------
            RegisterModel<IPlayerModel>(new PlayerModel());
            RegisterModel<IRunnerGameSessionModel>(new RunnerGameSessionModel());
            // RegisterModel<ILevelModel>(new LevelModel());

            // ---------------- System 系统层 ----------------
            RegisterSystem<IPlayerSystem>(new PlayerSystem());
            RegisterSystem<IRunnerGameSessionSystem>(new RunnerGameSessionSystem());
            // RegisterSystem<IInputSystem>(new InputSystem());

            // 注意：这里的注册顺序不影响初始化顺序。
            // QF 会先执行完整个 Init()，再统一调用各 Model / System 的 OnInit()。
        }
    }
}
