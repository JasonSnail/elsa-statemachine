# Hybrid Architecture Plan: Elsa Orchestration + Stateless Domain Logic

## 1. 架構概述 (Architecture Overview)

本計畫旨在重構現有 Elsa StateMachine 解決方案，採用 **「混合式架構 (Hybrid Architecture)」**。
- **Elsa Workflows**: 專注於長流程編排 (Orchestration)、非同步等待 (Wait Signal) 與持久化 (Persistence)。
- **Stateless (.NET Library)**: 專注於微觀領域邏輯 (Domain Logic)、SEMI 標準合規性驗證 (Compliance Check) 與狀態轉換 (State Transition)。

### 核心價值
1. **合規性 (Compliance)**: 透過代碼強制執行 SEMI E87/E40/E94 的狀態轉換表，防止非法操作。
2. **可測試性 (Testability)**: 核心狀態機可脫離 Elsa 進行單元測試。
3. **可視化 (Visibility)**: 透過 Elsa Flowchart 仍能看見高層次流程狀態。

---

## 2. 解決方案重構 (Solution Refactoring)

### 2.1 新增 NuGet 依賴
在 `ElsaStateMachine.Core` 專案中引入：
- `Stateless` (最新穩定版)

### 2.2 專案結構調整
在 `ElsaStateMachine.Core` 中建立 `StateMachines` 目錄，封裝所有 SEMI 標準邏輯：

```text
ElsaStateMachine.Core/
├── StateMachines/
│   ├── Base/
│   │   └── SemiStateMachineBase.cs    (通用基底類別)
│   ├── E9_Equip/
│   │   ├── E9EquipStateMachine.cs
│   │   └── E9Types.cs
│   ├── E87_Carrier/
│   │   ├── CarrierStateMachine.cs     (CMS, 含 AccessMode 屬性)
│   │   └── E87Types.cs
│   ├── E40_ProcessJob/
│   │   ├── ProcessJobStateMachine.cs  (PJS)
│   │   └── E40Types.cs
│   ├── E94_ControlJob/
│   │   ├── ControlJobStateMachine.cs  (CJS)
│   │   └── E94Types.cs
│   └── E90_Substrate/
│       ├── SubstrateStateMachine.cs   (STS)
│       └── E90Types.cs
└── Services/
    └── Domain/
        ├── CarrierDomainService.cs    (封裝 E87 操作)
        ├── JobDomainService.cs        (封裝 E40/E94 操作)
        └── WaferDomainService.cs      (封裝 E90 操作)
```

> [!NOTE]
> **E87 Access Mode**: 以 `CarrierStateMachine.AccessMode` 屬性實作，而非獨立狀態機。
> **E9 Equipment**: 目前只實作 StateMachine，無對應 DomainService（機台狀態由 Host 直接管理）。

---

## 3. SEMI 狀態機設計詳解 (State Machine Design)

### 3.1 SEMI E9 (Equipment Status)
負責管理機台的整體狀態。
*   **States**: `Idle`, `Setup`, `Ready`, `Executing`, `Maintenance`, `Fault`
*   **Hierarchical**:
    *   `Operational` (Parent)
        *   `Idle`, `Executing`, `Ready`

### 3.2 SEMI E87 (Carrier Management - CMS)
負責 Carrier (FOUP) 的生命週期與傳送。
*   **ID**: `CarrierID`
*   **States (Main)**:
    *   `IdNotRead` -> `WaitingForHostId` -> `IdVerification`
    *   `SlotMapVerification` -> `NotAccessed` -> `InAccess` -> `CarrierComplete`
    *   `LoadComplete` -> `UnloadComplete`
*   **Parallel States (Access Mode)**:
    *   `Manual` / `Auto`
*   **Key Transitions**:
    *   `Bind` (Assigns ID)
    *   `ProceedWithCarrier` (Starts Processing)
    *   `CancelCarrier` (Global Interrupt)

