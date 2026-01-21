# 架構設計：Elsa StateMachine 整合

## 1. 概述
本專案將 Elsa 3.0 工作流引擎整合至由 VB.NET 控制台應用程式託管的解決方案中。目標是利用可視化工作流來驅動半導體自動化邏輯 (SEMI E87, E40)，同時保持與現有 VB.NET 生態系統的相容性。

## 2. 解決方案結構

解決方案 `ElsaStateMachine.sln` 將包含以下專案：

### 2.1. ElsaStateMachine.Core (C# Class Library)
**職責**：核心領域邏輯、介面與 GEM 資料模型。
- **依賴**：無 (或極少量的工具類)。
- **組件**：
    - `Models`: `GemModelConfig` (設定模型), `GemSignal` (訊號模型), `SemiconductorState` (狀態模型)。
    - `Interfaces`: `IGemDecoder` (解碼器介面), `ISignalPublisher` (訊號發布介面)。
    - `Services`: `S6F11Decoder` (實作 `IGemDecoder`), `GemMessageBuilder`。

### 2.2. ElsaStateMachine.Workflows (C# Class Library)
**職責**：Elsa 特定的實作內容。
- **依賴**：`ElsaStateMachine.Core`, `Elsa.Workflows.Core`, `Elsa.CSharp`。
- **組件**：
    - `Activities`: `WaitGemEvent` (等待 GEM 事件), `UpdateSemiState` (更新半導體狀態)。
    - `Workflows`: `FoupWorkflow` (E87), `LotWorkflow` (E40), `WaferWorkflow` (Code-first 定義)。
    - `Services`: `ElsaSignalPublisher` (實作 `ISignalPublisher`)。

### 2.3. ElsaStateMachine.Host (VB.NET Console Application)
**職責**：執行檔進入點、依賴注入根目錄 (DI Root) 以及硬體/驅動程式模擬。
- **依賴**：`ElsaStateMachine.Core`, `ElsaStateMachine.Workflows`, `Elsa.Server.And.Client`。
- **組件**：
    - `Program.vb`: 主要進入點，Host Builder 設定。
    - `Drivers`: `MockDriver` (模擬 PLC/設備訊號)。

### 2.4. 關鍵組件 (新增)
#### Pending Signal Store (待處理訊號儲存庫)
- **目的**：處理競態條件 (Race Conditions)，即訊號 (例如 `JOB_COMPLETE`) 在工作流暫停於 `WaitGemEvent` 之前就到達的情況。
- **機制**：訊號會被緩衝在記憶體 (或 SQLite) 中。`WaitGemEvent` 在建立書籤 (Bookmark) 之前會先檢查此儲存庫。

## 3. 工作流架構 (狀態機模式)

工作流不使用線性的 Sequence，而是使用 Elsa 3 的 **Flowchart** 活動來明確模擬狀態機 (State Machines)。

### 3.1. 階層結構
- **Level 1: FoupWorkflow (E87)**
  - **狀態 (States)**: `ReadyToLoad` -> `FoupClamped` -> `ReadyToUnload`。
  - **動作 (Action)**: 進入 `FoupClamped` 時派發 `LotWorkflow`。
  - **轉換 (Transition)**: 等待以 `LotID` 關聯的 `JOB_COMPLETE` 訊號。

- **Level 2: LotWorkflow (E40)**
  - **狀態 (States)**: `Queued` -> `Processing` -> `Completed`。
  - **動作 (Action)**: 迭代晶圓清單 (Wafer List) 並派發 `WaferWorkflow` 實例。
  - **轉換 (Transition)**: 等待所有子晶圓工作流完成。

- **Level 3: WaferWorkflow**
  - **狀態 (States)**: `Ready` -> `Processing` -> `Processed`。
  - **轉換 (Transition)**: 等待硬體訊號 `WAFER_PROCESSED`。

## 4. 流程圖 (Process Flow Diagram)

```mermaid
sequenceDiagram
    participant Driver as MockDriver (驅動模擬)
    participant Mediator as SignalPublisher (訊號發布)
    participant Store as PendingStore (訊號暫存)
    participant Foup as FoupWorkflow (E87)
    participant Lot as LotWorkflow (E40)
    participant Wafer as WaferWorkflow

    %% 1. Foup 到達
    Driver->>Mediator: LOAD_REQUEST (Carrier A)
    Mediator->>Foup: 啟動 Workflow
    Foup->>Foup: 狀態: ReadyToLoad
    
    %% 2. 綁定與作業開始
    Driver->>Mediator: BIND (Carrier A)
    Mediator->>Foup: 恢復 (關聯: Carrier A)
    Foup->>Foup: 狀態: FoupClamped
    Foup->>Lot: 派發 LotWorkflow (Lot L-A)
    
    Lot->>Lot: 狀態: Processing
    Lot->>Wafer: 派發 WaferWorkflow (W1)
    
    %% 3. 晶圓處理 & 競態條件
    Driver->>Mediator: WAFER_COMPLETE (W1)
    Mediator->>Wafer: 恢復 (關聯: W1)
    
    %% 4. 作業完成
    Driver->>Mediator: JOB_COMPLETE (Lot L-A)
    Mediator->>Store: JOB_COMPLETE (若 Lot 忙碌則緩衝)
    Lot->>Mediator: 等待訊號
    Mediator->>Store: 消費 JOB_COMPLETE
    Lot->>Lot: 狀態: Completed
    
    %% 5. Foup 卸載
    Lot-->>Foup: 訊號: JOB_COMPLETE
    Foup->>Foup: 狀態: ReadyToUnload
```

## 5. 關鍵設計決策

-   **明確的狀態機 (Explicit State Machine)**: 使用 Elsa Flowchart 將工作流視覺化為狀態圖 (節點) 與轉換 (連接)，提供清晰的流程生命週期。
-   **關聯策略 (Correlation Strategy)**:
    -   Level 1: `CarrierID`
    -   Level 2: `LotID`
    -   Level 3: `WaferID`
-   **待處理訊號儲存庫 (Pending Signal Store)**: 可靠性的關鍵。允許非同步硬體訊號被「捕捉」，即使工作流當下並未在監聽也能處理。
-   **混合宿主 (Hybrid Host)**: 邏輯在 C# DSL 中，但宿主在 VB.NET 中，以滿足專案需求。
