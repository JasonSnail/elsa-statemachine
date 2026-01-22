# PRD v2.0 分析：Dynamic Flowchart 必要性與設計評估

## 1. 執行摘要

PRD v2.0 提出了「Flow as Configuration」範式，從現有的 Code-First DSL 轉向 Data-Driven 模型，即透過 JSON 定義工作流結構並在運行時動態建構。本分析從**必要性**、**可行性**、**架構影響**三個維度評估此演進方向。

## 2. 必要性分析 (Necessity)

### 2.1 現有架構的限制

| 現況問題 | 影響範圍 | 嚴重程度 |
|:---|:---|:---|
| **流程變更需重新編譯** | 每次調整 E87/E40 邏輯都需要重新部署 DLL | **高** |
| **跨機型支援困難** | Etcher, Scanner, CVD 各有不同流程，目前需維護多份代碼 | **中** |
| **現場工程師無法調整** | 需專業開發人員介入，無法快速應對製程調整 | **高** |
| **版本管理複雜** | 流程邏輯與系統邏輯耦合在同一編譯單元 | **中** |

### 2.2 Dynamic Flowchart 的價值主張

#### Core Value 1: 彈性與速度
**場景**：客戶要求在 `FoupClamped` 狀態後增加「壓力檢測」步驟。
- **現況作法**：修改 `FoupWorkflow.cs` → Rebuild → Redeploy → 停機更新。
- **Dynamic 作法**：修改 `Model_Config.json` → Restart Host (或 Hot-reload) → 立即生效。

**經濟價值**：減少停機時間 (Downtime) 從 30 分鐘降至 5 分鍾。

#### Core Value 2: 跨機型統一
**現況問題**：不同機型可能有細微差異：
- Etcher 需要 Vacuum Check。
- Scanner 需要 Alignment。

**Dynamic 架構**：
```
/configs
  /Etcher_X1.json  (含 Vacuum 節點)
  /Scanner_Y2.json (含 Alignment 節點)
```
Host 啟動時根據機型載入對應 JSON，單一二進制檔案支援多機型。

#### Core Value 3: 業務邏輯與系統邏輯分離
| 邏輯類型 | 變更頻率 | 管理者 | 目前存放位置 | Dynamic 後 |
|:---|:---|:---|:---|:---|
| **系統邏輯** (Signal Publisher, Decoder) | 低 (每季度) | 開發團隊 | C# DLL | C# DLL |
| **業務邏輯** (State Transitions) | 高 (每週) | IE/製程工程師 | C# DLL | JSON Config |

**結論**：將高頻變更的業務邏輯從低頻變更的系統邏輯中解耦是合理的。

## 3. 技術可行性分析 (Feasibility)

### 3.1 Elsa 3.x 支援度

Elsa 3 提供以下機制來實作 Dynamic Factory：

#### 機制 1: `IWorkflow` 建構
可以在 `Build` 方法中動態組裝 Activity Tree：
```csharp
public class DynamicWorkflow : WorkflowBase
{
    protected override void Build(IWorkflowBuilder builder)
    {
        var config = LoadJson("Model_Config.json");
        var flowchart = new Flowchart();
        
        foreach (var node in config.Nodes)
        {
            var activity = _activityFactory.Create(node.Type, node.Props);
            flowchart.Activities.Add(activity);
        }
        
        foreach (var edge in config.Edges)
        {
            flowchart.Connections.Add(new Connection(
                FindNode(edge.From), 
                FindNode(edge.To)
            ));
        }
        
        builder.Root = flowchart;
    }
}
```

#### 機制 2: Activity Registry
建立一個 Type Mapping 字典：
```csharp
_activityRegistry = new Dictionary<string, Func<Props, IActivity>>
{
    ["UpdateSemiState"] = (p) => new UpdateSemiState { State = new(p["State"]) },
    ["WaitGemEvent"] = (p) => new WaitGemEvent { SignalName = new(p["Signal"]) },
    ["FlowDecision"] = (p) => new FlowDecision { Condition = new(p["Expr"]) }
};
```

### 3.2 JSON Schema 設計

#### 建議的 Schema 結構：
```json
{
  "Model": "Etcher_X1",
  "Version": "1.0.0",
  "Metadata": {
    "Author": "JayceonChang",
    "CorrelationLevel": "Foup"
  },
  "Nodes": [
    {
      "Id": "ReadyToLoad",
      "Type": "Sequence",
      "Activities": [
        { "Type": "WriteLine", "Props": { "Text": "Foup Ready" } },
        { "Type": "UpdateSemiState", "Props": { "State": "ReadyToLoad" } },
        { "Type": "WaitGemEvent", "Props": { "Signal": "LOAD_REQUEST" } }
      ]
    },
    {
      "Id": "FoupClamped",
      "Type": "Sequence",
      "Activities": [
        { "Type": "UpdateSemiState", "Props": { "State": "InService" } },
        { "Type": "DispatchWorkflow", "Props": { "WorkflowId": "LotWorkflow" } }
      ]
    }
  ],
  "Edges": [
    { "From": "ReadyToLoad", "To": "FoupClamped" },
    { "From": "FoupClamped", "To": "ReadyToUnload" }
  ]
}
```

