using Stateless;

namespace ElsaStateMachine.Core.StateMachines.Base;

/// <summary>
/// 通用狀態機基類，提供日誌記錄與基本狀態管理
/// </summary>
/// <typeparam name="TState">狀態 Enum</typeparam>
/// <typeparam name="TTrigger">觸發 Enum</typeparam>
public abstract class SemiStateMachineBase<TState, TTrigger>
{
    protected readonly StateMachine<TState, TTrigger> _machine;

    public TState CurrentState => _machine.State;

    protected SemiStateMachineBase(TState initialState)
    {
        _machine = new StateMachine<TState, TTrigger>(initialState);
        ConfigureStateMachine();
    }

    /// <summary>
    /// 在此方法中配置狀態轉換規則
    /// </summary>
    protected abstract void ConfigureStateMachine();

    /// <summary>
    /// 觸發狀態轉換
    /// </summary>
    public void Fire(TTrigger trigger)
    {
        _machine.Fire(trigger);
    }
    
    /// <summary>
    /// 檢查是否允許觸發
    /// </summary>
    public bool CanFire(TTrigger trigger)
    {
        return _machine.CanFire(trigger);
    }

    /// <summary>
    /// 匯出 DOT 格式圖表 (用於除錯/文檔)
    /// </summary>
    public string ToDotGraph()
    {
        return Stateless.Graph.UmlDotGraph.Format(_machine.GetInfo());
    }
}
