# 架構設計：Elsa StateMachine PRD v3.0

> 最後更新：2026-01-22 | 版本：3.0 | 測試通過：82/82

## 1. 概述

本專案將 Elsa 3.0 工作流引擎整合至由 VB.NET 控制台應用程式託管的解決方案中。PRD v3.0 新增了 **動態工作流工廠**、**SEMI 標準轉換驗證** 和 **EPT 效能追蹤** 功能。

### 1.1 核心特性

| 特性 | 描述 | 狀態 |
|------|------|------|
| Dynamic Workflow Factory | 從 JSON 定義動態建立工作流 | ✅ 完成 |
| SEMI E9 State Validation | 設備狀態轉換驗證 | ✅ 完成 |
| Multi-tier Event Router | CEID-based 事件分層路由 | ✅ 完成 |
| JSON Schema Validation | 工作流定義驗證 | ✅ 完成 |
| EPT Metrics Calculator | OEE/可用性/吞吐量計算 | ✅ 完成 |

## 2. 解決方案結構

```
ElsaStateMachine.sln
├── ElsaStateMachine.Core/           # 核心邏輯 (C#)
│   ├── Interfaces/                  # 介面定義
│   │   ├── IActivityBuilder.cs      # 動態活動建立
│   │   ├── IDynamicWorkflowFactory.cs
│   │   ├── IEquipmentStateValidator.cs  # E9 轉換驗證
│   │   ├── IStateAuditLogger.cs     # 審計日誌
│   │   ├── IEventRouter.cs          # 事件路由
│   │   ├── IWorkflowSchemaValidator.cs
│   │   ├── IEptMetricsCalculator.cs # EPT 計算
│   │   └── ...
│   ├── Services/                    # 服務實作
│   │   ├── DynamicWorkflowFactory.cs
│   │   ├── EquipmentStateValidator.cs
│   │   ├── StateAuditLogger.cs
│   │   ├── EventRouter.cs
│   │   ├── WorkflowSchemaValidator.cs
│   │   ├── EptMetricsCalculator.cs
│   │   └── ...
│   └── Models/
│       └── Schema/                  # JSON Schema 模型
│           └── WorkflowDefinitionSchema.cs
├── ElsaStateMachine.Workflows/      # Elsa 工作流 (C#)
│   ├── Activities/
│   │   ├── WaitGemEvent.cs
│   │   └── UpdateSemiState.cs       # 增強版 (含驗證和審計)
│   ├── Services/
│   │   ├── ActivityRegistry.cs      # 活動類型登錄
│   │   └── ElsaSignalPublisher.cs
│   └── Workflows/
│       ├── FoupWorkflow.cs
│       ├── LotWorkflow.cs
│       └── WaferWorkflow.cs
├── ElsaStateMachine.Host/           # VB.NET 主機
│   ├── configs/                     # JSON 工作流配置
│   │   ├── Foup_Workflow.json       # E87 Material
│   │   └── Equipment_StateMachine.json  # E9 Equipment
│   ├── Program.vb
│   └── MockDriver.vb
└── ElsaStateMachine.Tests/          # 單元測試 (82 tests)
    ├── DynamicWorkflowFactoryTests.cs
    ├── EquipmentStateValidatorTests.cs
    ├── EventRouterTests.cs
    ├── WorkflowSchemaValidatorTests.cs
    └── EptMetricsCalculatorTests.cs
```

## 3. 模組架構圖

```mermaid
graph TB
    subgraph Host["ElsaStateMachine.Host (VB.NET)"]
        Program["Program.vb"]
        MockDriver["MockDriver"]
        Configs["configs/*.json"]
    end
    
    subgraph Workflows["ElsaStateMachine.Workflows (C#)"]
        Activities["Activities"]
        Registry["ActivityRegistry"]
        Publisher["ElsaSignalPublisher"]
        WF["Workflows"]
    end
    
    subgraph Core["ElsaStateMachine.Core (C#)"]
        Factory["DynamicWorkflowFactory"]
        Validator["EquipmentStateValidator"]
        Router["EventRouter"]
        Schema["WorkflowSchemaValidator"]
        EPT["EptMetricsCalculator"]
        AuditLog["StateAuditLogger"]
    end
    
    Program --> Factory
    Configs --> Factory
    Factory --> Registry
    Factory --> Schema
    
    MockDriver --> Router
    Router --> Publisher
    Publisher --> Activities
    
    Activities --> Validator
    Activities --> AuditLog
    AuditLog --> EPT
```

