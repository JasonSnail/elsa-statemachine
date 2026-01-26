# SEMI E90 Wafer (Substrate) Tracking Guide

## 概述
本模組實作 SEMI E90 (Substrate Tracking) 標準，提供 Wafer 在機台內移動的完整追蹤功能。

## 資料模型

### Wafer
```csharp
public class Wafer
{
    string Id;                    // Wafer 唯一識別碼
    string CarrierId;             // 來源 Carrier
    string LotId;                 // 所屬 Lot
    int SlotNumber;               // 在 Carrier 中的 Slot
    E90State CurrentState;        // AtSource/AtWork/Processing/Processed/AtDestination
    string CurrentLocation;       // 當前位置 (e.g., "PM1", "Robot1")
    string PreviousLocation;      // 前一位置
    List<WaferLocationRecord> LocationHistory;  // 完整歷史
}
```

### WaferLocationRecord
```csharp
public class WaferLocationRecord
{
    DateTime Timestamp;
    string FromLocation;
    string ToLocation;
    E90Trigger Trigger;
    string? ProcessRecipe;  // 製程時記錄 Recipe
}
```

---

## API 使用方式

### 1. 建立 Wafer
```csharp
var waferService = serviceProvider.GetRequiredService<WaferDomainService>();

// 建立 Wafer，初始位置為 FOUP Slot
var wafer = await waferService.CreateOrGetWaferAsync("W-001", "FOUP-001", slot: 1);
// CurrentLocation = "FOUP-001:Slot1"
```

### 2. 轉移 Wafer (含位置追蹤)
```csharp
// FOUP -> Robot
await waferService.TransferWaferAsync("W-001", "Robot1", E90Trigger.TransferIn);

// Robot -> Process Module (含 Recipe)
await waferService.TransferWaferAsync("W-001", "PM1", E90Trigger.StartProcess, recipe: "RECIPE-ETCH");

// PM -> Robot
await waferService.TransferWaferAsync("W-001", "Robot1", E90Trigger.CompleteProcess);

// Robot -> FOUP
await waferService.TransferWaferAsync("W-001", "FOUP-001:Slot1", E90Trigger.TransferOut);
```

### 3. 查詢位置與歷史
```csharp
// 取得當前位置
var location = await waferService.GetCurrentLocationAsync("W-001");

// 取得完整移動歷史
var history = await waferService.GetLocationHistoryAsync("W-001");
foreach (var record in history)
{
    Console.WriteLine($"{record.Timestamp}: {record.FromLocation} -> {record.ToLocation}");
}
```

---

## Elsa Workflow Activities

### TransferWafer
轉移 Wafer 至新位置並更新狀態。

| 屬性 | 類型 | 說明 |
|------|------|------|
| WaferId | Input<string> | Wafer ID |
| ToLocation | Input<string> | 目標位置 |
| Trigger | Input<E90Trigger> | 狀態觸發 |
| Recipe | Input<string?> | 可選 Recipe |

### GetWaferLocation
查詢 Wafer 當前位置。

### GetWaferHistory
取得 Wafer 完整移動歷史。

---

## 測試方式

### 單元測試
```bash
# 執行 E90 Location Tracking 測試
dotnet test --filter "FullyQualifiedName~WaferLocationTrackingTests"

# 執行完整生產情境測試
dotnet test --filter "FullyQualifiedName~ProductionScenarioTests"
```

### MockDriver 模擬
```vb
' 使用 MockDriver 模擬 Wafer 製程
Await _driver.SimulateWaferProcess("W-001", "FOUP-001", slot:=1)

' 模擬完整生產週期 (含 3 片 Wafer)
Await _driver.SimulateFullProductionCycle(
    carrierId:="FOUP-001",
    cjId:="CJ-001",
    pjId:="PJ-001",
    recipeId:="RECIPE-ETCH",
    waferCount:=3
)
```

---

## 狀態轉換圖

```
AtSource ──[TransferIn]──> AtWork ──[StartProcess]──> Processing
                                                          │
AtDestination <──[TransferOut]── Processed <──[CompleteProcess]──┘
```

## 位置格式建議

| 位置類型 | 格式 | 範例 |
|----------|------|------|
| Carrier Slot | `{CarrierId}:Slot{N}` | `FOUP-001:Slot3` |
| Load Port | `LP{N}` | `LP1` |
| Robot | `Robot{N}` | `Robot1` |
| Process Module | `PM{N}` | `PM1`, `PM2` |
| Aligner | `Aligner{N}` | `Aligner1` |
