using QFramework;

/// <summary>集中注册项目内使用的 QFramework 系统与模型。</summary>
public class GameArchitecture : Architecture<GameArchitecture>
{
    protected override void Init()
    {
        RegisterSystem(new InputSystem());
        RegisterSystem(new GameStateSystem());
        RegisterSystem(new CameraSystem());
        RegisterModel(new PlayerModel());
        RegisterModel(new LevelModel());
        RegisterUtility(new EventSystemUtility());
    }
}
