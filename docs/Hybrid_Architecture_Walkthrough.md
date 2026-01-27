# Elsa StateMachine Hybrid Architecture Refactoring Walkthrough

## 概述
本專案已成功從「Elsa Flowchart 驅動的狀態機」轉型為 **「Stateless 驅動的領域邏輯 + Elsa 編排流程」** 混合式架構。此變更顯著提升了 SEMI 標準 (E87/E40/E94/E90) 的合規性與測試覆蓋率。

## 主要變更

### 1. 引入 Stateless 庫
移除了自定義的 JSON 狀態機配置，改用 C# 強型別狀態機：
*   **SEMI E9 (Equipment)**: `E9EquipStateMachine.cs`
*   **SEMI E87 (Carrier)**: `CarrierStateMachine.cs` (含 Access Mode 邏輯)
*   **SEMI E40 (Process Job)**: `ProcessJobStateMachine.cs`
*   **SEMI E94 (Control Job)**: `ControlJobStateMachine.cs`
*   **SEMI E90 (Wafer)**: `SubstrateStateMachine.cs`

### 2. Domain Services 層
建立了 `ElsaStateMachine.Core/Services/Domain` 包，透過 Repository 模式管理狀態持久化。
*   `CarrierDomainService`: 管理 Carrier 生命周期。
*   `JobDomainService`: 同時管理 Control Job 與 Process Job 的關聯。
*   `WaferDomainService`: 追蹤 Wafer 位置與狀態。

### 3. Elsa Activities 重構
Workflow 不再直接操作 DB 欄位，而是透過語意化的 Activity 呼叫 Domain Service：
*   **E87**: `BindCarrier`, `ProceedWithCarrier`, `CancelCarrier`, `SetAccessMode`
*   **E94/E40**: `CreateControlJob`, `RunControlJob`, `PauseControlJob`, `ResumeControlJob`, `CreateProcessJob`
*   **E90**: `TrackWafer`, `UpdateWaferState`

### 4. 移除舊資產
*   已移除 `Equipment_StateMachine.json` 與 `Foup_Workflow.json`。

## 驗證結果

### 單元測試
執行了 76 個單元測試，全數通過：
```bash
Test summary: total: 76, failed: 0, succeeded: 76
```
測試覆蓋了：
*   Carrier Arrival -> ID Read -> Bind -> Proceed 流程。
*   Control Job Select -> Run -> Pause -> Resume 流程。
*   Wafer Transfer & Processing 流程。
*   異常狀態轉換防護 (Illegal State Transition)。

### 編譯狀態
Server 與 Host 專案皆編譯成功，相依性正確。

## 架構改進 (2026-01-26)

基於審視報告，已完成以下改進：

### 程式碼改進
1.  **移除 Activity 中的 try-catch 多步驟觸發**: `BindCarrier` 改用 `BindCarrierAsync()` 封裝業務邏輯
2.  **新增狀態查詢方法**: 所有 Domain Service 都增加了 `GetCurrentStateAsync()`，方便 Workflow 分支決策
3.  **實作 CJ->PJ Cascade**: `JobDomainService.StopControlJobWithCascadeAsync()` 可停止 CJ 並級聯停止所有 PJ

### 文件改進
1.  修正專案結構圖，移除不存在的 `AccessModeStateMachine.cs`
2.  新增 E9 Equipment 說明（僅有 StateMachine，無 DomainService）
3.  更新持久化策略描述，反映實際 Repository 實作
4.  加入 **In-Memory Repository 限制警告**

## 下一步建議
1.  **Workflow Design**: 使用 Elsa Studio 設計新的 Flowchart，利用新建立的 Activity。
2.  **DB Migration**: 將 In-Memory Repository 替換為 EF Core 實作。
3.  **E2E Testing**: 執行完整的 Host 整合測試。

## E40 Process Job Material Tracking 增強 (2026-01-28)

