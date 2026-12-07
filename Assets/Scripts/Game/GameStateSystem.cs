using UnityEngine;
using QFramework;

/// <summary>游戏状态机；UI 通过 GameUIController 读取当前状态。</summary>
public class GameStateSystem : ISystem
{
    public enum GameState { Menu, Playing, Paused, GameOver, GameWin }
    private IArchitecture _architecture;
    private GameState _currentState = GameState.Menu;
    public IArchitecture GetArchitecture() => _architecture;
    public void SetArchitecture(IArchitecture value) => _architecture = value;
    public bool Initialized { get; set; }
    public GameState CurrentState => _currentState;
    public void Init() { Initialized = true; }
    public void Deinit() { Initialized = false; }
    public void Update()
    {
        var player = _architecture.GetModel<PlayerModel>();
        if (_currentState == GameState.Playing && player != null)
        {
            if (player.IsDead) SetState(GameState.GameOver);
            else if (player.HasFinished) SetState(GameState.GameWin);
        }
    }
    public void SetState(GameState state)
    {
        _currentState = state;
        Time.timeScale = state == GameState.Playing || state == GameState.Menu ? 1f : Time.timeScale;
    }
    public void ToPlaying() { _architecture.GetModel<PlayerModel>().Reset(); SetState(GameState.Playing); }
    public void ToPaused() { SetState(GameState.Paused); }
    public void ToGameOver() { SetState(GameState.GameOver); }
    public void ToGameWin() { SetState(GameState.GameWin); }
}
