# Architecture Design: Elsa StateMachine Integration

## 1. Overview
This project integrates Elsa 3.0 Workflow Engine into a solution hosted by a VB.NET Console Application. The goal is to drive semiconductor automation logic (SEMI E87, E40) using visual workflows while maintaining compatibility with the existing VB.NET ecosystem.

## 2. Solution Structure

The solution `ElsaStateMachine.sln` will consist of the following projects:

### 2.1. ElsaStateMachine.Core (C# Class Library)
**Responsibility**: Core domain logic, interfaces, and GEM data models.
- **Dependencies**: None (or minimal utilities).
- **Components**:
    - `Models`: `GemModelConfig`, `GemSignal`, `SemiconductorState`.
    - `Interfaces`: `IGemDecoder`, `ISignalPublisher`.
    - `Services`: `S6F11Decoder` (Implements `IGemDecoder`), `GemMessageBuilder`.

### 2.2. ElsaStateMachine.Workflows (C# Class Library)
**Responsibility**: Elsa-specific implementations.
- **Dependencies**: `ElsaStateMachine.Core`, `Elsa.Workflows.Core`, `Elsa.CSharp`.
- **Components**:
    - `Activities`: `WaitGemEvent`, `UpdateSemiState`.
    - `Workflows`: `CarrierE87Workflow`, `ProcessJobE40Workflow` (Code-first definitions).
    - `Services`: `ElsaSignalPublisher` (Implements `ISignalPublisher`).

### 2.3. ElsaStateMachine.Server (C# Class Library) ⭐ NEW
**Responsibility**: Elsa 配置封裝，解決 VB.NET lambda 語法與 Elsa 擴充方法不相容問題。
- **Dependencies**: `ElsaStateMachine.Core`, `ElsaStateMachine.Workflows`, `Elsa.*` packages.
- **Components**:
    - `ElsaServerConfiguration.cs`: 提供 `AddElsaServer()` 擴充方法。
- **Key Feature**: 將複雜的 Elsa 配置邏輯封裝在 C# 中，VB.NET 只需一行調用。

### 2.4. ElsaStateMachine.Host (VB.NET Console Application)
**Responsibility**: The executable entry point, dependency injection root, and hardware/driver simulation.
- **Dependencies**: `ElsaStateMachine.Core`, `ElsaStateMachine.Workflows`, `ElsaStateMachine.Server`.
- **Components**:
    - `Program.vb`: Main entry point, Host Builder configuration.
    - `Drivers`: `MockDriver` (Simulates PLC/equipment signals).

### 2.4. Key Components (New)
#### Pending Signal Store
- **Purpose**: Handles race conditions where a signal (e.g., `JOB_COMPLETE`) arrives before the workflow is suspended at `WaitGemEvent`.
- **Mechanism**: Signals are buffered in memory (or SQLite). `WaitGemEvent` checks this store before creating a bookmark.

## 3. Workflow Architecture (State Machine Pattern)

Instead of a linear Sequence, workflows are implemented using Elsa 3's **Flowchart** activity to explicitly model State Machines.

### 3.1. Hierarchical Structure
- **Level 1: FoupWorkflow (E87)**
  - **States**: `ReadyToLoad` -> `FoupClamped` -> `ReadyToUnload`.
  - **Action**: Dispatches `LotWorkflow` upon entering `FoupClamped`.
  - **Transition**: Waits for `JOB_COMPLETE` correlated by `LotID`.

- **Level 2: LotWorkflow (E40)**
  - **States**: `Queued` -> `Processing` -> `Completed`.
  - **Action**: Iterates Wafer List and dispatches `WaferWorkflow` instances.
  - **Transition**: Waits for completion of all child Wafer workflows.

- **Level 3: WaferWorkflow**
  - **States**: `Ready` -> `Processing` -> `Processed`.
  - **Transition**: Waits for hardware signal `WAFER_PROCESSED`.

## 4. Process Flow Diagram

```mermaid
sequenceDiagram
    participant Driver as MockDriver
    participant Mediator as SignalPublisher
    participant Store as PendingStore
    participant Foup as FoupWorkflow (E87)
    participant Lot as LotWorkflow (E40)
    participant Wafer as WaferWorkflow

    %% 1. Foup Arrival
    Driver->>Mediator: LOAD_REQUEST (Carrier A)
    Mediator->>Foup: Start Workflow
    Foup->>Foup: State: ReadyToLoad
    
    %% 2. Bind & Job Start
    Driver->>Mediator: BIND (Carrier A)
    Mediator->>Foup: Resume (Correlation: Carrier A)
    Foup->>Foup: State: FoupClamped
    Foup->>Lot: Dispatch LotWorkflow (Lot L-A)
    
    Lot->>Lot: State: Processing
    Lot->>Wafer: Dispatch WaferWorkflow (W1)
    
    %% 3. Wafer Processing & Race Condition
    Driver->>Mediator: WAFER_COMPLETE (W1)
    Mediator->>Wafer: Resume (Correlation: W1)
    
    %% 4. Job Completion
    Driver->>Mediator: JOB_COMPLETE (Lot L-A)
    Mediator->>Store: JOB_COMPLETE (Buffered if Lot busy)
    Lot->>Mediator: Wait for Signal
    Mediator->>Store: Consume JOB_COMPLETE
    Lot->>Lot: State: Completed
    
    %% 5. Foup Unload
    Lot-->>Foup: Signal: JOB_COMPLETE
    Foup->>Foup: State: ReadyToUnload
```

## 5. Key Design Decisions

-   **Explicit State Machine (Flowchart)**: workflows are visual graphs of states (Nodes) and transitions (Connections), providing clear visibility of the process lifecycle.
-   **Correlation Strategy**:
    -   Level 1: `CarrierID`
    -   Level 2: `LotID`
    -   Level 3: `WaferID`
-   **Pending Signal Store**: Critical for reliability. Allows asynchronous hardware signals to be "caught" even if the workflow isn't momentarily listening.
-   **Hybrid Host**: Logic in C# DSL, Hosting in VB.NET.
