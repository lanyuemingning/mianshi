using UnityEngine;
using QFramework;

/// <summary>把场景对象接到 QFramework 架构：先更新输入与状态，再驱动相机。</summary>
[DefaultExecutionOrder(-100)]
public class GameLoop : MonoBehaviour
{
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private PlayerController player;
    [SerializeField] private bool snapCameraOnStart = true;

    private void Awake()
    {
        if (gameplayCamera == null) gameplayCamera = Camera.main;
        if (player == null) player = FindObjectOfType<PlayerController>();

        var cameraSystem = GameArchitecture.Interface.GetSystem<CameraSystem>();
        cameraSystem.Target = player != null ? player.transform : null;
        if (snapCameraOnStart) cameraSystem.SnapToTarget(gameplayCamera);
    }

    private void Update()
    {
        var architecture = GameArchitecture.Interface;
        architecture.GetSystem<InputSystem>().Update();
        architecture.GetSystem<GameStateSystem>().Update();
        architecture.GetSystem<CameraSystem>().Follow(gameplayCamera);
    }
}
