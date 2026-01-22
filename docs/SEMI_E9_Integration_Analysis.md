# SEMI E9 整合分析：機台狀態管理與 Dynamic Flowchart

## 1. 目前系統的 SEMI 標準覆蓋範圍

| SEMI 標準 | 涵蓋層級 | 目前狀態 | 關鍵活動 |
|:---|:---|:---|:---|
| **E87** | Carrier/Foup | ✅ 已實作 | `FoupWorkflow`: ReadyToLoad → InService → ReadyToUnload |
| **E40** | Lot/Wafer | ✅ 已實作 | `LotWorkflow`: Queued → Processing → Completed |
| **E9** | Equipment | ⚠️ **部分支援** | `UpdateSemiState` 可更新狀態，但無完整 E9 狀態機 |
| **E30** | GEM 通訊 | ✅ 已實作 | `S6F11Decoder`, `GemSignal` |

### 關鍵發現
目前的 `UpdateSemiState` 活動只是一個通用的「狀態記錄器」，並未強制執行 **SEMI E9** 定義的合法狀態轉換規則。

## 2. SEMI E9 標準概述

### 2.1 Equipment States (設備狀態)
SEMI E9 定義了設備的 5 個主要狀態及其轉換規則：

```mermaid
stateDiagram-v2
    [*] --> EQUIPMENT_OFFLINE
    EQUIPMENT_OFFLINE --> ATTEMPT_ONLINE: Initialize
    ATTEMPT_ONLINE --> EQUIPMENT_ONLINE: Success
    ATTEMPT_ONLINE --> EQUIPMENT_OFFLINE: Fail
    
    EQUIPMENT_ONLINE --> IDLE: Ready
    IDLE --> EXECUTING: Start Job
    EXECUTING --> IDLE: Job Complete
    
    IDLE --> ALARM: Error Detected
    EXECUTING --> ALARM: Error During Execution
    ALARM --> IDLE: Clear Alarm
    
    IDLE --> EQUIPMENT_OFFLINE: Shutdown
```

### 2.2 Processing States (製程狀態)
E9 還定義了 Processing State Model (PSM)：
- **SETUP**: 正在設定製程參數
- **READY**: 準備好接收 Substrate
- **EXECUTING**: 正在處理 Substrate
- **PAUSE**: 暫停中
- **COMPLETE**: 處理完成

## 3. 當前架構中的 E9 支援缺口

### 3.1 問題 1: 無狀態轉換驗證
**現況**：
```csharp
// 目前的 UpdateSemiState 可以寫入任意狀態，無驗證
new UpdateSemiState 
{ 
    EntityType = new("Equipment"),
    State = new("SomeInvalidState")  // ❌ 無法阻止非法轉換
}
```

**問題**：
- 可能從 `OFFLINE` 直接跳到 `EXECUTING`（違反 E9）
- 無法記錄狀態轉換歷史
- 缺乏狀態轉換的審計軌跡

### 3.2 問題 2: Event 與 State 未綁定
**E9 要求**：特定 Event 應觸發特定的狀態轉換。

例如：
- `EquipmentOfflineEvent` → 必須轉為 `OFFLINE`
- `AlarmSetEvent` → 必須轉為 `ALARM`

**目前狀況**：Event (Signal) 與 State 的關聯是隱含在 Workflow 邏輯中，未明確定義。

## 4. Dynamic Flowchart 如何支援 E9

### 4.1 架構擴展：雙層狀態機模型

```
┌─────────────────────────────────────────┐
│   Equipment State Machine (E9)          │  ← Global, Singleton
│   - OFFLINE / IDLE / EXECUTING / ALARM  │
└─────────────────┬───────────────────────┘
                  │ Controls
                  ↓
┌─────────────────────────────────────────┐
│   Material State Machines               │
│   ├─ FoupWorkflow (E87)                 │  ← Instance per Foup
│   ├─ LotWorkflow (E40)                  │  ← Instance per Lot
│   └─ WaferWorkflow                      │  ← Instance per Wafer
└─────────────────────────────────────────┘
```

### 4.2 JSON 配置擴展：設備級流程定義

#### 新增 `Equipment_StateMachine.json`
```json
{
  "Model": "Global_Equipment",
  "Type": "EquipmentStateMachine",
  "States": [
    {
      "Name": "OFFLINE",
      "OnEntry": [
        { "Type": "WriteLine", "Props": { "Text": "Equipment going offline" } },
        { "Type": "PublishEvent", "Props": { "CEID": 9001, "Name": "EquipmentOffline" } }
      ],
      "AllowedTransitions": ["ATTEMPT_ONLINE"]
    },
    {
      "Name": "IDLE",
      "OnEntry": [
        { "Type": "UpdateSemiState", "Props": { "EntityType": "Equipment", "State": "IDLE" } }
      ],
      "AllowedTransitions": ["EXECUTING", "ALARM", "OFFLINE"]
    },
    {
      "Name": "EXECUTING",
      "OnEntry": [
        { "Type": "UpdateSemiState", "Props": { "EntityType": "Equipment", "State": "EXECUTING" } }
      ],
      "AllowedTransitions": ["IDLE", "ALARM"]
    }
  ],
  "Transitions": [
    {
      "From": "IDLE",
      "To": "EXECUTING",
      "Trigger": { "Signal": "JOB_START" }
    },
    {
      "From": "EXECUTING",
      "To": "IDLE",
      "Trigger": { "Signal": "JOB_COMPLETE" }
    },
    {
      "From": "*",
      "To": "ALARM",
      "Trigger": { "Signal": "ALARM_SET" }
    }
  ]
}
```

