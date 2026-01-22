PRD: Semiconductor TAP Workflow Engine (v3.0 - Dynamic Flowchart + SEMI E9)

# 1. 產品定義 (Product Definition)
本產品為基於 Elsa 3.x 的半導體機台控制邏輯引擎，透過 **Flow as Configuration** 模式，將機台狀態轉移（SECS/GEM）與實體動作解耦。支援跨機型、具備事務一致性（Transaction Flow）且**完整遵循 SEMI E9/E87/E40 標準**的自動化控制。

## 1.1 核心價值
- **配置化流程定義**：透過 JSON 定義狀態機，無需重新編譯即可調整邏輯。
- **三層狀態管理**：Equipment (E9) → Material (E87) → Processing (E40)。
- **強制狀態驗證**：自動驗證 SEMI 標準合法轉換，確保設備狀態一致性。
- **完整審計軌跡**：記錄所有狀態轉換與事件觸發歷史。

---

# 2. 系統架構 (System Architecture)

## 2.1 核心組件

### 2.1.1 Dynamic Workflow Factory
- **職責**：讀取 JSON 配置，在運行時動態組裝 Flowchart 節點。
- **支援層級**：Equipment StateMachine, Material Workflows, Processing Workflows。

### 2.1.2 Workflow Runtime Mediator
- **職責**：封裝 IWorkflowRuntime，處理 CorrelationId (EquipmentID/CarrierID/LotID/WaferID) 的訊號路由。
- **智能路由**：根據 CEID 範圍自動判斷目標工作流層級。

### 2.1.3 GEM Bridge (S6F11)
- **職責**：負責 SECS 報文 Decode，並轉換為語義化 Signal 傳遞給 Runtime。
- **E30 整合**：自動發送 Equipment State Change Events (CEID 1-99)。

### 2.1.4 Equipment State Validator (新增)
- **職責**：驗證 SEMI E9 狀態轉換合法性。
- **拒絕策略**：非法轉換將拋出異常並記錄審計日誌。

---

# 3. 關鍵功能規格 (Key Functional Specs)

## 3.1 三層狀態機模型

### Layer 1: Equipment State Machine (SEMI E9)
**生命週期**：與 Host 同步，永久運行（Singleton）。

**狀態定義**：
- `EQUIPMENT_OFFLINE`: 設備離線
- `ATTEMPT_ONLINE`: 嘗試上線中
- `EQUIPMENT_ONLINE`: 設備在線
- `IDLE`: 空閒，可接收作業
- `EXECUTING`: 正在執行作業
- `ALARM`: 警報狀態

**合法轉換**：
```
OFFLINE → ATTEMPT_ONLINE → ONLINE → IDLE
IDLE ⇄ EXECUTING
IDLE/EXECUTING → ALARM → IDLE
```

**關鍵規則**：
- 當 Equipment State != `IDLE` 時，禁止新的 Material Workflow 啟動。
- 當 Equipment State == `ALARM` 時，所有運行中的 Workflows 自動暫停。

### Layer 2: Material State Machine (SEMI E87)
**生命週期**：Per Foup Instance（從 Load 到 Unload）。

**狀態定義**：
- `OUT_OF_SERVICE`: 載具未就緒
- `IN_SERVICE`: 載具已綁定，可處理
- `TRANSFER_READY`: 準備卸載

**關聯性**：
- 繼承 `EquipmentID`。
- 派發 `LotWorkflow` 時傳遞 `CarrierID`。

### Layer 3: Processing State Machine (SEMI E40)
**生命週期**：Per Lot/Wafer Instance（從 Job Start 到 Complete）。

**狀態定義**：
- `QUEUED`: 等待處理
- `PROCESSING`: 處理中
- `PAUSED`: 暫停
- `COMPLETED`: 完成
- `ABORTED`: 中止

**事務性**：
- 支援 Abort 補償路徑（若 Equipment 進入 ALARM，自動 Abort）。

---

## 3.2 動態流程定義 (Dynamic Flowchart)

### 3.2.1 狀態即節點 (State as Node)
使用 `UpdateSemiState` 節點記錄 SEMI 狀態，並自動驗證轉換合法性。

### 3.2.2 轉移即連線 (Transition as Connection)
透過 JSON 定義 Source 與 Target 節點的連線，以及觸發條件（Signal 或 Condition）。

