# Elsa Studio 整合與儀表板自定義建議

## 1. 需求分析

### 使用場景
**角色**：現場工程師（無開發背景）  
**需求**：
1. 輸入 LotID → 找到該批次
2. 查看該 Lot 下所有 Wafer 的實時狀態
3. 檢視每個 Wafer 的狀態機執行進度（到達哪個 Node）
4. 查看歷史狀態轉換記錄

### 目標效果示意
```
[搜尋] LotID: L-2025-001   [🔍]
───────────────────────────────────────
📦 Lot Workflow (ID: wf-lot-001)
   Status: Processing
   Current Node: Dispatching Wafers
   
   ├─ 🟢 Wafer W1 (Completed)
   │   └─ Ready → Processing → Processed
   │
   ├─ 🟡 Wafer W2 (Running)
   │   └─ Ready → Processing [Current]
   │
   └─ ⚪ Wafer W3 (Queued)
       └─ Ready [Current]
```

---

## 2. Elsa Studio 原生能力分析

### 2.1 Elsa Studio 現有功能
根據 Elsa 3.x 文檔，Elsa Studio 提供：
- ✅ Workflow Definition 可視化編輯
- ✅ Workflow Instance 列表查看
- ✅ 執行日誌 (Execution Log)
- ✅ 基本過濾（按 Workflow Definition, Status）
- ❌ **無自定義欄位過濾**（例如：按 LotID 搜尋）
- ❌ **無階層關聯視圖**（Parent-Child Workflow 關係圖）

### 2.2 關鍵限制
**問題 1：無法直接按 LotID 搜尋**
- Elsa Studio 預設只能按 `WorkflowDefinitionId`, `InstanceId`, `Status` 過濾。
- `LotID` 是工作流的 Input 變數，不在索引欄位中。

**問題 2：無父子工作流視圖**
- Lot Workflow 派發的多個 Wafer Workflows 無自動關聯顯示。

---

## 3. 技術解決方案

### 方案 A：擴展 Workflow Instance Metadata（推薦）

#### 3.1 使用 Elsa 的 `Properties` 機制
Elsa 3 的 `WorkflowInstance` 支援自定義 Properties（Key-Value Metadata）：

```csharp
// 在啟動 Workflow 時標記 Metadata
await _workflowRuntime.StartWorkflowAsync(
    definitionId: "LotWorkflow",
    input: new Dictionary<string, object> 
    { 
        ["LotID"] = "L-2025-001" 
    },
    properties: new Dictionary<string, object>
    {
        ["LotID"] = "L-2025-001",          // ← 設為可搜尋的 Property
        ["ParentWorkflowId"] = null,       // ← Lot 無 Parent
        ["Level"] = "Lot"                  // ← 標記層級
    }
);

// Wafer Workflow 繼承 LotID
await _workflowRuntime.StartWorkflowAsync(
    definitionId: "WaferWorkflow",
    input: new Dictionary<string, object> 
    { 
        ["WaferID"] = "W1" 
    },
    properties: new Dictionary<string, object>
    {
        ["LotID"] = lotId,                 // ← 繼承 LotID
        ["ParentWorkflowId"] = lotWorkflowInstanceId,
        ["Level"] = "Wafer",
        ["WaferID"] = "W1"
    }
);
```

#### 3.2 自定義 API Endpoint（查詢層）
在 Host 中提供自定義 REST API：

```csharp
// ElsaStateMachine.Host/Controllers/WorkflowQueryController.cs
[ApiController]
[Route("api/workflows")]
public class WorkflowQueryController : ControllerBase
{
    private readonly IWorkflowInstanceStore _instanceStore;
    
    [HttpGet("by-lot/{lotId}")]
    public async Task<IActionResult> GetByLotId(string lotId)
    {
        // 查詢所有 Properties 包含該 LotID 的 Workflow Instances
        var instances = await _instanceStore.FindManyAsync(
            new WorkflowInstanceFilter
            {
                Properties = new Dictionary<string, object> { ["LotID"] = lotId }
            }
        );
        
        // 構建 Hierarchy
        var lotWorkflow = instances.FirstOrDefault(i => i.Properties["Level"] == "Lot");
        var waferWorkflows = instances.Where(i => i.Properties["Level"] == "Wafer").ToList();
        
        return Ok(new 
        {
            Lot = new 
            {
                InstanceId = lotWorkflow.Id,
                Status = lotWorkflow.Status,
                CurrentActivityId = lotWorkflow.CurrentActivity?.ActivityId
            },
            Wafers = waferWorkflows.Select(w => new 
            {
                WaferID = w.Properties["WaferID"],
                InstanceId = w.Id,
                Status = w.Status,
                CurrentNode = w.CurrentActivity?.ActivityId
            })
        });
    }
}
```

