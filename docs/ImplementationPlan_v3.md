# Implementation Plan - Elsa StateMachine (PRD Revision 3 - SEMI E9)

## Goal Description
Implement a **configuration-driven**, high-reliability semiconductor equipment control system using Elsa 3. The system manages three-tier state machines (Equipment/Material/Processing), ensures complete SEMI E9/E87/E40 compliance, handles race conditions via Pending Signal Store, and supports cross-equipment-model deployment through JSON-based workflow definitions.

## User Review Required
> [!IMPORTANT]
> - **SEMI E9 Compliance**: Equipment-level state machine will enforce legal transitions (OFFLINE → IDLE → EXECUTING → ALARM). Invalid transitions will be rejected.
> - **Dynamic Flowchart**: Workflows will be defined in JSON configuration files. Changes to workflow logic will not require recompilation.
> - **Multi-tier Correlation**: Signals will be routed based on CEID ranges to Equipment/Carrier/Lot/Wafer workflows.
> - **Persistence**: All state transitions will be logged to SQLite for audit trails.

## Proposed Changes

---

### Module 1: Dynamic Workflow Factory (NEW)

#### [NEW] [WorkflowDefinitionSchema.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Models/Schema/WorkflowDefinitionSchema.cs)
- Define POCO classes for JSON workflow structure:
  - `WorkflowDefinition`: Root object
  - `NodeDefinition`: Represents a state/activity
  - `EdgeDefinition`: Represents transitions
  - `StateDefinition`: For Equipment StateMachine

#### [NEW] [IActivityFactory.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Interfaces/IActivityFactory.cs)
- Interface for creating Activity instances from JSON definitions.
- Method: `IActivity Create(string activityType, Dictionary<string, object> props)`

#### [NEW] [DynamicWorkflowFactory.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Services/DynamicWorkflowFactory.cs)
- Parses JSON workflow definitions.
- Constructs Elsa `Flowchart` dynamically using `WorkflowBuilder`.
- Registers all nodes and connections at runtime.

#### [NEW] [ActivityRegistry.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Services/ActivityRegistry.cs)
- Maps string activity types to factory functions.
- Supports: `UpdateSemiState`, `WaitGemEvent`, `WriteLine`, `FlowDecision`, `DispatchWorkflow`, `PublishGemEvent`, `BroadcastSignal`.

---

### Module 2: SEMI E9 Equipment State Manager (NEW)

#### [NEW] [IEquipmentStateValidator.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Interfaces/IEquipmentStateValidator.cs)
- Interface defining state transition validation.
- Methods:
  - `bool IsTransitionAllowed(string from, string to)`
  - `void ThrowIfInvalid(string from, string to)`

#### [NEW] [EquipmentStateValidator.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Services/EquipmentStateValidator.cs)
- Implements SEMI E9 legal transition rules:
  - `OFFLINE → ATTEMPT_ONLINE`
  - `IDLE ⇄ EXECUTING`
  - `* → ALARM → IDLE`
- Throws `InvalidStateTransitionException` for illegal transitions.

#### [NEW] [EquipmentStateMachine.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Workflows/EquipmentStateMachine.cs)
- Singleton workflow instance managing Equipment-level state.
- Built dynamically from `Equipment_StateMachine.json`.
- Lifecycle: Starts with Host, runs until shutdown.

#### [MODIFY] [UpdateSemiState.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Activities/UpdateSemiState.cs)
- Add dependency injection for `IEquipmentStateValidator`.
- Before updating state, validate transition legality.
- Log all transitions to audit table.

---

### Module 3: Multi-tier Event Router (NEW)

#### [NEW] [IEventRouter.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Interfaces/IEventRouter.cs)
- Interface for routing GEM signals to appropriate workflow layers.
- Method: `Task RouteEventAsync(int ceid, GemSignal signal)`

#### [NEW] [EventRouter.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Services/EventRouter.cs)
- Implements CEID-based routing logic:
  - `CEID 1-999`: Equipment StateMachine
  - `CEID 1000-1999`: FoupWorkflow (Material)
  - `CEID 2000-2999`: LotWorkflow (Processing)
  - `CEID 3000-3999`: WaferWorkflow
- Uses `IWorkflowRuntime.TriggerWorkflowsAsync()` for dispatching.

#### [MODIFY] [ElsaSignalPublisher.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Services/ElsaSignalPublisher.cs)
- Replace direct `TriggerWorkflowsAsync` with `IEventRouter.RouteEventAsync()`.
- Route all signals through the intelligent router.

#### [MODIFY] [GemModelConfig.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Models/GemModelConfig.cs)
- Add `TargetWorkflow` property to `GemEventDefinition`.
- Add `BroadcastToAll` flag for alarm events.

---

### Module 4: JSON Configuration Files (NEW)

#### [NEW] Equipment_StateMachine.json
- Location: `/ElsaStateMachine.Host/configs/Equipment_StateMachine.json`
- Defines E9 states, transitions, and allowed paths.

#### [NEW] Foup_Workflow.json
- Location: `/ElsaStateMachine.Host/configs/Foup_Workflow.json`
- Replaces code-first `FoupWorkflow.cs` with JSON definition.

#### [NEW] Lot_Workflow.json
- Location: `/ElsaStateMachine.Host/configs/Lot_Workflow.json`
- Replaces code-first `LotWorkflow.cs` with JSON definition.

#### [MODIFY] gem_config.json
- Add `TargetWorkflow` field to each event.
- Add `BroadcastToAll` for alarm events (CEID 5).

---

### Module 5: Workflow Schema Validation (NEW)