### 3.2.3 決策邏輯 (FlowDecision)
支援條件分叉，可依據 S6F11 帶來的 SVID 資料進行邏輯判斷（如：壓力檢測、Recipe 驗證）。

---

## 3.3 Event 分類與路由 (Event Routing Strategy)

| Event 類型 | CEID 範圍 | 目標工作流 | 實例類型 | 範例 |
|:---|:---|:---|:---|:---|
| **Equipment Events** | 1-999 | EquipmentStateMachine | Singleton | EquipmentOffline (1), AlarmSet (5) |
| **Material Events** | 1000-1999 | FoupWorkflow | Per Carrier | LoadRequest (1001), Bind (1002) |
| **Processing Events** | 2000-2999 | LotWorkflow | Per Lot | JobStart (2001), JobComplete (2002) |
| **Wafer Events** | 3000-3999 | WaferWorkflow | Per Wafer | WaferProcessed (3001), WaferAborted (3002) |

**智能路由邏輯**：
```csharp
if (CEID < 1000) 
    => TriggerEquipmentStateMachine()
else if (CEID < 2000) 
    => ResumeWorkflow(correlationId: CarrierID)
else if (CEID < 3000) 
    => ResumeWorkflow(correlationId: LotID)
else 
    => ResumeWorkflow(correlationId: WaferID)
```

---

## 3.4 狀態轉換驗證與審計

### 3.4.1 轉換驗證
所有 `UpdateSemiState` 呼叫必須通過 `IEquipmentStateValidator` 檢查：
```csharp
public interface IEquipmentStateValidator
{
    bool IsTransitionAllowed(string entityType, string from, string to);
    void ThrowIfInvalid(string entityType, string from, string to);
}
```

### 3.4.2 審計日誌
每次狀態轉換自動記錄：
- Timestamp
- EntityType & EntityID
- From State → To State
- Triggered By (Event CEID & Signal Name)
- User/System Context

---

# 4. 數據結構定義 (Data Schema)

## 4.1 Equipment StateMachine Config (Equipment_StateMachine.json)

```json
{
  "WorkflowId": "EquipmentStateMachine",
  "Type": "Singleton",
  "SEMI_Standard": "E9",
  "States": [
    {
      "Name": "OFFLINE",
      "OnEntry": [
        { "Type": "WriteLine", "Props": { "Text": "[E9] Equipment Offline" } },
        { "Type": "PublishGemEvent", "Props": { "CEID": 1, "Name": "EquipmentOffline" } }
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
    },
    {
      "Name": "ALARM",
      "OnEntry": [
        { "Type": "UpdateSemiState", "Props": { "EntityType": "Equipment", "State": "ALARM" } },
        { "Type": "BroadcastSignal", "Props": { "Signal": "SUSPEND_ALL_WORKFLOWS" } }
      ],
      "AllowedTransitions": ["IDLE"]
    }
  ],
  "Transitions": [
    {
      "From": "OFFLINE",
      "To": "ATTEMPT_ONLINE",
      "Trigger": { "Type": "Signal", "Name": "INIT_COMPLETE" }
    },
    {
      "From": "ATTEMPT_ONLINE",
      "To": "IDLE",
      "Trigger": { "Type": "Signal", "Name": "ONLINE_SUCCESS" }
    },
    {
      "From": "IDLE",
      "To": "EXECUTING",
      "Trigger": { "Type": "Signal", "Name": "JOB_START" }
    },
    {
      "From": "EXECUTING",
      "To": "IDLE",
      "Trigger": { "Type": "Signal", "Name": "JOB_COMPLETE" }
    },
    {
      "From": "*",
      "To": "ALARM",
      "Trigger": { "Type": "Signal", "Name": "ALARM_SET" }
    }
  ]
}
```

## 4.2 Material Workflow Config (Foup_Workflow.json)

```json
{
  "WorkflowId": "FoupWorkflow",
  "Type": "PerInstance",
  "SEMI_Standard": "E87",
  "CorrelationKey": "CarrierID",
  "Nodes": [
    {
      "Id": "ReadyToLoad",
      "Type": "Sequence",
      "Activities": [
        { "Type": "WriteLine", "Props": { "Text": "[E87] Foup Ready to Load" } },
        { "Type": "UpdateSemiState", "Props": { "EntityType": "Carrier", "State": "OUT_OF_SERVICE" } },
        { "Type": "WaitGemEvent", "Props": { "Signal": "LOAD_REQUEST" } }
      ]
    },
    {
      "Id": "FoupClamped",
      "Type": "Sequence",
      "Activities": [
        { "Type": "UpdateSemiState", "Props": { "EntityType": "Carrier", "State": "IN_SERVICE" } },
        { "Type": "DispatchWorkflow", "Props": { 
            "WorkflowId": "LotWorkflow",
            "Inputs": { "LotID": "{{CarrierID}}-Lot", "WaferList": ["W1", "W2"] }
          } 
        }
      ]
    }
  ],
  "Edges": [
    { "From": "ReadyToLoad", "To": "FoupClamped" },
    { "From": "FoupClamped", "To": "ReadyToUnload" }
  ]
}
```

