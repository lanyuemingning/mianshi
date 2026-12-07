using UnityEngine;
using QFramework;

/// <summary>集中处理键盘输入。角色控制器读取本系统的瞬时状态。</summary>
public class InputSystem : ISystem
{
    private IArchitecture _architecture;
    public IArchitecture GetArchitecture() => _architecture;
    public void SetArchitecture(IArchitecture value) => _architecture = value;
    public bool Initialized { get; set; }
    public bool JumpPressed { get; private set; }
    public bool JumpHeld { get; private set; }
    public float JumpHoldTime { get; private set; }

    public void Init() { Initialized = true; }
    public void Deinit() { Initialized = false; }

    public void Update()
    {
        JumpPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
        JumpHeld = Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0);
        if (JumpHeld) JumpHoldTime += Time.deltaTime; else JumpHoldTime = 0f;
        if (Input.GetKeyDown(KeyCode.Alpha1)) ChangeColor(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) ChangeColor(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) ChangeColor(2);
    }

    public bool IsJumpPressed() => JumpPressed;
    public bool IsLongJumpPressed() => JumpHeld && JumpHoldTime > 0.22f;
    public float GetJumpHoldTime() => JumpHoldTime;
    public void ResetJump() { JumpPressed = false; }

    private void ChangeColor(int index)
    {
        var model = _architecture.GetModel<PlayerModel>();
        model.ColorIndex = index;
        model.Color = ColorData.AllColors[index];
    }
}
