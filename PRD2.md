PRD: Semiconductor TAP Workflow Engine (v2.0 - Dynamic Flowchart)
1. 產品定義 (Product Definition)
本產品為基於 Elsa 3.x 的半導體機台控制邏輯引擎，透過 Flow as Configuration 模式，將機台狀態轉移（SECS/GEM）與實體動作解耦。支援跨機型、具備事務一致性（Transaction Flow）且符合 SEMI 標準的自動化控制。

2. 系統架構 (System Architecture)
2.1 核心組件
Dynamic Workflow Factory: 讀取 JSON 配置，在運行時動態組裝 Flowchart 節點。

Workflow Runtime Mediator: 封裝 IWorkflowRuntime，處理 CorrelationId (WaferID/LotID) 的訊號路由。

GEM Bridge (S6F11): 負責 SECS 報文 Decode，並轉換為語義化 Signal 傳遞給 Runtime。

3. 關鍵功能規格 (Key Functional Specs)
3.1 動態流程定義 (Dynamic Flowchart)
狀態即節點 (State as Node): 使用 UpdateSemiState 節點記錄 SEMI 狀態（如 ReadyToLoad）。

轉移即連線 (Transition as Connection): 透過 JSON 定義 Source 與 Target 節點的連線。

決策邏輯: 支援 FlowDecision，可依據 S6F11 帶來的 SVID 資料進行邏輯分叉（如：壓力檢測）。

3.2 階層化相關性 (Hierarchical Correlation)
系統必須自動維護以下關聯：

Foup Level: 管理 LoadPort 物理狀態機。

Lot Level: 繼承 Foup 的 LoadPortID，啟動多個 Wafer 流程。

Wafer Level: 綁定唯一的 WaferID，作為 IWorkflowRuntime 的恢復標記。

3.3 訊號恢復機制 (Signal Resuming)
使用 Bookmarks 模式。當訊號（Signal）到達時，Runtime 必須精確匹配 SignalName + CorrelationId。

4. 數據結構定義 (Data Schema)
4.1 流程配置文件 (Model_Config.json)
JSON

{
  "Model": "Etcher_X1",
  "Nodes": [
    { "Id": "N1", "Type": "UpdateSemiState", "Props": { "State": "InService" } },
    { "Id": "N2", "Type": "OnSignalReceived", "Props": { "Signal": "FOUP_PLACED" } }
  ],
  "Edges": [
    { "From": "N1", "To": "N2" },
    { "From": "N2", "To": "N3" }
  ]
}
5. 任務拆解 (Task Decomposition for AI Agent)
Module 1: 動態構建引擎 (Dynamic Factory)
Task 1.1: 實作 WorkflowBuilder 擴展，解析 JSON 中的 Nodes 與 Edges。

Task 1.2: 建立自定義 Activity 註冊表，支援 UpdateSemiState, FlowDecision, RunWorkflow 等類型。

Module 2: 運行時仲介 (Runtime Mediator)
Task 2.1: 實作 DispatchGemSignal 函式，呼叫 _workflowRuntime.TriggerWorkflowsAsync。

Task 2.2: 實作父子流程啟動器，支援 ParentId 的標記與變數傳遞。

Module 3: 標準化 SEMI 流程 (Standard Logic)
Task 3.1: 撰寫符合 E87 的 Foup Flowchart (C# DSL 模板)。

Task 3.2: 撰寫符合 E40 的 Lot Processing 交易流，包含 Abort 補償路徑。

6. 驗證與測試 (Acceptance Criteria)
配置化驗證: 透過修改 JSON 即可改變機台的狀態跳轉邏輯，且不需重新編譯。

追蹤驗證: 在 Elsa Studio 的 Execution Log 中，能透過 LotID 過濾出該批次所有 Wafer 的 Flowchart 執行路徑。

可靠性驗證: 模擬在高頻 S6F11 訊號下，Runtime 能正確找到對應的 CorrelationId 實例，無丟包現象。

後續行動建議： 這份 PRD 已具備讓開發 Agent 生成核心框架的所有資訊。您可以將此文件直接提供給 Agent，並要求其：

「請實作 Module 1 的動態解析邏輯，並確保能正確建立 Flowchart.Connections。」

「請實作 Module 2，使用 IWorkflowRuntime 進行帶有 CorrelationId 的訊號派發。 