## 4.3 GEM Event Configuration (gem_config.json)

```json
{
  "Events": [
    {
      "CEID": 1,
      "SignalName": "EQUIPMENT_OFFLINE",
      "TargetWorkflow": "EquipmentStateMachine",
      "Description": "Equipment goes offline (E9)"
    },
    {
      "CEID": 5,
      "SignalName": "ALARM_SET",
      "TargetWorkflow": "EquipmentStateMachine",
      "BroadcastToAll": true,
      "Description": "Equipment alarm triggered, suspend all workflows (E9)"
    },
    {
      "CEID": 1001,
      "SignalName": "LOAD_REQUEST",
      "TargetWorkflow": "FoupWorkflow",
      "CorrelationIdParameter": "CarrierID",
      "Description": "Carrier load request (E87)"
    },
    {
      "CEID": 2001,
      "SignalName": "JOB_START",
      "TargetWorkflow": "LotWorkflow",
      "CorrelationIdParameter": "LotID",
      "Description": "Lot processing started (E40)"
    }
  ]
}
```

---

# 5. Elsa Studio 整合與可視化追蹤

## 5.1 需求定義

### 使用場景
**角色**：現場工程師（無開發背景）  
**需求**：
1. 輸入 `LotID` → 立即搜尋該批次所有 Workflow Instances
2. 查看該 Lot 下所有 Wafer 的實時狀態與執行進度
3. 檢視每個 Wafer 的狀態機當前節點 (Current Node)
4. 查看歷史狀態轉換審計軌跡

### 目標效果
```
[搜尋框] LotID: L-2025-001   [🔍]
─────────────────────────────────────────
📦 Lot Workflow (ID: wf-lot-001)
   Status: Running
   Current Node: Dispatching Wafers
   Started: 2025-01-22 10:30:00
   
   ├─ 🟢 Wafer W1 (Completed)
   │   └─ Ready → Processing → Processed
   │   └─ Duration: 2m 30s
   │
   ├─ 🟡 Wafer W2 (Running)
   │   └─ Ready → Processing [Current]
   │   └─ Elapsed: 1m 15s
   │
   └─ ⚪ Wafer W3 (Queued)
       └─ Ready [Current]
       └─ Not Started
```

---

## 5.2 技術解決方案

### 5.2.1 Properties Metadata 機制
所有 Workflow 啟動時必須注入可搜尋的 Metadata：

