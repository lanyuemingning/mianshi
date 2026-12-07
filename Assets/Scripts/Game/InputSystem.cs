using UnityEngine;
using QFramework;

/// <summary>集中处理键盘输入。跳跃按下状态由角色控制器消费，避免脚本执行顺序导致丢帧。</summary>
public class InputSystem : ISystem
{
    private IArchitecture _architecture;
    public IArchitecture GetArchitecture() => _architecture;
    public void SetArchitecture(IArchitecture value) => _architecture = value;
    public bool Initialized { get; set; }

    private bool _jumpPressed;

    public bool JumpHeld { get; private set; }
    public float JumpHoldTime { get; private set; }

    public void Init() { Initialized = true; _jumpPressed = false; JumpHeld = false; JumpHoldTime = 0f; }
    public void Deinit() { Initialized = false; }

    public void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) _jumpPressed = true;

        JumpHeld = Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0);
        JumpHoldTime = JumpHeld ? JumpHoldTime + Time.deltaTime : 0f;

        if (Input.GetKeyDown(KeyCode.Alpha1)) ChangeColor(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) ChangeColor(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) ChangeColor(2);
    }

    /// <summary>取走一次跳跃按下事件，多次调用只有第一次返回 true。</summary>
    public bool ConsumeJump()
    {
        if (!_jumpPressed) return false;
        _jumpPressed = false;
        return true;
    }

    public bool IsJumpHeld() => JumpHeld;
    public float GetJumpHoldTime() => JumpHoldTime;

    private void ChangeColor(int index)
    {
        var model = _architecture.GetModel<PlayerModel>();
        if (model == null) return;
        model.ColorIndex = Mathf.Clamp(index, 0, ColorData.AllColors.Length - 1);
        model.Color = ColorData.AllColors[model.ColorIndex];
    }
}