### 4.3 實作：EquipmentStateMachine Activity

這需要一個新的 Composite Activity：

```csharp
public class EquipmentStateMachine : Activity
{
    public Input<string> CurrentState { get; set; }
    public Input<string> TargetState { get; set; }
    
    private readonly IEquipmentStateValidator _validator;
    
    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var current = CurrentState.Get(context);
        var target = TargetState.Get(context);
        
        // E9 狀態轉換驗證
        if (!_validator.IsTransitionAllowed(current, target))
        {
            throw new InvalidStateTransitionException(
                $"Cannot transition from {current} to {target} per SEMI E9"
            );
        }
        
        // 記錄審計軌跡
        await _auditService.LogStateTransition(
            entityType: "Equipment",
            from: current,
            to: target,
            timestamp: DateTime.UtcNow
        );
        
        // 發布 Equipment State 變更事件 (E30)
        await _gemPublisher.PublishEquipmentStateChange(target);
    }
}
```

## 5. 整合方案：三層狀態管理

### 層次 1: Equipment State (E9) - Singleton
- **生命週期**：與 Host 同步，永久運行
- **責任**：管理機台整體狀態 (OFFLINE/IDLE/EXECUTING/ALARM)
- **觸發**：由系統級事件驅動 (InitComplete, AlarmSet)

### 層次 2: Material State (E87) - Instance per Carrier
- **生命週期**：Foup 進入到離開
- **責任**：管理單一載具的狀態
- **觸發**：由 Equipment State 授權啟動

### 層次 3: Processing State (E40) - Instance per Lot/Wafer
- **生命週期**：Job 開始到結束
- **責任**：管理批次與晶圓處理
- **觸發**：由 Material State 派發

### 狀態聯動規則
```
IF Equipment.State != EXECUTING
THEN 不允許新的 LotWorkflow.Start()

IF Equipment.State == ALARM
THEN 所有 Running Workflows → Suspend
```

## 6. Dynamic Flowchart 中的 Event 處理策略

### 6.1 Event 分類與路由

| Event 類型 | CEID 範圍 | 路由目標 | 範例 |
|:---|:---|:---|:---|
| **Equipment Events** | 1-999 | EquipmentStateMachine | EquipmentOffline (1), AlarmSet (5) |
| **Material Events** | 1000-1999 | FoupWorkflow | LoadRequest (1001), Bind (1002) |
| **Processing Events** | 2000-2999 | LotWorkflow | JobStart (2001), JobComplete (2002) |
| **Wafer Events** | 3000-3999 | WaferWorkflow | WaferProcessed (3001) |

### 6.2 修正後的 gem_config.json
```json
{
  "Events": [
    {
      "CEID": 1,
      "SignalName": "EQUIPMENT_OFFLINE",
      "TargetWorkflow": "EquipmentStateMachine",
      "StateTransition": { "To": "OFFLINE" }
    },
    {
      "CEID": 5,
      "SignalName": "ALARM_SET",
      "TargetWorkflow": "EquipmentStateMachine",
      "StateTransition": { "To": "ALARM" },
      "BroadcastToAll": true  // ← 通知所有運行中的 Workflow 暫停
    },
    {
      "CEID": 1001,
      "SignalName": "LOAD_REQUEST",
      "TargetWorkflow": "FoupWorkflow",
      "CorrelationIdParameter": "CarrierID"
    }
  ]
}
```

## 7. 實作優先級建議

### Phase 1: 基礎 E9 支援 (必須)
- [ ] 實作 `EquipmentStateValidator` 驗證合法轉換
- [ ] 擴展 `UpdateSemiState` 加入轉換驗證
- [ ] 新增 Equipment State 審計日誌

### Phase 2: Dynamic E9 StateMachine (選配)
- [ ] 實作 `Equipment_StateMachine.json` 解析
- [ ] 建立 Equipment-level Singleton Workflow
- [ ] 實作 State Broadcast 機制 (ALARM → 暫停所有 Workflows)

### Phase 3: 完整 E9/E30 整合 (進階)
- [ ] 實作 Processing State Model (PSM)
- [ ] 自動發送 E30 Equipment State Change Event
- [ ] 與 SECS/GEM Host 同步狀態

## 8. 結論

**回答您的問題**：
> 這包含 SEMI E9 機台 event 處理以及 state machine 更新？

**目前的 PRD2 Dynamic Flowchart**：
- ✅ **部分涵蓋**：可以透過 `UpdateSemiState` 記錄 E9 狀態
- ⚠️ **未強制執行**：無 E9 合法轉換驗證
- ❌ **缺失層級**：無 Equipment-level Singleton StateMachine

**建議**：
在 Dynamic Flowchart 架構中，應同時支援：
1. **Equipment StateMachine** (E9) - 管理機台整體狀態
2. **Material StateMachines** (E87/E40) - 管理載具與批次狀態

這可以透過分層設計實現，且不會破壞現有 Dynamic Flowchart 的核心價值。

---

**下一步行動建議**：
若您認同此分析，我可以：
1. 擴展 PRD2，加入 E9 Equipment StateMachine 規範
2. 設計 `EquipmentStateValidator` 介面
3. 更新 JSON Schema 以支援 Equipment-level 配置
