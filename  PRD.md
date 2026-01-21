PRD: Semiconductor Tool Automation Workflow Engine (TAP-Elsa3 Integration)

0. 前言
不能使用 Elsa 2 所有功能，只能使用 Elsa 3 的功能。
legacy VB.NET (.NET 8) console application integrated with Elsa 3.0. The application serves as the Workflow Server and Activity Provider, wrapping your Business Logic.

1. 專案概述 (Project Overview)
本專案旨在將 Elsa 3 Workflow Engine 整合進半導體 TAP (Tool Automation Program) 架構。透過工作流解耦硬體控制邏輯，實現符合 SEMI 標準 (E30, E40, E87, E90, E94) 的機台自動化控制，並支援多機型配置化開發。

2. 核心架構 (System Architecture)
2.1 層級定義
Workflow Layer (Elsa 3): 負責高階業務邏輯、狀態機轉換與異常處理 (Error Recovery)。

Mediator Layer (TAP Core): 處理 SECS/GEM 報文解碼 (S6F11)、Metadata 映射與 Signal 派發。

Driver Layer: 負責與 PLC/Robot/Sensors 的實體通訊。

3. 技術規格 (Technical Specifications)
3.1 SEMI 狀態機管理
必須實作以下物件的生命週期管理：

Carrier (E87): OutOfService, InService, TransferReady, Reserved.

Process Job (E40): Queued, SettingUp, Processing, Completed.

Control Job (E94): Waiting, Executing, Paused.

3.2 數據合約 (Data Contract)
所有來自 S6F11 的數據必須轉換為 Semantic Signal (語義化訊號)。

元數據結構 (Metadata Schema)
JSON

{
  "CEID": 1005,
  "SignalName": "WAFER_PICKED",
  "Parameters": [
    { "SVID": 201, "Key": "RobotArmID", "Type": "String" },
    { "SVID": 205, "Key": "SourceSlot", "Type": "Int" }
  ]
}
4. 關鍵功能需求 (Functional Requirements)
4.1 動態 GEM 配置 (Configuration-Driven)
S2F33/35/37 自動化: 啟動時根據 JSON 定義自動完成 Report Define、Link 與 Enable。

動態解碼: S6F11 進來時，自動根據映射表將 ReportIDs -> SVIDs 轉為 Key/Value 字典。

4.2 交易式工作流 (Transaction Flow)
原子性: 每個動作（如 MoveWafer）必須包含 Execute -> WaitSignal -> Verify。

補償機制 (Compensation): 發生 Alarm 時，Workflow 必須能觸發對應的 Rollback 流程。

4.3 高可測試性 (Testability)
Mock Driver: 提供模擬 SECS 訊號的注入介面。

Visual Tracking: 利用 Elsa 3 Dashboard 即時觀察 Wafer 在 State Machine 中的位置。

5. 實作任務拆解 (Task Decomposition for AI Agent)
Module 1: Metadata & Configuration Engine
Task 1.1: 設計 GemModelConfig 類別，支援從 JSON 載入 CEID/RPTID/SVID 映射。

Task 1.2: 實作 GemMessageBuilder，將配置轉為 S2F33/S2F35 SECS 報文。

Module 2: Signal Dispatcher (The Mediator)
Task 2.1: 實作 S6F11_Decoder，解析嵌套的 SECS List 並根據 Metadata 轉為 Dictionary<string, object>。

Task 2.2: 實作 ElsaSignalPublisher，將解碼後的數據透過 IWorkflowDispatcher 送入 Workflow。

Module 3: Elsa 3 Custom Activity Library
Task 3.1: 實作 WaitGemEvent Activity：支援非同步等待特定語義訊號。

Task 3.2: 實作 UpdateSemiState Activity：更新內部狀態機並同步 SVID 到 Host。

Module 4: State Machine Workflows
用C# flow as code first 實作
Task 4.1: 定義 E87 Carrier 狀態機。
Task 4.2: 定義 E40 Lot Processing 交易流程。

6. 驗證標準 (Acceptance Criteria)
機型切換測試: 更換 JSON 設定檔後，S6F11 能正確解析出不同機型的 SVID Key。

狀態機合規測試: 嘗試在 OutOfService 狀態下觸發 LOAD 訊號，系統應拒絕或進入 Error 分支。

視覺化追蹤測試: 在 Elsa Studio 能看到 Lot 在每個 Step 的變數值（如 SVID 數據）。

後續建議： 您可以直接將此 PRD 提供給開發 Agent，並要求其：

