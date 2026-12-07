using UnityEngine;
using QFramework;

/// <summary>将场景对象连接到 QFramework 架构。</summary>
public class GameLoop : MonoBehaviour
{
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private PlayerController player;
    private void Awake()
    {
        if (gameplayCamera == null) gameplayCamera = Camera.main;
        if (player == null) player = FindObjectOfType<PlayerController>();
        var cameraSystem = GameArchitecture.Interface.GetSystem<CameraSystem>();
        cameraSystem.Target = player != null ? player.transform : null;
    }
    private void Update()
    {
        var architecture = GameArchitecture.Interface;
        architecture.GetSystem<InputSystem>().Update();
        architecture.GetSystem<GameStateSystem>().Update();
        if (gameplayCamera != null) architecture.GetSystem<CameraSystem>().Follow(gameplayCamera);
    }
}
