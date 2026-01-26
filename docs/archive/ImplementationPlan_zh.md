# 實作計畫 - Elsa StateMachine (PRD Revision 2)

## 目標描述
使用 Elsa 3 實作一個高可靠性的半導體設備控制系統。該系統確保從 LoadPort (Level 1) 到 Lot (Level 2) 再到 Wafer (Level 3) 的可追溯性，透過 Pending Signal Store (待處理訊號儲存庫) 處理競態條件 (Race Conditions)，並嚴格遵守 SEMI E87/E40 標準。

## 需要使用者審閱
> [!IMPORTANT]
> - **關聯策略 (Correlation Strategy)**：訊號將使用 `CorrelationID` (例如：CarrierID, LotID, WaferID) 進行關聯。請確保 Host 驅動程式能從 S6F11 訊息中提取此 ID。
> - **持久化 (Persistence)**：新的 `PendingSignals` 實體將被新增至 SQLite 資料庫。

## 變更計畫

### 模組 1: Metadata 定義
#### [修改] [GemModelConfig.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Models/GemModelConfig.cs)
- 更新模型以支援 `CEID` -> `SignalName` 和 `SVID` -> `KeyName` 的映射。
- 新增支援定義此訊息中的哪個參數作為 `CorrelationID`。

#### [修改] [S6F11Decoder.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Services/S6F11Decoder.cs)
- 增強解碼邏輯，根據設定提取 `CorrelationID`。
- 將巢狀的 SECS Lists 扁平化為語意化的 `GemSignal` 物件。

### 模組 2: 工作流執行時中介者 (Runtime Mediator)
#### [新增] [PendingSignalStore.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Services/PendingSignalStore.cs)
- 記憶體內 (或 SQLite 支援) 的儲存庫，用於保留在工作流準備好之前到達的訊號。
- 方法：`AddAsync`, `ConsumeAsync(correlationId, signalName)`。

#### [修改] [ElsaSignalPublisher.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Services/ElsaSignalPublisher.cs)
- 邏輯變更：
    1.  嘗試使用 `CorrelationID` 觸發相應的現有工作流。
    2.  如果沒有工作流恢復，將訊號存入 `PendingSignalStore`。

### 模組 3: 父子工作流 (C# DSL) [已完成]
#### [新增] [FoupWorkflow.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Workflows/FoupWorkflow.cs)
- **Level 1**: 管理實體載具狀態 (E87)。
- 事件：`CARRIER_ID_READ`, `SLOT_MAP_READ`。
- 動作：驗證成功後生成 `LotWorkflow`。

#### [新增] [LotWorkflow.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Workflows/LotWorkflow.cs)
- **Level 2**: 管理作業 (E40)。
- 動作：迭代晶圓並生成 `WaferWorkflow` 實例 (使用 `DispatchWorkflow` 活動)。

#### [新增] [WaferWorkflow.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Workflows/WaferWorkflow.cs)
- **Level 3**: 事務性原子操作 (移動, 處理)。
- 由 `WaferID` 進行關聯。

### 模組 4: SEMI 標準活動庫
#### [修改] [WaitGemEvent.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Activities/WaitGemEvent.cs)
- 新增 `CorrelationId` 輸入參數。
- 執行邏輯：
    1.  檢查 `PendingSignalStore` 是否有現有匹配。
    2.  若找到，立即恢復。
    3.  若無，建立帶有 `CorrelationID` 的書籤。

#### [修改] [UpdateSemiState.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Activities/UpdateSemiState.cs)
- 更新邏輯以處理階層式狀態更新 (Foup/Lot/Wafer)。

## 驗證計畫

### 自動化測試
- **單元測試**：驗證 `PendingSignalStore` 邏輯 (新增/消費)。
- **單元測試**：驗證 `S6F11Decoder` 正確提取 `CorrelationID`。

### 手動驗證
1.  **競態條件測試 (Race Condition Test)**：
    -   在工作流到達 `WaitGemEvent` 步驟 *之前* 發送 `WAFER_ARRIVED` 訊號。
    -   驗證訊號被儲存。
    -   推進工作流。驗證它自動消費待處理訊號並繼續執行，無阻塞。
2.  **階層測試 (Hierarchy Test)**：
    -   觸發 `FoupWorkflow`。
    -   驗證它啟動 `LotWorkflow`。
    -   驗證 `LotWorkflow` 啟動多個 `WaferWorkflow` 實例。
3.  **關聯測試 (Correlation Test)**：
    -   啟動兩個 WaferWorkflows (W01, W02)。
    -   發送 W02 的訊號。
    -   驗證只有 W02 恢復執行。