#### 3.3 自定義 Dashboard UI
有兩種選擇：

**選項 1：擴展 Elsa Studio（需修改前端代碼）**
- Fork Elsa Studio 源碼
- 新增自定義查詢頁面
- 調用上述 API

**選項 2：獨立 Dashboard（推薦）**
- 使用 React/Vue 建立獨立 Web UI
- 呼叫 Host 的 API
- 顯示階層式進度視圖

---

### 方案 B：利用 Elsa Studio 的 Tags（備選）

Elsa 3 支援為 Workflow 添加 Tags：

```csharp
await _workflowRuntime.StartWorkflowAsync(
    definitionId: "LotWorkflow",
    input: new Dictionary<string, object> { ["LotID"] = "L-2025-001" },
    tags: new[] { "LotID:L-2025-001", "Level:Lot" }
);
```

**限制**：Elsa Studio 3.x 的 Tag 過濾功能可能不完整，需驗證。

---

## 4. 推薦實作方案（基於 PRD v3.0）

### 4.1 架構擴展

```
┌─────────────────────────────────────────┐
│   現場工程師 Dashboard (React/Vue)        │
│   - Search by LotID                     │
│   - Display Wafer Hierarchy             │
│   - Real-time Status Updates (SignalR)  │
└────────────┬────────────────────────────┘
             │ HTTP GET /api/workflows/by-lot/{lotId}
             ↓
┌─────────────────────────────────────────┐
│   ElsaStateMachine.Host                 │
│   ├─ WorkflowQueryController (自定義API) │
│   └─ IWorkflowInstanceStore (Elsa 內建)  │
└────────────┬────────────────────────────┘
             │ Query with PropertyFilter
             ↓
┌─────────────────────────────────────────┐
│   SQLite (elsa.sqlite)                  │
│   - WorkflowInstances Table             │
│   - Properties JSON Column (LotID索引)   │
└─────────────────────────────────────────┘
```

### 4.2 實作步驟

#### Step 1: 修改 Workflow 啟動邏輯
**修改檔案**：
- `ElsaStateMachine.Workflows/Workflows/LotWorkflow.cs` (或 JSON 版本)
- `ElsaStateMachine.Workflows/Workflows/WaferWorkflow.cs`

**加入 Metadata**：
```csharp
// 在 DispatchWorkflow Activity 中傳遞 Properties
new DispatchWorkflow
{
    WorkflowDefinitionId = new("WaferWorkflow"),
    Input = new(new Dictionary<string, object>
    {
        ["WaferID"] = waferId
    }),
    Properties = new(new Dictionary<string, object>  // ← 新增
    {
        ["LotID"] = context.GetInput<string>("LotID"),
        ["ParentWorkflowId"] = context.WorkflowExecutionContext.Id,
        ["Level"] = "Wafer",
        ["WaferID"] = waferId
    })
}
```

#### Step 2: 新增查詢 API
**新增檔案**：`ElsaStateMachine.Host/Controllers/WorkflowQueryController.cs`

**功能**：
- `GET /api/workflows/by-lot/{lotId}` → 返回階層結構
- `GET /api/workflows/hierarchy/{workflowInstanceId}` → 返回所有子工作流

#### Step 3: 建立自定義 Dashboard
**選項 A：簡易版（使用 Elsa Studio + 手動查詢）**
1. 在 Elsa Studio 的 Workflow Instances 頁面查詢
2. 手動過濾 `DefinitionId = LotWorkflow`
3. 點擊進入詳細頁面查看 Input/Properties

**選項 B：生產版（獨立前端）**
1. 建立 React/Vue SPA
2. 呼叫 `/api/workflows/by-lot/{lotId}`
3. 渲染樹狀結構
4. 使用 SignalR 訂閱實時更新

#### Step 4: 啟用 SQLite Full-Text Search（效能優化）
若 LotID 數量龐大，可在 SQLite 為 Properties JSON 欄位建立索引：

