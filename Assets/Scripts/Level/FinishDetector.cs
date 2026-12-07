using UnityEngine;

/// <summary>终点平台标记：到达即通知玩家模型，状态切换由 GameStateSystem 统一处理。</summary>
public class FinishDetector : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        var model = GameArchitecture.Interface.GetModel<PlayerModel>();
        if (model != null) model.MarkFinished();
    }
}
