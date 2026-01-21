# Implementation Plan - Elsa StateMachine (PRD Revision 2)

## Goal Description
Implement a high-reliability semiconductor equipment control system using Elsa 3. The system ensures traceability from LoadPort (Level 1) to Lot (Level 2) to Wafer (Level 3), handles race conditions via a Pending Signal Store, and strictly adheres to SEMI E87/E40 standards.

## User Review Required
> [!IMPORTANT]
> - **Correlation Strategy**: Signals will be correlated using `CorrelationID` (e.g., CarrierID, LotID, WaferID). Ensure the Host driver can extract this ID from the S6F11 message.
> - **Persistence**: New entities for `PendingSignals` will be added to the SQLite database.

## Proposed Changes

### Module 1: Metadata Definition
#### [MODIFY] [GemModelConfig.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Models/GemModelConfig.cs)
- Update model to support `CEID` -> `SignalName` and `SVID` -> `KeyName` mapping.
- Add support for defining which parameter acts as the `CorrelationID` for a given message.

#### [MODIFY] [S6F11Decoder.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Services/S6F11Decoder.cs)
- Enhance decoding logic to extract the `CorrelationID` based on the config.
- Flatten nested SECS Lists into a semantic `GemSignal` object.

### Module 2: Workflow Runtime Mediator
#### [NEW] [PendingSignalStore.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Services/PendingSignalStore.cs)
- In-memory (or SQLite-backed) store to hold signals that arrive before a workflow is ready.
- Methods: `AddAsync`, `ConsumeAsync(correlationId, signalName)`.

#### [MODIFY] [ElsaSignalPublisher.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Services/ElsaSignalPublisher.cs)
- Logic change:
    1.  Attempt to trigger existing workflows using `CorrelationID`.
    2.  If no workflow is resumed, store signal in `PendingSignalStore`.

### Module 3: Parent-Child Workflow (C# DSL) [COMPLETED]
#### [NEW] [FoupWorkflow.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Workflows/FoupWorkflow.cs)
- **Level 1**: Manages Physical Carrier State (E87).
- Events: `CARRIER_ID_READ`, `SLOT_MAP_READ`.
- Action: Spawns `LotWorkflow` upon successful verification.

#### [NEW] [LotWorkflow.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Workflows/LotWorkflow.cs)
- **Level 2**: Manages Job (E40).
- Action: Iterates through Wafers and spawns `WaferWorkflow` instances (using `DispatchWorkflow` activity).

#### [NEW] [WaferWorkflow.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Workflows/WaferWorkflow.cs)
- **Level 3**: Transactional atomic operations (Move, Process).
- Correlated by `WaferID`.

### Module 4: SEMI Standard Activity Library
#### [MODIFY] [WaitGemEvent.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Activities/WaitGemEvent.cs)
- Add `CorrelationId` input.
- Execution Logic:
    1.  Check `PendingSignalStore` for existing match.
    2.  If found, resume immediately.
    3.  If not, create Bookmark with `CorrelationID`.

#### [MODIFY] [UpdateSemiState.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Activities/UpdateSemiState.cs)
- Update logic to handle hierarchical state updates (Foup/Lot/Wafer).


## Verification Plan

### Automated Tests
- **Unit Tests**: Verify `PendingSignalStore` logic (Add/Consume).
- **Unit Tests**: Verify `S6F11Decoder` correctly extracts `CorrelationID`.

### Manual Verification
1.  **Race Condition Test**:
    -   Send `WAFER_ARRIVED` signal *before* the workflow reaches the `WaitGemEvent` step.
    -   Verify the signal is stored.
    -   Advance workflow. Verify it automatically consumes the pending signal and proceeds without blocking.
2.  **Hierarchy Test**:
    -   Trigger `FoupWorkflow`.
    -   Verify it starts `LotWorkflow`.
    -   Verify `LotWorkflow` starts multiple `WaferWorkflow` instances.
3.  **Correlation Test**:
    -   Start two WaferWorkflows (W01, W02).
    -   Send signal for W02.
    -   Verify only W02 resumes.