根據使用需求，增強了 `ProcessJob` 與 `Wafer` 的關聯追蹤能力。

### 新增功能
**MaterialList 自動填入**
- 在建立 `ProcessJob` 時，`JobDomainService` 會自動查詢 Carrier 內的 Wafer。
- 將 Wafer ID 列表自動填入 `ProcessJob.MaterialList`。

### 程式碼範例
```csharp
// 建立 PJ 時，自動關聯 Carrier 中的 Wafers
var pj = await jobService.CreateProcessJobAsync("PJ-001", "CJ-001", "RECIPE-A");

// 結果: pj.MaterialList 包含 ["W-001", "W-002", "W-003"]
```

---

## Legacy Global State Integration (2026-01-28)

針對 Host VB.NET 遺留的全域變數與業務邏輯，採用 **Service Facade Pattern** 進行整合。

### 核心設計
1. **Core 層**: 定義 `ILegacyService` 介面 (C#)，描述業務意圖。
2. **Host 層**: 實作 `LegacyServiceFacade` (VB.NET)，封裝 `SyncLock` 與 `GlobalVariables` 存取。
3. **Workflows 層**: 使用 `ILegacyService` 開發 Activity，完全解耦。

### 範例
```vb
' Host (VB.NET): 封裝髒活
Public Sub IncrementProductionCount(lotId As String) Implements ILegacyService.IncrementProductionCount
    SyncLock _lock
        GlobalVariables.ProductionCount += 1
        ' ... 更新 UI 或 Legacy Dashboard
    End SyncLock
End Sub
```

```csharp
// Workflow (C# Activity): 乾淨呼叫
legacyService.IncrementProductionCount(lotId);
```

---

## E90 Wafer Location Tracking 擴充 (2026-01-26)

### 新增功能
1.  **位置追蹤**: `Wafer` 模型新增 `CurrentLocation`, `PreviousLocation`, `LocationHistory`
2.  **歷史記錄**: `WaferLocationRecord` 記錄每次移動的時間、來源、目標、Trigger 與 Recipe
3.  **新增 Activities**: `TransferWafer`, `GetWaferLocation`, `GetWaferHistory`

### 使用方式
```csharp
// 建立 Wafer (初始位置: FOUP Slot)
await waferService.CreateOrGetWaferAsync("W-001", "FOUP-001", 1);

// 轉移並追蹤位置
await waferService.TransferWaferAsync("W-001", "Robot1", E90Trigger.TransferIn);
await waferService.TransferWaferAsync("W-001", "PM1", E90Trigger.StartProcess, recipe: "RECIPE-ETCH");
await waferService.TransferWaferAsync("W-001", "Robot1", E90Trigger.CompleteProcess);
await waferService.TransferWaferAsync("W-001", "FOUP-001:Slot1", E90Trigger.TransferOut);

// 查詢歷史
var history = await waferService.GetLocationHistoryAsync("W-001");
```

> 📖 詳細文件請參考: [`E90_Wafer_Tracking_Guide.md`](E90_Wafer_Tracking_Guide.md)

---

## MockDriver 整合測試

### Domain-based 模擬方法
| 方法 | 功能 |
|------|------|
| `SimulateCarrierArrivalAndBind()` | 模擬 FOUP 到達並 Bind |
| `SimulateControlJobLifecycle()` | 建立並啟動 CJ |
| `SimulateProcessJobStart()` | 建立並啟動 PJ |
| `SimulateWaferProcess()` | 模擬單片 Wafer 完整製程 |
| `SimulateFullProductionCycle()` | 一鍵模擬完整生產週期 |

### 測試執行
```bash
# 執行所有測試
dotnet test ElsaStateMachine.Tests/

# 執行特定測試
dotnet test --filter "FullyQualifiedName~ProductionScenarioTests"
dotnet test --filter "FullyQualifiedName~WaferLocationTrackingTests"
```

### 驗證結果
```
Test summary: total: 84, failed: 0, succeeded: 84
```
