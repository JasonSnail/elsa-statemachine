# Implementation Plan - Phase 2: Dynamic Workflow Factory

## Goal
實作 JSON 驅動的工作流定義，取代目前的 Code-First DSL 方式，讓工作流邏輯可透過配置修改而無需重新編譯。

---

## User Review Required
> [!IMPORTANT]
> - 此實作將保留現有 Code-First Workflows 並行運作，待 Dynamic Factory 穩定後再遷移
> - Activity Registry 初期僅支援核心活動：UpdateSemiState, WaitGemEvent, WriteLine, DispatchWorkflow

---

## Proposed Changes

### Core 專案 (ElsaStateMachine.Core)

#### [NEW] Models/Schema/WorkflowDefinitionSchema.cs
定義 JSON 工作流結構的 POCO 類別：
- `WorkflowDefinition`: 根節點，包含 WorkflowId, Type, Nodes, Edges
- `NodeDefinition`: 節點定義，包含 Id, Type, Props, Activities
- `EdgeDefinition`: 連線定義，包含 From, To, Condition

#### [NEW] Models/Schema/StateDefinition.cs
StateMachine 專用結構：
- `StateDefinition`: 狀態名稱、OnEntry 活動、AllowedTransitions
- `TransitionDefinition`: From, To, Trigger

#### [NEW] Interfaces/IActivityFactory.cs
活動工廠介面：
```csharp
public interface IActivityFactory
{
    IActivity Create(string activityType, Dictionary<string, object> props);
    bool CanCreate(string activityType);
}
```

#### [NEW] Services/ActivityRegistry.cs
活動註冊表實作：
- 使用 Dictionary 映射活動類型名稱到工廠函式
- 支援：UpdateSemiState, WaitGemEvent, WriteLine, DispatchWorkflow, Sequence

#### [NEW] Interfaces/IDynamicWorkflowFactory.cs
動態工作流工廠介面：
```csharp
public interface IDynamicWorkflowFactory
{
    IWorkflow BuildFromJson(string jsonContent);
    Task<IWorkflow> LoadFromFileAsync(string filePath);
}
```

#### [NEW] Services/DynamicWorkflowFactory.cs
核心實作：
- 解析 JSON 為 WorkflowDefinition
- 使用 ActivityRegistry 創建活動實例
- 建立 Flowchart.Connections
- 回傳可執行的 IWorkflow

---

### Workflows 專案 (ElsaStateMachine.Workflows)

#### [MODIFY] ElsaStateMachine.Workflows.csproj
加入對 Core 專案的依賴（若尚未有）

---

### Host 專案 (ElsaStateMachine.Host)

#### [NEW] configs/Foup_Workflow.json
E87 載具工作流的 JSON 定義範例：
```json
{
  "WorkflowId": "FoupWorkflow",
  "Type": "PerInstance",
  "CorrelationKey": "CarrierID",
  "Nodes": [
    { "Id": "ReadyToLoad", "Type": "Sequence", ... },
    { "Id": "FoupClamped", "Type": "Sequence", ... }
  ],
  "Edges": [
    { "From": "ReadyToLoad", "To": "FoupClamped" }
  ]
}
```

#### [MODIFY] Program.cs
註冊 DynamicWorkflowFactory 服務：
```csharp
services.AddSingleton<IActivityFactory, ActivityRegistry>();
services.AddSingleton<IDynamicWorkflowFactory, DynamicWorkflowFactory>();
```

---

### Tests 專案 (ElsaStateMachine.Tests)

#### [NEW] DynamicWorkflowFactoryTests.cs
單元測試：
- `ParseSimpleJson_CreatesCorrectNodeCount`
- `ParseEdges_CreatesCorrectConnections`
- `CreateActivity_ReturnsCorrectType`

---

## Verification Plan

### Automated Tests

**Unit Tests - 執行指令：**
```bash
cd /Users/jayceonchang/VibeCode/elsa-statemachine
dotnet test ElsaStateMachine.Tests/ElsaStateMachine.Tests.csproj --filter "FullyQualifiedName~DynamicWorkflowFactory"
```

**驗證項目：**
1. `ActivityRegistry.Create("WriteLine", {...})` 正確返回 WriteLine 實例
2. `DynamicWorkflowFactory.BuildFromJson(json)` 正確解析 Nodes 與 Edges
3. 生成的 Flowchart 包含正確數量的 Activities 與 Connections

### Manual Verification

**Step 1: 建置專案**
```bash
cd /Users/jayceonchang/VibeCode/elsa-statemachine
dotnet build
```

**Step 2: 執行 Host**
```bash
dotnet run --project ElsaStateMachine.Host/ElsaStateMachine.Host.vbproj
```

**Step 3: 驗證 JSON Workflow 載入**
- 檢查 Console 輸出是否顯示 `[DynamicFactory] Loaded workflow: FoupWorkflow`
- 若無錯誤，表示 JSON 解析成功

**Step 4: 觸發工作流**
- 使用現有的 Signal 發送機制觸發工作流
- 或透過 Elsa Studio UI 手動啟動

---

## Implementation Order

1. **先建立 Schema 類別** (WorkflowDefinitionSchema.cs)
2. **實作 ActivityRegistry** (支援基本活動)
3. **實作 DynamicWorkflowFactory** (JSON 解析與 Flowchart 建構)
4. **建立測試 JSON 檔案** (Foup_Workflow.json)
5. **撰寫單元測試**
6. **整合至 Host 並驗證**

---

## Risks & Mitigations

| 風險 | 緩解措施 |
|:-----|:---------|
| Elsa API 不支援動態建構 | 已確認 Flowchart 可程式化建構 |
| JSON 結構過於複雜 | 初期僅支援基本活動，逐步擴展 |
| 與現有 Workflows 衝突 | 保持並行運作，不替換現有程式碼 |