### 3.3 SEMI E40 (Process Job - PJS)
負責具體的製程任務。
*   **ID**: `ProcessJobID`
*   **States**:
    *   `Creating` -> `Queued` -> `SettingUp` -> `Processing` -> `ProcessComplete`
    *   `Pausing` / `Paused`
    *   `Stopping` / `Aborting`
*   **Features**: 需要支援 `Pause` / `Resume` / `Abort` 操作。

### 3.4 SEMI E94 (Control Job - CJS)
負責協調多個 Process Job 與 Carrier。
*   **ID**: `ControlJobID`
*   **States**:
    *   `Queued`, `Selected`, `Executing`, `Completed`
*   **Relationship**: 一個 CJ 可以包含多個 PJ。

### 3.5 SEMI E90 (Substrate Tracking - STS)
負責單片 Wafer 的追蹤。
*   **States**:
    *   `AtSource`, `AtWork`, `AtDestination`
    *   `Processing`, `Processed`, `NeedProcessing`

---

## 4. 整合模式 (Integration Pattern)

### 4.1 Persistence Strategy (持久化策略)
Stateless 物件是瞬態的 (Transient)，每次操作都會重新建立。
*   **Domain Model**: 狀態儲存於 Domain Entity (如 `Carrier`, `ProcessJob`, `Wafer`)
*   **Repository**: 透過 `ICarrierRepository`, `IJobRepository` 等存取資料
*   **Hydration**: Domain Service 讀取 Entity，使用 `CurrentState` 建構 StateMachine

> [!WARNING]
> **目前實作使用 In-Memory Repository**，資料僅存於記憶體。
> - 適用於開發與單元測試
> - **不適用於多容器/多進程部署**
> - 生產環境應替換為 EF Core Repository

### 4.2 Activity Design (Activity 設計)
Activity 不再包含業務邏輯，轉變為 **"Command Executor"**，呼叫封裝好的 Domain Service 方法。

**重構後範例: `E87_BindCarrier`**
```csharp
protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
{
    var carrierId = CarrierId.Get(context);
    var domainService = context.GetRequiredService<CarrierDomainService>();
    
    // 呼叫封裝的業務方法（自動處理狀態推進）
    await domainService.BindCarrierAsync(carrierId, context.CancellationToken);
}
```

---

## 5. 實作任務清單 (Implementation Checklist)

### Phase 1: 基礎建設 (Infrastructure) ✅
- [x] 安裝 `Stateless` NuGet 套件至 Core 專案
- [x] 建立 `SemiStateMachineBase` 基底類別
- [x] 實作狀態持久化/恢復機制 (hydrator - in `CarrierDomainService`)

### Phase 2: E87 Carrier Management 重構 ✅
- [x] 定義 `E87States` Enum 與 `E87Triggers` Enum
- [x] 實作 `CarrierStateMachine` (包含 AccessMode 平行狀態邏輯)
- [x] 撰寫 `CarrierStateMachine` 單元測試 (Unit Tests)
- [x] 建立 `CarrierDomainService` 封裝 DB 操作
- [x] 重構 Elsa Activities (`Bind`, `Proceed`, `Cancel`) 改用 DomainService

### Phase 3: E40 Process Job 重構 ✅
- [x] 定義 `E40States` 與 `E40Triggers`
- [x] 實作 `ProcessJobStateMachine`
- [x] 處理 `Pause`/`Resume` 複雜邏輯
- [x] 整合至 Elsa `ProcessJobWorkflow` (Activities implemented)

### Phase 4: E90 & E94 擴充 ✅
- [x] 實作 `E90_SubstrateStateMachine` (Wafer Tracking)
- [x] 實作 `E94_ControlJobStateMachine`
- [x] 驗證 CJ 與 PJ 的連動關係

### Phase 5: 驗證與測試 ✅
- [x] 整合測試：Elsa Workflow 驅動 Stateless
- [x] 驗證 403 異常處理 (Illegal State Transition Exception confirmed)
- [x] 更新 MockDriver 以支援新的狀態模型 (Verified no legacy deps)
