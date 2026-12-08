using UnityEngine;
using QFramework;

/// <summary>斜后方跟随相机。所有朝向计算都先校验方向，避免零长度方向触发引擎断言。</summary>
public class CameraSystem : ISystem
{
    private IArchitecture _architecture;
    public IArchitecture GetArchitecture() => _architecture;
    public void SetArchitecture(IArchitecture value) => _architecture = value;

    /// <summary>相对角色的偏移：左后方偏高，形成侧后方视角。</summary>
    public Vector3 Offset { get; set; } = new Vector3(-2.5f, 2.2f, -3.5f);
    public float FollowSpeed { get; set; } = 10f;
    public float LookHeight { get; set; } = 1.1f;
    public Transform Target { get; set; }
    public bool Initialized { get; set; }

    private bool _warned;

    public void Init() { Initialized = true; }
    public void Deinit() { Target = null; Initialized = false; _warned = false; }
    public void Update() { }

    public void Follow(Camera camera)
    {
        if (camera == null || Target == null) return;

        Vector3 targetPosition = Target.position;
        if (!IsFinite(targetPosition)) return;

        Vector3 wanted = targetPosition + Offset;
        float t = 1f - Mathf.Exp(-Mathf.Max(0.01f, FollowSpeed) * Mathf.Max(0f, Time.unscaledDeltaTime));
        Vector3 next = Vector3.Lerp(camera.transform.position, wanted, Mathf.Clamp01(t));
        if (!IsFinite(next)) return;
        camera.transform.position = next;

        Vector3 lookPoint = targetPosition + Vector3.up * LookHeight;
        Vector3 direction = lookPoint - next;
        if (direction.sqrMagnitude < 0.0001f)
        {
            if (!_warned)
            {
                _warned = true;
                Debug.LogWarning("[CameraSystem] 相机与观察点重合，已跳过本帧朝向计算。");
            }
            return;
        }

        camera.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    public void SnapToTarget(Camera camera)
    {
        if (camera == null || Target == null) return;
        if (!IsFinite(Target.position)) return;
        camera.transform.position = Target.position + Offset;
        Vector3 direction = (Target.position + Vector3.up * LookHeight) - camera.transform.position;
        if (direction.sqrMagnitude < 0.0001f) return;
        camera.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    private static bool IsFinite(Vector3 v)
    {
        return !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z)
                 || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
    }
}
