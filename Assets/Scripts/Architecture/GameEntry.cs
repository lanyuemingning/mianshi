using UnityEngine;
using QFramework;

/// <summary>游戏入口：初始化架构，不再强制修改主菜单状态。</summary>
public class GameEntry : MonoBehaviour
{
    private void Awake()
    {
        GameArchitecture.Interface.ToString();
    }
}
