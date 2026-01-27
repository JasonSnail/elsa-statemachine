# Elsa StateMachine 事件驅動機制詳解

本文件詳細說明 ElsaStateMachine 如何透過 SECS/GEM 訊息觸發 Workflow 與 Activity 的運作機制。

## 架構概觀

系統採用 **事件驅動 (Event-Driven)** 架構，流程如下：

```mermaid
sequenceDiagram
    participant Equipment as Driver/Equipment
    participant Service as GemMessageService
    participant Router as EventRouter
    participant Publisher as ElsaSignalPublisher
    participant Store as PendingSignalStore
    participant Elsa as Elsa Runtime
    participant WF as Workflow (FoupWorkflow)

    Equipment->>Service: Send SECS Message (S6F11)
    Note right of Service: Decode to GemSignal
    Service->>Router: RouteAsync(Signal)
    Note right of Router: Determine Target Layer (e.g., Material)
    Router->>Publisher: PublishSignalAsync()
    Publisher->>Store: 1. AddAsync (Store-First)
    Publisher->>Elsa: 2. Send Stimulus (WaitGemEvent)
    Elsa->>WF: 3. Resume/Start Workflow
```

## 核心元件詳解

### 1. 訊息接收 (GemMessageService)
- **類型**: `BackgroundService`
- **職責**: 
  - 運行於獨立執行緒，持續監聽 `_messageChannel`。
  - 使用 `IGemDecoder` 將原始 SECS 二進位資料解碼為 `GemSignal` 物件。
  - `GemSignal` 包含關鍵資訊：`EventName`, `CorrelationId`, `Data` (Dictionary)。

### 2. 訊號路由 (EventRouter)
- **職責**: 根據 CEID (Collection Event ID) 將訊號分派給正確的 Workflow 層級。
- **路由邏輯**:
  - `0-999`: **Equipment Layer** (Singleton, equipment-wide state)
  - `1000-1999`: **Material Layer** (Per Carrier, e.g., FoupWorkflow)
  - `2000-2999`: **Processing Layer** (Per Lot, e.g., LotWorkflow)
  - `3000-3999`: **Wafer Layer** (Per Wafer)

### 3. 訊號發布 (ElsaSignalPublisher)
- **職責**: 連接應用程式邏輯與 Elsa 工作流引擎。
- **Store-First Pattern**:
  - 為了防止 Race Condition（當 Workflow 尚未準備好接收訊號時），所有訊號會先被存入 `PendingSignalStore`。
- **Stimulus 發送**:
  - 使用 Elsa 的 `IStimulusSender` 發送刺激 (Stimulus)。
  - **ActivityType**: `WaitGemEvent`
  - **Payload**: 包含 Signal Name 與 Correlation ID。

### 4. Workflow 響應 (WaitGemEvent Activity)
- **職責**: 在 Workflow 中暫停執行，等待特定訊號。
- **機制**:
  - 當 Elsa Runtime 收到 Stimulus 時，會查找所有掛起 (Suspended) 且 Bookmark 匹配的 Workflow Instance。
  - 匹配條件：`SignalName` 相同 **且** `CorrelationId` 相同 (或為 null)。
  - 喚醒後，Activity 輸出的 `Result` 包含 SECS 訊息的詳細 Data。

## 程式碼與配置範例

### Workflow 定義 (C#)
```csharp
// FoupWorkflow.cs
// 定義一個等待節點，當收到 "LOAD_REQUEST" 時繼續執行
new WaitGemEvent
{
     SignalName = new("LOAD_REQUEST"), 
     Result = new Output<object>(payload)
}
```

### 路由配置 (EventRouter.cs)
```csharp
// CEID 1000-1999 路由至 FoupWorkflow
private static readonly EventRouteInfo MaterialRoute = new()
{
    TargetLayer = "Material",
    WorkflowDefinitionId = "FoupWorkflow",
    CorrelationIdParameter = "CarrierID", // 自動從 Data 提取 CarrierID 作為關聯鍵
    SemiStandard = "E87"
};
```

## 常見問題

**Q: 如果 Workflow 還沒啟動，收到訊號會發生什麼？**
A: 如果是起始訊號（如 `LOAD_REQUEST`），Elsa Runtime 會根據 `WorkflowDefinition` 自動啟動一個新的實例。如果是非起始訊號且找不到匹配的實例，該訊號會保留在 `PendingSignalStore` 或被忽略（視配置而定）。

**Q: 如何處理高併發訊息？**
A: `GemMessageService` 使用 `Channel<T>` (Unbounded) 作為緩衝，確保解碼與路由過程不會阻塞通訊驅動程式的接收執行緒。