```sql
-- 為 Properties JSON 中的 LotID 建立虛擬欄位與索引
ALTER TABLE WorkflowInstances 
ADD COLUMN LotID TEXT 
GENERATED ALWAYS AS (json_extract(Properties, '$.LotID')) STORED;

CREATE INDEX idx_lotid ON WorkflowInstances(LotID);
```

---

## 5. JSON 配置範例（整合 Properties）

### 5.1 配置文件擴展：Lot_Workflow.json

```json
{
  "WorkflowId": "LotWorkflow",
  "Nodes": [
    {
      "Id": "DispatchWafers",
      "Type": "ForEach",
      "Props": {
        "Items": "{{WaferList}}",
        "CurrentValue": "currentWafer"
      },
      "Activities": [
        {
          "Type": "DispatchWorkflow",
          "Props": {
            "WorkflowDefinitionId": "WaferWorkflow",
            "Input": {
              "WaferID": "{{currentWafer}}"
            },
            "Properties": {
              "LotID": "{{LotID}}",
              "ParentWorkflowId": "{{WorkflowInstanceId}}",
              "Level": "Wafer",
              "WaferID": "{{currentWafer}}"
            }
          }
        }
      ]
    }
  ]
}
```

**關鍵**：`Properties` 欄位會自動寫入 `WorkflowInstances` 表格。

---

## 6. 整合進 PRD v3.0

建議在 PRD v3.0 新增以下章節：

### **9. Elsa Studio 整合與可視化追蹤**

#### 9.1 查詢能力
- 支援按 `LotID` 搜尋所有相關 Workflow Instances（Lot + Wafers）。
- 提供 RESTful API：`GET /api/workflows/by-lot/{lotId}`。

#### 9.2 階層視圖
- 顯示 Lot Workflow 與其派發的所有 Wafer Workflows 的父子關係。
- 每個 Workflow 顯示當前執行節點 (Current Node) 與狀態 (Status)。

#### 9.3 實時更新（選配）
- 使用 SignalR 推送狀態變更至 Dashboard。
- 當 Wafer 進入新狀態時，Dashboard 自動刷新。

#### 9.4 實作要求
- [ ] 所有 Workflow 啟動時必須設定 `Properties["LotID"]`。
- [ ] Host 提供 `WorkflowQueryController` API。
- [ ] （選配）建立自定義 React Dashboard。

---

## 7. 驗證場景

### 測試案例 1：LotID 查詢
1. 啟動 LotWorkflow (LotID = "L-001", WaferList = ["W1", "W2"])
2. 呼叫 API：`GET /api/workflows/by-lot/L-001`
3. **預期結果**：
   ```json
   {
     "Lot": {
       "InstanceId": "abc123",
       "Status": "Running",
       "CurrentNode": "Processing"
     },
     "Wafers": [
       { "WaferID": "W1", "Status": "Completed", "CurrentNode": "Processed" },
       { "WaferID": "W2", "Status": "Running", "CurrentNode": "Processing" }
     ]
   }
   ```

### 測試案例 2：Elsa Studio 手動查詢
1. 打開 Elsa Studio → Workflow Instances
2. 過濾 `DefinitionId = LotWorkflow`
3. 點擊實例 → 查看 Properties 標籤
4. **預期結果**：能看到 `LotID = L-001`

---

## 8. 總結與建議

### ✅ 目前 PRD v3.0 的支援
- **Correlation 架構**：已具備 LotID/WaferID 關聯
- **Persistence**：Workflow 存入 SQLite

### ⚠️ 需補充的部分
- **Properties Metadata**：啟動 Workflow 時注入 LotID
- **查詢 API**：自定義 RESTful Endpoint
- **Dashboard UI**：可選獨立前端或擴展 Elsa Studio

### 🎯 推薦方案
**Phase 1**：
- 實作 Properties Metadata 注入
- 建立 `WorkflowQueryController` API
- 使用 Postman 驗證查詢能力

**Phase 2**：
- 建立簡易 React Dashboard
- 串接 API 顯示階層視圖

**Phase 3**（生產環境）：
- SignalR 實時推送
- 完整 UI/UX 設計

---

**結論**：透過 Elsa 的 Properties 機制 + 自定義 API，完全可以實現「按 LotID 搜尋 + 顯示所有 Wafer 進度」的需求。這是對 PRD v3.0 架構的自然延伸，不需要重大變更。