### 3.3 風險與緩解措施

| 風險 | 概率 | 影響 | 緩解措施 |
|:---|:---|:---|:---|
| **JSON Schema 不正確導致運行時錯誤** | 高 | 高 | 實作啟動時驗證器 (JSON Schema Validation) |
| **Activity Type 字串拼寫錯誤** | 中 | 中 | 提供 JSON Schema 與 IDE 自動完成支援 |
| **複雜邏輯難以用 JSON 表達** | 低 | 高 | 保留 C# DSL 作為「Hybrid Mode」選項 |
| **調試困難** | 中 | 中 | 整合 Elsa Studio 可視化流程執行 |

## 4. 架構設計建議

### 4.1 模組分層

```
ElsaStateMachine.Core
├── Models/
│   ├── GemModelConfig.cs (現有)
│   └── WorkflowDefinitionSchema.cs (新增)
└── Services/
    ├── S6F11Decoder.cs (現有)
    └── DynamicWorkflowFactory.cs (新增)

ElsaStateMachine.Workflows
├── Activities/ (現有，不變)
│   ├── WaitGemEvent.cs
│   └── UpdateSemiState.cs
└── Providers/
    └── DynamicWorkflowProvider.cs (新增)

ElsaStateMachine.Host
└── configs/
    ├── Etcher_X1.json
    └── Scanner_Y2.json
```

### 4.2 關鍵接口設計

#### IActivityFactory
```csharp
public interface IActivityFactory
{
    IActivity Create(string activityType, Dictionary<string, object> props);
}
```

#### IDynamicWorkflowProvider
```csharp
public interface IDynamicWorkflowProvider
{
    IWorkflow BuildFromJson(string configPath);
    void Validate(WorkflowDefinitionSchema schema);
}
```

### 4.3 與現有系統整合點

| 現有組件 | 是否修改 | 整合方式 |
|:---|:---|:---|
| **PendingSignalStore** | ❌ 不修改 | Dynamic Workflow 使用相同的 `WaitGemEvent`，自動相容 |
| **ElsaSignalPublisher** | ❌ 不修改 | CorrelationId 機制與工作流建構方式無關 |
| **WaitGemEvent / UpdateSemiState** | ❌ 不修改 | 作為 Reusable Building Blocks 被 Factory 引用 |
| **Program.vb** | ✅ 小幅修改 | 註冊 `DynamicWorkflowProvider` 替代 `FoupWorkflow` |

**重要發現**：現有的 Mediator 與 Activities 層完全不需要變更，這驗證了 Phase 1 架構設計的正確性。

## 5. 推薦行動方案

### 階段 1: 概念驗證 (PoC)
**目標**：驗證 Elsa 3 能否正確解析自定義 JSON 並建構 Flowchart。
- 實作一個簡化版 `DynamicWorkflowFactory`。
- 只支援 3 種 Activity：`UpdateSemiState`, `WaitGemEvent`, `WriteLine`。
- 只支援線性流程 (無分支)。

### 階段 2: 完整實作
- 新增 `FlowDecision` 支援 (條件分支)。
- 新增 JSON Schema Validation。
- 實作 Hybrid Mode (允許部分流程用 C#，部分用 JSON)。

### 階段 3: 生產環境驗證
- 將現有 `FoupWorkflow` 的邏輯完全轉為 JSON。
- 執行 E2E 測試，確保 Signal Correlation 正確。
- 透過 Elsa Studio 驗證流程可視化。

## 6. 結論與建議

### 必要性評級：⭐⭐⭐⭐☆ (4/5)
- **高價值場景**：多機型支援、頻繁流程調整。
- **中價值場景**：單一機型但需要快速迭代流程。
- **低價值場景**：流程固定且很少變更。

### 技術可行性：⭐⭐⭐⭐⭐ (5/5)
Elsa 3 完全支援此架構，且現有系統設計已為此準備好基礎。

### 推薦決策：**GO**
建議先實作 **階段 1 (PoC)** 來驗證技術路線，然後根據實際效果決定是否全面推廣至生產環境。

---

**附註**：本分析基於 PRD v2.0 以及現有系統 (Phase 1) 的實際架構進行評估。若您同意此方向，我可以開始實作 Module 1 (Dynamic Factory) 的原型。