```csharp
// 啟動 LotWorkflow 時
await _workflowRuntime.StartWorkflowAsync(
    definitionId: "LotWorkflow",
    input: new Dictionary<string, object> 
    { 
        ["LotID"] = "L-2025-001",
        ["WaferList"] = new[] { "W1", "W2", "W3" }
    },
    properties: new Dictionary<string, object>
    {
        ["LotID"] = "L-2025-001",          // ← 可搜尋欄位
        ["ParentWorkflowId"] = null,       // ← Lot 無 Parent
        ["Level"] = "Lot",                 // ← 層級標記
        ["CarrierID"] = carrierID          // ← 關聯 Carrier
    }
);

// 派發 WaferWorkflow 時繼承 LotID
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

### 5.2.2 自定義查詢 API
Host 提供 RESTful Endpoint 用於階層查詢：

#### Endpoint 1: 按 LotID 查詢
```
GET /api/workflows/by-lot/{lotId}
```

**Response**：
```json
{
  "Lot": {
    "InstanceId": "abc-123",
    "Status": "Running",
    "CurrentNode": "DispatchingWafers",
    "StartedAt": "2025-01-22T10:30:00Z"
  },
  "Wafers": [
    {
      "WaferID": "W1",
      "InstanceId": "def-456",
      "Status": "Completed",
      "CurrentNode": "Processed",
      "Duration": "2m 30s"
    },
    {
      "WaferID": "W2",
      "InstanceId": "ghi-789",
      "Status": "Running",
      "CurrentNode": "Processing",
      "Elapsed": "1m 15s"
    }
  ]
}
```

#### Endpoint 2: 階層關係查詢
```
GET /api/workflows/hierarchy/{workflowInstanceId}
```
返回該 Workflow 的所有子 Workflows。

### 5.2.3 Dashboard 實作選項

#### 選項 A：Elsa Studio 手動查詢（簡易版）
1. 打開 Elsa Studio → Workflow Instances
2. 過濾 `DefinitionId = LotWorkflow`
3. 點擊實例 → Properties 標籤查看 `LotID`
4. 手動追蹤子 Workflows

**優點**：無需額外開發  
**缺點**：無自動化階層視圖

#### 選項 B：獨立 Dashboard（生產版，推薦）
建立 React/Vue SPA：
1. 輸入 LotID 呼叫 `/api/workflows/by-lot/{lotId}`
2. 渲染樹狀階層結構
3. 使用 SignalR 訂閱實時狀態更新
4. 顯示狀態機進度條與當前節點

**實作技術棧**：
- Frontend: React + TailwindCSS
- Backend: ASP.NET Core Web API (Host 內建)
- Real-time: SignalR Hub
- Visualization: React Flow (狀態機視覺化)

---

## 5.3 JSON 配置擴展

### 5.3.1 Lot_Workflow.json 增強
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

**關鍵**：`Properties` 欄位會自動寫入 `WorkflowInstances.Properties` JSON 欄位。

---

## 5.4 資料庫索引優化

為提升大量 Workflow 場景的查詢效能，在 SQLite 建立索引：

```sql
-- 為 Properties JSON 中的 LotID 建立虛擬欄位
ALTER TABLE WorkflowInstances 
ADD COLUMN LotID TEXT 
GENERATED ALWAYS AS (json_extract(Properties, '$.LotID')) STORED;

-- 建立索引
CREATE INDEX idx_lotid ON WorkflowInstances(LotID);
CREATE INDEX idx_parent ON WorkflowInstances(json_extract(Properties, '$.ParentWorkflowId'));
```

---

## 5.5 實時更新機制（SignalR）

### 5.5.1 Hub 定義
```csharp
public class WorkflowStatusHub : Hub
{
    public async Task SubscribeToLot(string lotId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"Lot-{lotId}");
    }
}
```

### 5.5.2 狀態變更廣播
在 `UpdateSemiState` 活動執行後發送通知：

```csharp
await _hubContext.Clients
    .Group($"Lot-{lotId}")
    .SendAsync("WorkflowStatusChanged", new 
    {
        WorkflowInstanceId = instanceId,
        NewStatus = status,
        CurrentNode = currentNode
    });
```

### 5.5.3 前端訂閱
```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/workflow-status")
    .build();

connection.on("WorkflowStatusChanged", (data) => {
    // 更新 UI
    updateWaferStatus(data.WorkflowInstanceId, data.NewStatus);
});

