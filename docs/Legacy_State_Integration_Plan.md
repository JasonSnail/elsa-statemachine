# Legacy Global State Integration Plan

## 1. 背景與挑戰
`ElsaStateMachine.Host` 為 VB.NET Legacy 專案，包含大量全域變數 (Global Variables) 與業務邏輯。需要在不進行大規模重構的前提下，讓新導入的 Elsa Workflows (C#) 能夠安全地調用這些邏輯。

## 2. 架構設計：Service Facade Pattern (服務外觀模式)

採用 **Service Facade** 模式，將 VB.NET 的全域變數操作封裝在具名的方法 (Business Methods) 中，而非僅暴露原始數據的 Get/Set。

這符合您提出的：「定義 Legacy function 介面，把操作全域變數的業務邏輯放在 VB 介面實作」。

```mermaid
graph LR
    subgraph Legacy [Legacy VB.NET Host]
        Globals[Global Module / Business Logic]
        Facade[LegacyServiceFacade (VB)]
    end

    subgraph Core [ElsaStateMachine.Core]
        Interface[ILegacyService (C# Interface)]
    end

    subgraph Workflows [ElsaStateMachine.Workflows]
        Activity[BusinessActivity e.g. StartProduction]
    end

    Globals <--> Facade
    Facade -- implements --> Interface
    Activity -- calls --> Interface
```

## 3. 實作細節

### Step 1: 定義功能導向介面 (Core 層)
在 C# 定義**業務意圖**，而非資料存取。

```csharp
// ElsaStateMachine.Core/Interfaces/ILegacyService.cs
public interface ILegacyService
{
    // ✅ 推薦: 業務導向方法
    void IncrementProductionCount(string lotId);
    bool CheckMachineStatusForStart();
    void UpdateRecipeParameters(string recipeName);
}
```

### Step 2: 實作外觀服務 (Host 層)
在 VB.NET 中處理骯髒的全域變數與同步邏輯。

```vb
' ElsaStateMachine.Host/Services/LegacyServiceFacade.vb
Public Class LegacyServiceFacade
    Implements ILegacyService

    Private _lock As New Object()

    Public Sub IncrementProductionCount(lotId As String) Implements ILegacyService.IncrementProductionCount
        ' 所有的髒活 (全域變數, 邏輯判斷, 鎖定) 都留在這裡
        SyncLock _lock
            GlobalVariables.CurrentLot = lotId
            GlobalVariables.TotalProcessed += 1
            GlobalLogicModule.UpdateDashboard() ' 甚至可以呼叫舊的 Sub/Function
        End SyncLock
    End Sub

    Public Function CheckMachineStatusForStart() As Boolean Implements ILegacyService.CheckMachineStatusForStart
        Return GlobalVariables.IsReady And Not GlobalVariables.IsAlarm
    End Function
End Class
```

### Step 3: 註冊與使用
- **註冊**: `services.AddSingleton(Of ILegacyService, LegacyServiceFacade)()`
- **Activity**: Workflow 中的 Activity 只需呼叫 `_legacyService.IncrementProductionCount(lotId)`，程式碼乾淨且語意清晰。

## 4. 方案比較

| 特性 | 方案 A: 變數存取 (Generic Get/Set) | 方案 B: 功能介面 (Service Facade) |
|------|-------------------------------|-----------------------------------|
| **複雜度** | 簡單，介面通用 | 需為每個操作定義方法 |
| **封裝性** | 低，業務邏輯洩漏到 Workflow | **高，邏輯保留在 VB** |
| **安全性** | 低，Workflow 可能設錯值 | **高，由 VB 把關狀態一致性** |
| **可維護性** | 差，變數改名會破壞字串參考 | **優，編譯器會檢查介面實作** |

## 5. 結論
**方案 B (Service Facade)** 絕對是更佳的選擇。它將「做什麼」(Workflow) 與「怎麼做」(Legacy Implementation) 徹底分離，讓 Elsa 專注於流程編排，而讓 VB 繼續負責它原本擅長的細節操作。