#### [NEW] [IWorkflowSchemaValidator.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Interfaces/IWorkflowSchemaValidator.cs)
- Validates JSON workflow definitions at startup.
- Checks:
  - No dead-end states (unreachable nodes)
  - No infinite loops
  - All referenced nodes exist in Edges
  - All activity types are registered

#### [NEW] [WorkflowSchemaValidator.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Core/Services/WorkflowSchemaValidator.cs)
- Implements validation logic.
- Throws detailed exceptions with line numbers for invalid JSON.

---

### Module 6: State Audit & Historical Tracking (NEW)

#### [NEW] StateTransitionLog Table (SQLite)
- Schema:
  ```sql
  CREATE TABLE StateTransitionLog (
      Id INTEGER PRIMARY KEY AUTOINCREMENT,
      Timestamp TEXT NOT NULL,
      EntityType TEXT NOT NULL,  -- Equipment/Carrier/Lot/Wafer
      EntityId TEXT NOT NULL,
      FromState TEXT,
      ToState TEXT NOT NULL,
      TriggeredBy TEXT,          -- CEID:SignalName
      IsValid BOOLEAN NOT NULL,
      ErrorMessage TEXT
  );
  ```

#### [MODIFY] [UpdateSemiState.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Workflows/Activities/UpdateSemiState.cs)
- After successful state update, insert record to `StateTransitionLog`.

---

## Architectural Changes Summary

### Before (Code-First)
```
FoupWorkflow.cs (C# DSL)
  ├─ Hardcoded State Machine Logic
  ├─ UpdateSemiState (無驗證)
  └─ WaitGemEvent
```

### After (JSON-Driven + E9 Validation)
```
Equipment_StateMachine.json ──┐
Foup_Workflow.json ───────────┤
Lot_Workflow.json ────────────┤
                              ├──> DynamicWorkflowFactory
                              │      │
                              │      ├──> ActivityRegistry
                              │      └──> Flowchart Builder
                              │
gem_config.json ──────────────┤
                              └──> EventRouter ──> EquipmentStateMachine (Singleton)
                                    │
                                    ├──> FoupWorkflow (Per Instance)
                                    ├──> LotWorkflow (Per Instance)
                                    └──> WaferWorkflow (Per Instance)

UpdateSemiState
  └──> EquipmentStateValidator ──> StateTransitionLog
```

---

## Verification Plan

### Automated Tests
- **Unit Test**: `EquipmentStateValidator` rejects illegal transitions (OFFLINE → EXECUTING).
- **Unit Test**: `DynamicWorkflowFactory` correctly parses JSON and builds Flowchart.
- **Unit Test**: `EventRouter` routes CEID 1001 to FoupWorkflow, CEID 5 to EquipmentStateMachine.
- **Integration Test**: Modify `Equipment_StateMachine.json`, restart Host, verify new state machine loaded.

### Manual Verification
1.  **E9 State Transition Test**:
    - Send `EQUIPMENT_OFFLINE` (CEID 1) → Verify Equipment State = OFFLINE.
    - Send `JOB_START` (CEID 2001) → Should be rejected if Equipment != IDLE.
    - Send `ALARM_SET` (CEID 5) → Verify Equipment State = ALARM, all workflows paused.

2.  **Dynamic Flowchart Test**:
    - Modify `Foup_Workflow.json` to add a new state node.
    - Restart Host.
    - Trigger FoupWorkflow → Verify new state appears in logs.

3.  **Multi-tier Routing Test**:
    - Send CEID 1001 (Material) → FoupWorkflow resumes.
    - Send CEID 2001 (Processing) → LotWorkflow resumes.
    - Send CEID 5 (Equipment) → All workflows pause.

4.  **Audit Trail Test**:
    - Query `StateTransitionLog` table.
    - Verify all state changes are recorded with timestamps and event triggers.

---

## Implementation Phases

### Phase 1: PoC - Dynamic Material Workflows (Weeks 1-2)
- [ ] Implement `DynamicWorkflowFactory` (basic version)
- [ ] Implement `ActivityRegistry` (support 3 activities: UpdateSemiState, WaitGemEvent, WriteLine)
- [ ] Create `Foup_Workflow.json`
- [ ] Replace code-first `FoupWorkflow` with dynamic loading
- [ ] Verify Material workflows still function correctly

### Phase 2: SEMI E9 Equipment StateMachine (Weeks 3-4)
- [ ] Implement `EquipmentStateValidator`
- [ ] Create `Equipment_StateMachine.json`
- [ ] Implement Singleton Equipment workflow
- [ ] Add state transition validation to `UpdateSemiState`
- [ ] Create `StateTransitionLog` table
- [ ] Verify E9 illegal transitions are blocked

### Phase 3: Multi-tier Event Router (Week 5)
- [ ] Implement `EventRouter` with CEID-based routing
- [ ] Update `gem_config.json` with `TargetWorkflow` fields
- [ ] Integrate router into `ElsaSignalPublisher`
- [ ] Verify correct routing for all CEID ranges

### Phase 4: Schema Validation & Production Hardening (Week 6)
- [ ] Implement `WorkflowSchemaValidator`
- [ ] Add startup validation for all JSON configs
- [ ] Comprehensive error messages for invalid JSON
- [ ] Performance testing: 100 signals/sec
- [ ] Alarm broadcast mechanism (SUSPEND_ALL_WORKFLOWS)

---

## Success Criteria
- ✅ Equipment State Machine enforces SEMI E9 transitions.
- ✅ Workflow logic changes via JSON edit, no recompilation.
- ✅ All events routed to correct workflow layer.
- ✅ State transition audit trail complete.
- ✅ System handles 100+ signals/sec without packet loss.
- ✅ Alarm events suspend all active workflows within 1 second.
