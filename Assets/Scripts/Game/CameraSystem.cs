using UnityEngine;
using QFramework;

/// <summary>侧后方跟随相机的纯数据系统。</summary>
public class CameraSystem : ISystem
{
    private IArchitecture _architecture;
    public IArchitecture GetArchitecture() => _architecture;
    public void SetArchitecture(IArchitecture value) => _architecture = value;

    public Vector3 Offset { get; set; } = new Vector3(0f, 3.2f, -7.5f);
    public float FollowSpeed { get; set; } = 6f;
    public Transform Target { get; set; }
    public bool Initialized { get; set; }

    public void Init() { Initialized = true; }
    public void Deinit() { Target = null; Initialized = false; }
    public void Update() { }

    public void Follow(Camera camera)
    {
        if (camera == null || Target == null) return;
        var wanted = Target.position + Offset;
        camera.transform.position = Vector3.Lerp(camera.transform.position, wanted, FollowSpeed * Time.unscaledDeltaTime);
        camera.transform.LookAt(Target.position + Vector3.up * 1.1f);
    }
}