await connection.invoke("SubscribeToLot", "L-2025-001");
```

---

# 6. 任務拆解 (Task Decomposition)

## Module 1: 動態構建引擎 (Dynamic Factory)
### Task 1.1: WorkflowBuilder 擴展
實作解析 JSON 中的 Nodes, Edges, States, Transitions 的邏輯。

### Task 1.2: Activity Registry
建立註冊表，支援所有標準 Activity：
- `UpdateSemiState` (帶驗證)
- `WaitGemEvent`
- `FlowDecision`
- `DispatchWorkflow`
- `PublishGemEvent`
- `BroadcastSignal`

### Task 1.3: JSON Schema Validation
實作啟動時驗證器，檢查：
- 死循環
- 無法到達的節點
- 非法狀態轉換定義

---

## Module 2: SEMI E9 Equipment State Manager
### Task 2.1: EquipmentStateValidator
實作 `IEquipmentStateValidator` 介面，內建 E9 合法轉換規則。

### Task 2.2: Equipment StateMachine Singleton
實作全域唯一的 Equipment 狀態機實例，隨 Host 啟動而啟動。

### Task 2.3: State Broadcast Mechanism
當 Equipment 進入 `ALARM` 時，向所有運行中的 Workflow 發送暫停訊號。

---

## Module 3: 運行時仲介 (Runtime Mediator)
### Task 3.1: Event Router
實作智能路由邏輯，根據 CEID 範圍分發至不同層級的工作流。

### Task 3.2: Correlation Manager
支援多層次 CorrelationId：EquipmentID, CarrierID, LotID, WaferID。

### Task 3.3: Audit Logger
記錄所有狀態轉換與事件觸發歷史至 SQLite。

---

## Module 4: 標準化 SEMI 流程
### Task 4.1: Equipment StateMachine (E9)
撰寫符合 E9 的設備級 JSON 配置模板。

### Task 4.2: Foup Workflow (E87)
撰寫符合 E87 的載具級 JSON 配置模板。

### Task 4.3: Lot Processing Workflow (E40)
撰寫符合 E40 的批次處理 JSON 配置，包含 Abort 補償路徑。

---

## Module 5: Elsa Studio 整合與 Dashboard (可視化追蹤)
### Task 5.1: Workflow Properties Metadata 注入
修改所有 Workflow 啟動邏輯（FoupWorkflow, LotWorkflow, WaferWorkflow），注入可搜尋的 Properties：
- `LotID`
- `ParentWorkflowId`
- `Level` (Equipment/Foup/Lot/Wafer)
- `WaferID` (針對 WaferWorkflow)

### Task 5.2: 自定義查詢 API
實作 `WorkflowQueryController`，提供以下 Endpoints：
- `GET /api/workflows/by-lot/{lotId}` → 返回 Lot 與所有 Wafer 的階層結構
- `GET /api/workflows/hierarchy/{workflowInstanceId}` → 返回父子關係
- `GET /api/workflows/state-history/{lotId}` → 返回狀態轉換歷史

### Task 5.3: SQLite 索引優化
為 `WorkflowInstances.Properties` JSON 欄位建立虛擬欄位與索引（LotID, ParentWorkflowId）。

### Task 5.4: Dashboard 前端實作（選配）
React SPA 實作：
- LotID 搜尋介面
- 階層樹狀視圖（Lot → Wafers）
- 狀態機進度條與當前節點顯示

### Task 5.5: SignalR 實時更新（選配）
實作 `WorkflowStatusHub`，支援：
- 訂閱 LotID 的狀態變更
- 廣播工作流狀態更新至前端

---

## Module 6: EPT (Equipment Performance Tracking) - SEMI E116
### Task 6.1: 擴展 Audit Logs
為 `AlarmLog` 表格增加欄位：
- `AlarmCode` (TEXT): 警報代碼
- `AlarmCategory` (TEXT): 警報分類 (Process/Mechanical/Safety)
- `ClearedTime` (TEXT): 警報清除時間
- `DurationSeconds` (REAL): 警報持續時間

### Task 6.2: EPT Metrics Calculator
實作 `IEptMetricsCalculator` 介面，提供：
- `CalculateOeeAsync()`: 計算 OEE (Overall Equipment Effectiveness)
- `CalculateAvailabilityAsync()`: 計算可用率 (Uptime / Total Time)
- `CalculateThroughputAsync()`: 計算產能 (Wafers/Hour)
- `CalculateQualityAsync()`: 計算良率 (Good Wafers / Total Wafers)

### Task 6.3: EptMetricsSnapshot 表格
建立每小時快照表格，儲存：
- Availability, Performance, Quality 指標
- OEE 百分比
- Wafers Processed 計數
- 時間範圍 (PeriodStartTime, PeriodEndTime)

### Task 6.4: EPT Dashboard 與 API（選配）
實作 RESTful Endpoints：
- `GET /api/ept/oee?start={}&end={}` → 返回 OEE 指標
- `GET /api/ept/availability/{equipmentId}` → 返回可用率
- `GET /api/ept/state-timeline/{equipmentId}` → 返回狀態時間軸（甘特圖資料）

Dashboard 新增 EPT 頁面：
- OEE Gauge Chart (即時儀表板)
- Equipment State Timeline (Gantt Chart)
- Throughput Trend (Line Chart)
- Alarm Pareto Chart (Top 10 警報統計)

### Task 6.5: 排程服務（選配）
實作背景服務，每小時執行：
- 計算前一小時的 EPT Metrics
- 寫入 `EptMetricsSnapshot` 表格
- 若 Availability < 80%，發送警報通知

---

# 7. 驗證與測試 (Acceptance Criteria)

## 6.1 配置化驗證
- ✅ 透過修改 `Equipment_StateMachine.json` 即可調整 E9 轉換邏輯，無需重新編譯。
- ✅ 透過修改 `gem_config.json` 即可調整 Event 路由規則。

## 6.2 狀態驗證
- ✅ 嘗試非法轉換（如 OFFLINE → EXECUTING）將拋出異常。
- ✅ 所有狀態轉換記錄於審計日誌，可追溯。

## 6.3 聯動驗證
- ✅ 當 Equipment 進入 ALARM 時，所有運行中的 Lot/Wafer Workflows 自動暫停。
- ✅ 當 Equipment 返回 IDLE 時，暫停的 Workflows 可恢復執行。

## 7.4 追蹤驗證
- ✅ 在 Elsa Studio 的 Execution Log 中，能過濾出：
  - Equipment State 變更歷史
  - 特定 LotID 的所有 Wafer Workflows

## 7.5 可靠性驗證
- ✅ 模擬高頻 S6F11 訊號（100 msg/sec），Runtime 能正確路由至對應層級，無丟包。
- ✅ 模擬 Alarm 觸發時，所有 Workflows 在 1 秒內暫停。

## 7.6 Dashboard 與可視化驗證
- ✅ 呼叫 `/api/workflows/by-lot/L-001`，正確返回 Lot 與 Wafer 階層 JSON。
- ✅ 啟動 3 個 Wafer Workflows (W1, W2, W3)，Dashboard 顯示完整樹狀結構。
- ✅ 當 Wafer W2 狀態從 Processing → Processed 時，Dashboard 自動更新（SignalR）。
- ✅ 在 Elsa Studio Properties 標籤中，能看到 `LotID = L-001` 且可透過此欄位手動過濾。

## 7.7 EPT (Equipment Performance Tracking) 驗證
- ✅ 呼叫 `GET /api/ept/oee?start=2025-01-22T00:00&end=2025-01-22T01:00`，正確返回 OEE 指標。
- ✅ 模擬設備運行 1 小時：IDLE 10 分鐘 + EXECUTING 40 分鐘 + ALARM 10 分鐘。
- ✅ 驗證 Availability = 83.3% ((10+40)/60)。
- ✅ EPT Dashboard 顯示 Equipment State Timeline（甘特圖），正確標示各狀態時間段。
- ✅ 查詢 `EptMetricsSnapshot` 表格，每小時有一筆快照記錄。

---

# 8. 架構演進路徑

## Phase 1: Foundation (已完成)
- ✅ PendingSignalStore
- ✅ CorrelationId Support
- ✅ FoupWorkflow/LotWorkflow/WaferWorkflow (Code-First)

## Phase 2: Dynamic Flowchart (目標)
- [ ] Dynamic Workflow Factory
- [ ] JSON Schema for Material/Processing Workflows
- [ ] Activity Registry

## Phase 3: SEMI E9 Integration (目標)
- [ ] Equipment StateMachine Singleton
- [ ] EquipmentStateValidator
- [ ] Multi-tier Event Router

## Phase 4: Dashboard & Visualization (目標)
- [ ] Properties Metadata 注入
- [ ] WorkflowQueryController API
- [ ] SQLite 索引優化
- [ ] React Dashboard (選配)
- [ ] SignalR 實時更新 (選配)

## Phase 5: EPT (Equipment Performance Tracking) (目標)
- [ ] 擴展 AlarmLog (AlarmCode/Category)
- [ ] EPT Metrics Calculator
- [ ] EptMetricsSnapshot 表格與排程服務
- [ ] EPT Dashboard (OEE Gauge, Timeline, Trend Charts)

## Phase 6: Production Hardening (未來)
- [ ] Hot-reload Configuration
- [ ] Real SECS/GEM Driver Integration
- [ ] Performance Optimization (100+ msg/sec)
- [ ] High Availability (多 Host 實例)

---

# 9. 後續行動建議

此 PRD 已具備完整的技術規格。建議開發 Agent 的執行順序：

1. **「請實作 Module 1 (Dynamic Factory) 的 PoC，先支援 Material Workflows (E87) 的 JSON 解析。」**
2. **「請實作 Module 2 (E9 Equipment StateMachine)，確保狀態轉換驗證正確運作。」**
3. **「請實作 Module 3 (Event Router)，確保 CEID 範圍路由邏輯正確。」**

每個 Module 完成後進行獨立驗證，確保可靠性後再進入下一階段。
