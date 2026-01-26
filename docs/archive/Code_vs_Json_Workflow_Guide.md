# Elsa Workflows 開發模式指南：Code-Based vs JSON-Based

> **文件狀態**: 正式發布  
> **適用版本**: Elsa 3.x (ElsaStateMachine Project)

---

## 1. 🌟 雙模雙待的強大能力

ElsaStateMachine 專案採用 **混合開發模式 (Hybrid Development)**，同時支援「程式碼定義 (C#)」與「JSON 定義」的工作流程。這意味著您可以在同一個專案中靈活選擇最適合場景的開發方式，甚至讓兩者互相呼叫。

### 專案現況證明

在 `ElsaStateMachine.Host` 的 `Program.vb` 中，我們明確同時註冊了這兩類工作流程：

```vb
' 1. 註冊 C# 定義的強型別 Workflows
elsa.AddWorkflow(Of FoupWorkflow)()
elsa.AddWorkflow(Of LotWorkflow)()
elsa.AddWorkflow(Of WaferWorkflow)()

' 2. 註冊動態 JSON Workflows (透過 IDynamicWorkflowFactory)
' 系統啟動時會自動掃描 configs/ 目錄下的 JSON 檔案載入
```

---

## 2. 📝 開發方式比較表

| 特性 | Code-Based (C#) | Designer-Based (JSON) |
|:---|:---|:---|
| **定義位置** | `.cs` 檔案 (`ElsaStateMachine.Workflows`) | `.json` 檔案 (`configs/`) |
| **開發工具** | Visual Studio / VS Code | Elsa Studio / JSON Editor |
| **型別檢查** | ✅ 編譯時強型別檢查 | ⚠️ 執行時檢查 / Schema 驗證 |
| **版本控制** | ✅ Git 友善 (.cs 文字檔) | ✅ Git 友善 (.json 文字檔) |
| **變更生效** | 🔄 需要重新編譯與佈署 | 🔥 支援熱載入 (Hot Reload) |
| **除錯能力** | 🐞 支援中斷點 (Breakpoint) | 📄 依賴 Logs / Dashboard |
| **適用場景** | 核心邏輯、複雜運算、穩定不變的流程 | 經常變動的配方、現場調整、簡單流程 |

---

## 3. 🎯 最佳實踐建議

針對 SEMI 設備控制領域，我們建議採用以下分工策略：

### A. 使用 Code-Based (C#) 的場景
**適合：核心標準流程、穩定邏輯**

*   例如：SEMI E87 載具傳送標準流程 (Load/Unload)、E40 Process Job 管理。
*   **優點**：
    *   **穩定性高**：編譯器幫你抓錯，減少低級錯誤。
    *   **效能較佳**：直接編譯為 .NET IL。
    *   **易於測試**：可撰寫單元測試 (如本專案的 105 個測試)。

### B. 使用 JSON-Based (Designer) 的場景
**適合：客製化配方、現場參數調整**

*   例如：特定機台的狀態機配置 (`Equipment_StateMachine.json`)、不同站點的客製化邏輯。
*   **優點**：
    *   **靈活性高**：現場工程師可透過 UI 調整參數或流程，無需請 R&D 重新出 Build。
    *   **視覺化**：流程圖一目了然，便於與非開發人員溝通。
    *   **動態更新**：修改 JSON 後重啟服務即可生效 (未來可支援免重啟熱載入)。

---

## 4. 🤝 混合使用範例 (Interoperability)

C# Workflow 與 JSON Workflow 可以無縫互相呼叫。Elsa 引擎透過 `WorkflowDefinitionId` 來識別流程，不區分它是用什麼方式定義的。

### 範例：從 C# Workflow 呼叫 JSON Workflow

假設你有一個定義在 JSON 的流程 `ConfigurableProcess`。

```csharp
// 在 Code-Based (C#) 流程中
public class MyMainWorkflow : WorkflowBase
{
    protected override void Build(IWorkflowBuilder builder)
    {
        builder.Root = new Sequence
        {
            Activities = 
            {
                new WriteLine("Starting main process..."),
                
                // 使用 DispatchWorkflow 呼叫 JSON 定義的流程
                new DispatchWorkflow
                {
                    // 只要 ID 對應即可，系統會自動找到 JSON 定義的那個流程
                    WorkflowDefinitionId = new("ConfigurableProcess"),
                    
                    // 傳遞參數
                    Input = new Dictionary<string, object>
                    {
                        ["RecipeName"] = "GOLD_PROCESS"
                    }
                },
                
                new WriteLine("Sub-process finished.")
            }
        };
    }
}
```

這提供了極大的架構彈性：你可以用 C# 寫好堅固的骨架，然後留幾個 "插槽" (DispatchWorkflow) 讓現場人員用 JSON 填入變動的邏輯。