## 4. Multi-tier Event Router (CEID 路由)

```mermaid
graph LR
    subgraph CEIDs["CEID Ranges"]
        E1["1-999"]
        E2["1000-1999"]
        E3["2000-2999"]
        E4["3000-3999"]
    end
    
    subgraph Layers["Workflow Layers"]
        L1["Equipment (E9)"]
        L2["Material (E87)"]
        L3["Processing (E40)"]
        L4["Wafer"]
    end
    
    E1 --> L1
    E2 --> L2
    E3 --> L3
    E4 --> L4
```

### 4.1 CEID 對應表

| CEID 範圍 | 層級 | 工作流 | SEMI 標準 | 關聯鍵 |
|-----------|------|--------|-----------|--------|
| 1-999 | Equipment | EquipmentStateMachine | E9 | - |
| 1000-1999 | Material | FoupWorkflow | E87 | CarrierID |
| 2000-2999 | Processing | LotWorkflow | E40 | LotID |
| 3000-3999 | Wafer | WaferWorkflow | - | WaferID |

## 5. SEMI E9 Equipment State Model

```mermaid
stateDiagram-v2
    [*] --> OFFLINE
    OFFLINE --> ATTEMPT_ONLINE: Init
    ATTEMPT_ONLINE --> IDLE: Success
    ATTEMPT_ONLINE --> OFFLINE: Fail
    IDLE --> EXECUTING: JobStart
    IDLE --> ALARM: AlarmSet
    IDLE --> OFFLINE: Shutdown
    EXECUTING --> IDLE: JobComplete
    EXECUTING --> ALARM: AlarmSet
    ALARM --> IDLE: AlarmClear
```

## 6. EPT (Equipment Performance Tracking)

### 6.1 OEE 計算公式

```
OEE = Availability × Performance × Quality

Availability = Uptime / (Uptime + Downtime)
             = (IDLE + EXECUTING) / Total Time

Performance = Actual Throughput / Theoretical Throughput
            = WafersPerHour / TheoreticalMax

Quality = Good Wafers / Total Wafers
```

### 6.2 狀態顏色對照

| 狀態 | 顏色 | HEX |
|------|------|-----|
| IDLE | 🟢 綠色 | #4CAF50 |
| EXECUTING | 🔵 藍色 | #2196F3 |
| ALARM | 🔴 紅色 | #F44336 |
| OFFLINE | ⚪ 灰色 | #9E9E9E |

## 7. JSON Workflow Schema

### 7.1 基本結構

```json
{
  "WorkflowId": "FoupWorkflow",
  "Type": "PerInstance",
  "SEMI_Standard": "E87",
  "CorrelationKey": "CarrierID",
  "Nodes": [
    {
      "Id": "StartNode",
      "Type": "WriteLine",
      "Props": { "Text": "Workflow Started" }
    }
  ],
  "Edges": [
    { "From": "StartNode", "To": "NextNode" }
  ]
}
```

### 7.2 支援的活動類型

| 類型 | 描述 | 屬性 |
|------|------|------|
| `WriteLine` | 輸出文字 | Text |
| `UpdateSemiState` | 更新狀態 (含驗證) | EntityType, EntityId, State |
| `WaitGemEvent` | 等待 GEM 信號 | Signal, CorrelationId |
| `DispatchWorkflow` | 派發子工作流 | WorkflowDefinitionId, Input |
| `Sequence` | 活動序列容器 | Activities |
| `Inline` | 內嵌程式碼 | - |

## 8. 關鍵設計決策

1. **動態工廠模式**: JSON 配置取代硬編碼，提升彈性
2. **狀態轉換驗證**: 防止非法狀態轉換，符合 SEMI 標準
3. **審計日誌**: 所有轉換記錄供分析和合規
4. **EPT 整合**: 即時 OEE 計算和狀態追蹤
5. **Schema 驗證**: 啟動時驗證 JSON 結構，早期錯誤檢測

## 9. 相關文件

- [implementation_checklist.md](implementation_checklist.md) - 實作進度
- [task_checklist.md](task_checklist.md) - 任務清單
- [SEMI_E9_Integration_Analysis.md](SEMI_E9_Integration_Analysis.md) - E9 整合分析
- [SEMI_EPT_Integration_Analysis.md](SEMI_EPT_Integration_Analysis.md) - EPT 整合分析
