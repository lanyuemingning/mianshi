using UnityEngine;

/// <summary>
/// 终点检测器 - 检测玩家是否到达终点
/// </summary>
public class FinishDetector : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            var playerModel = GameArchitecture.Interface.GetModel<PlayerModel>();
            if (playerModel != null)
            {
                playerModel.MarkFinished();
            }
            
            var gameState = GameArchitecture.Interface.GetSystem<GameStateSystem>();
            gameState?.ToGameWin();
        }
    }
}