「請根據 Module 1 實作 GemModelConfig 與對應的 JSON 解析邏輯。」

「請根據 Module 2 實作 S6F11 的動態解碼器，並確保它能處理多層次的 Report 結構。」

「請根據 Module 3 實作 WaitGemEvent Activity 與 UpdateSemiState Activity。」

「請根據 Module 4 實作 E87 Carrier 狀態機與 E40 Lot Processing 交易流程。」

------ revision 2 ----
1. 產品願景 (Product Vision)
建立一個高可靠性、配置化的半導體機台控制系統，透過 Elsa 3 Workflow Runtime 取代傳統硬編碼狀態機。實現從 LoadPort 到 Wafer 的全鏈路追蹤，並符合 SEMI 標準 (E30, E40, E87) 的嚴格邏輯。

2. 系統架構 (System Architecture)
2.1 核心分層
Workflow Logic (Elsa 3): 定義 Foup/Lot/Wafer 的業務流程與 State Machine。

Runtime Mediator: 使用 IWorkflowRuntime 進行精準的 Bookmark 恢復與實例管理。

GEM/TAP Bridge: 負責 S6F11 的動態 Decode 並透過 Metadata 映射產生語義化 Signal。

3. 關鍵技術規格 (Technical Specifications)
3.1 階層式數據追蹤 (Traceability Hierarchy)
系統必須支援以下 ID 的鏈鎖關係與相關性綁定：

Level 1: Foup (LoadPortID): 負責物理載具狀態機。

Level 2: Lot (LotID): 負責 Job 參數驗證與子流程派發。

Level 3: Wafer (WaferID): 負責單片原子操作。

3.2 Signal 路由與相關性 (Correlation)
所有 Signal 必須攜帶 CorrelationID (通常為 WaferID)。

使用 IWorkflowRuntime.TriggerWorkflowsAsync 根據 Bookmark + CorrelationID 進行恢復。

3.3 訊號早到處理 (Race Condition Handling)
機制： 當 S6F11 到達但 Workflow 尚未建立 Bookmark 時，系統須將 Signal 存入 Pending Signal Store，並在 Workflow 進入該節點時自動檢索。

4. 任務拆解 (Task Decomposition for AI Agent)
Module 1: Metadata Definition (不同機型差異化)
Task 1.1: 實作機型配置 JSON Parser，定義 CEID -> SignalName 與 SVID -> KeyName 的映射。

Task 1.2: 實作 S6F11_Decoder，根據配置將 SECS 階層數據扁平化為 Dictionary<string, object>。

Module 2: Workflow Runtime Mediator
Task 2.1: 實作 GemSignalDispatcher 使用 IWorkflowRuntime 觸發工作流。

Task 2.2: 實作 Pending Signal Store 邏輯，處理訊號與工作流進度的時序不一致問題。

Module 3: Parent-Child Workflow (C# DSL)
Task 3.1: 實作 FoupWorkflow (State Machine)，負責監控 LoadPort 事件。

Task 3.2: 實作 LotWorkflow (Sequential)，使用 RunWorkflow 異步啟動多個 Wafer 任務。

Task 3.3: 實作 WaferWorkflow (Transactional)，封裝 Robot Move 與 Chamber Process。

Module 4: SEMI Standard Activity Library
Task 4.1: 實作 UpdateSemiState Activity：同步更新內部變數與外部 SVID。

Task 4.2: 實作 WaitGemEvent Activity：封裝 Bookmark 邏輯，支援從 Input 直接獲取 SVID 資料。

5. 數據流與交互 (Sequence Definition)
GEM Bridge 接收到 S6F11 (CEID: 5001, WaferID: W01)。

Decoder 查找配置，將其轉為 Signal: "WAFER_PICK_DONE", ID: "W01"。

Dispatcher 調用 IWorkflowRuntime.TriggerWorkflowsAsync。

Workflow Engine 尋找 CorrelationID == "W01" 的掛起實例並 Resume。

Elsa Studio Dashboard 即時更新該 Wafer 流程至下一個節點。

6. 驗證標準 (Acceptance Criteria)
高可測試性： 可透過傳入模擬的 CorrelationID 數據，在不開啟硬體驅動的情況下跑完完整的 Lot 流程。

追蹤準確性： 系統必須能同時處理不同 LoadPort 的 FOUP，且 Signal 不會發生交叉誤觸。

合規性： 所有的狀態轉移必須符合預定義的 SEMI E30/E87 狀態矩陣。