using UnityEngine;
using QFramework;

/// <summary>
/// 事件系统工具 - QFramework 事件系统包装
/// </summary>
public class EventSystemUtility : IUtility
{
    public void RegisterGlobalEvent<T>(System.Action<T> listener)
    {
        QFramework.TypeEventSystem.Global.Register(listener);
    }
    
    public void UnregisterGlobalEvent<T>(System.Action<T> listener)
    {
        QFramework.TypeEventSystem.Global.UnRegister(listener);
    }
    
    public void SendGlobalEvent<T>(T e)
    {
        QFramework.TypeEventSystem.Global.Send(e);
    }
    
    public void SendGlobalEvent<T>() where T : new()
    {
        QFramework.TypeEventSystem.Global.Send<T>();
    }
}
