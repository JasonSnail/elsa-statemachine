# Analysis: Dynamic Flowchart Strategy (PRD v2.0)

## 1. Executive Summary
PRD v2.0 introduces a "Flow as Configuration" paradigm, moving from a Code-First DSL (current implementation) to a Data-Driven model where workflow structures are defined in JSON and constructed at runtime. This analysis evaluates the necessity, feasibility, and architectural impact of this shift.

## 2. Comparison: Code-First vs. Dynamic Configuration

| Feature | Current Implementation (Code-First) | Proposed PRD 2.0 (Dynamic JSON) | Benefits of PRD 2.0 |
| :--- | :--- | :--- | :--- |
| **Flexibility** | Compilation required to change logic. | Logic changes via JSON file edit (Hot-reload potential). | **High**: Enables field engineers to adjust flows without dev tools. |
| **Complexity** | Low: Standard C# Elsa DSL. | High: Requires a custom `JSON -> Activity` factory/builder. | **Configurability**: Decouples logic from binaries. |
| **Validation** | Compile-time checking. | Runtime checking (risk of invalid JSON/Edges). | **Adaptability**: Supports multiple machine types (Etcher/Scanner) with one binary. |
| **Debugging** | Standard VS Code breakpoints. | Visualization required (Elsa Studio) or verbose logs. | **Scalability**: New machine models = New JSON files. |

## 3. Feasibility of "Dynamic Workflow Factory"

### 3.1 Technical Viability
Elsa 3.x is inherently capable of this. The `IWorkflowDefinitionProvider` or runtime `WorkflowBuilder` can accept programmatically constructed activity trees.
- **Nodes**: Mapped to standard activities (`Sequence`, `Flowchart`, `State`) or custom ones (`UpdateSemiState`).
- **Edges**: Mapped to `Flowchart.Connections`.

### 3.2 Implementation Strategy (Module 1 in PRD)
1.  **JSON Parser**: Deserialize `Model_Config.json` into a POCO (Nodes/Edges).
2.  **Activity Registry**: A dictionary mapping string keys ("UpdateSemiState") to `Type` or Factory Funcs.
3.  **Builder Loop**:
    -   Instantiate all Activities (Nodes).
    -   Instantiate all Connections (Edges), linking `Source.Name` to `Target.Name`.
    -   Wrap in a `Flowchart` activity.

## 4. Architectural Impact

### 4.1 On Existing Modules
-   **Mediator**: No change. `PendingSignalStore` and `SignalPublisher` work on `CorrelationId`, indifferent to how the workflow was built.
-   **Activities**: No change. `WaitGemEvent` and `UpdateSemiState` remain as reusable building blocks.
-   **Host**: Minimal change. Instead of registering `FoupWorkflow` type, it would register a `DynamicWorkflowProvider` that reads JSONs on startup.

### 4.2 Risk Assessment
-   **Validation**: Invalid JSON (e.g., dead-end states, loops) will only fail at runtime. *Mitigation*: Implement a validator that runs on startup.
-   **Versioning**: Managing JSON schema versions vs. Code versions.

## 5. Recommendation

**Go / No-Go**: **GO**.
The architecture established in Phase 1 (Core/Workflows/Host separation) is perfectly set up for this. The "Native StateMachine" attempt (Plan B) failed because we looked for a pre-packaged Activity. This "Dynamic Flowchart" (Plan C) is different—it builds the *standard* Flowchart using data, which is fully supported.

**Next Steps (when implementation is requested):**
1.  Create `ElsaStateMachine.Core/Models/Schema/WorkflowDefinitionSchema.cs`.
2.  Implement `DynamicWorkflowFactory` service.
3.  Replace `FoupWorkflow.cs`'s static Build method with the Dynamic Factory call.

