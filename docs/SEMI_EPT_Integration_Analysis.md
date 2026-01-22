# SEMI EPT (Equipment Performance Tracking) 整合分析

## 1. SEMI EPT 標準概述

### 1.1 核心定義
**SEMI E116** (Equipment Performance Tracking) 標準定義了半導體設備性能追蹤的規範，用於計算設備效能指標（KPIs）以優化生產效率。

### 1.2 關鍵指標

#### OEE (Overall Equipment Effectiveness)
```
OEE = Availability × Performance × Quality
```

**Availability (可用率)**：
```
Availability = (Uptime - Downtime) / Total Time
Uptime = Equipment State 在 IDLE 或 EXECUTING 的時間
Downtime = Equipment State 在 OFFLINE 或 ALARM 的時間
```

**Performance (效能)**：
```
Performance = Actual Throughput / Theoretical Throughput
Actual Throughput = 實際處理的 Wafer 數量
Theoretical Throughput = 設備理論最大產能
```

**Quality (良率)**：
```
Quality = Good Wafers / Total Wafers Processed
```

#### MTBF & MTTR
- **MTBF** (Mean Time Between Failures): 平均故障間隔時間
- **MTTR** (Mean Time To Repair): 平均修復時間

#### Process Time Tracking
- **Queue Time**: Wafer 在 QUEUED 狀態的時間
- **Process Time**: Wafer 在 PROCESSING 狀態的時間
- **Wait Time**: Wafer 等待下一步操作的時間

---

## 2. 當前 PRD v3.0 的 EPT 支援能力

### 2.1 已具備的基礎設施

| EPT 需求 | PRD v3.0 支援 | 狀態 |
|:---|:---|:---|
| **Equipment State Tracking** | ✅ E9 StateMachine + Audit Log | 完整支援 |
| **Process State Tracking** | ✅ E40 Lot/Wafer Workflows + Audit Log | 完整支援 |
| **State Duration Calculation** | ✅ StateTransitionLog (Timestamp) | 可計算 |
| **Real-time Status Query** | ✅ Dashboard API | 已規劃 |
| **Historical Data Storage** | ✅ SQLite Audit Logs | 已實作 |

### 2.2 缺少的組件

| EPT 需求 | PRD v3.0 狀態 | 需補充 |
|:---|:---|:---|
| **KPI 計算引擎** | ❌ 未規劃 | 需新增 Module 6 |
| **OEE Dashboard** | ❌ 未規劃 | 需擴展 Dashboard |
| **Alarm 分類統計** | ⚠️ 只有 ALARM 狀態 | 需增加 AlarmCode/AlarmCategory |
| **Throughput 計數器** | ⚠️ 需在 Wafer Complete 時累加 | 需擴展 UpdateSemiState |
| **Scheduled Reports** | ❌ 未規劃 | 需新增排程服務 |

---

## 3. EPT 整合架構設計

### 3.1 資料收集層（已具備）
```
StateTransitionLog 表格 (已有)
├─ Timestamp (狀態轉換時間)
├─ EntityType (Equipment/Carrier/Lot/Wafer)
├─ FromState / ToState
└─ TriggeredBy (Event)

→ 可直接用於計算各狀態的持續時間
```

### 3.2 KPI 計算層（需新增）

#### Module 6.1: EPT Metrics Calculator
```csharp
public interface IEptMetricsCalculator
{
    Task<OeeMetrics> CalculateOeeAsync(DateTime start, DateTime end);
    Task<AvailabilityMetrics> CalculateAvailabilityAsync(string equipmentId, DateTime start, DateTime end);
    Task<ThroughputMetrics> CalculateThroughputAsync(DateTime start, DateTime end);
}
```

#### 實作範例：Availability 計算
```csharp
public async Task<AvailabilityMetrics> CalculateAvailabilityAsync(
    string equipmentId, 
    DateTime start, 
    DateTime end)
{
    // 查詢 StateTransitionLog
    var transitions = await _db.StateTransitionLog
        .Where(t => 
            t.EntityType == "Equipment" && 
            t.EntityId == equipmentId &&
            t.Timestamp >= start && 
            t.Timestamp <= end)
        .OrderBy(t => t.Timestamp)
        .ToListAsync();
    
    // 計算各狀態持續時間
    var stateTimings = CalculateStateDurations(transitions);
    
    var uptime = stateTimings["IDLE"] + stateTimings["EXECUTING"];
    var downtime = stateTimings["OFFLINE"] + stateTimings["ALARM"];
    var totalTime = (end - start).TotalSeconds;
    
    return new AvailabilityMetrics
    {
        UptimeSeconds = uptime,
        DowntimeSeconds = downtime,
        Availability = uptime / totalTime * 100
    };
}
```

### 3.3 EPT Dashboard（擴展現有 Dashboard）

#### 新增 EPT 視圖頁面
```
/dashboard/ept
├─ OEE 即時儀表板 (Gauge Chart)
├─ Equipment State Timeline (Gantt Chart)
│   └─ IDLE (綠) | EXECUTING (藍) | ALARM (紅) | OFFLINE (灰)
├─ Throughput Trend (Line Chart)
│   └─ Wafers/Hour over time
└─ Alarm Pareto Chart (Top 10 Alarm Codes)
```

#### API Endpoints
```
GET /api/ept/oee?start=2025-01-22T00:00&end=2025-01-23T00:00
GET /api/ept/availability/{equipmentId}
GET /api/ept/throughput?period=daily
GET /api/ept/alarms/summary
```

---

## 4. 資料庫擴展

### 4.1 新增 EPT 專用表格

#### EptMetricsSnapshot (每小時快照)
```sql
CREATE TABLE EptMetricsSnapshot (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    EquipmentId TEXT NOT NULL,
    SnapshotTime TEXT NOT NULL,
    PeriodStartTime TEXT NOT NULL,
    PeriodEndTime TEXT NOT NULL,
    
    -- Availability Metrics
    UptimeSeconds REAL,
    DowntimeSeconds REAL,
    AvailabilityPercent REAL,
    
    -- Performance Metrics
    WafersProcessed INTEGER,
    TheoreticalWafers INTEGER,
    PerformancePercent REAL,
    
    -- Quality Metrics
    GoodWafers INTEGER,
    BadWafers INTEGER,
    QualityPercent REAL,
    
    -- OEE
    OeePercent REAL
);

CREATE INDEX idx_ept_time ON EptMetricsSnapshot(EquipmentId, SnapshotTime);
```

#### AlarmLog (擴展)
```sql
CREATE TABLE AlarmLog (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Timestamp TEXT NOT NULL,
    EquipmentId TEXT NOT NULL,
    AlarmCode TEXT NOT NULL,        -- 新增
    AlarmCategory TEXT,             -- 新增 (Process/Mechanical/Safety)
    AlarmText TEXT,
    ClearedTime TEXT,               -- 新增
    DurationSeconds REAL            -- 新增
);
```

---

## 5. EPT 實作策略

### 5.1 階段式整合

#### Phase 1: 基礎 Metrics 收集 (1 週)
- [x] StateTransitionLog 已具備 Timestamp
- [ ] 擴展 AlarmLog 加入 AlarmCode/Category
- [ ] 在 WaferWorkflow Completed 時記錄 Throughput Counter

#### Phase 2: KPI 計算引擎 (2 週)
- [ ] 實作 `EptMetricsCalculator`
- [ ] 實作 Availability, Performance, Quality 計算邏輯
- [ ] 建立每小時排程任務，寫入 `EptMetricsSnapshot`

#### Phase 3: EPT Dashboard (2 週)
- [ ] 新增 `/api/ept/*` RESTful API
- [ ] React Dashboard 新增 EPT 頁面
- [ ] 實作 OEE Gauge, Timeline, Trend Charts

#### Phase 4: 報表與警報 (1 週)
- [ ] 每日 OEE 報表（PDF/Email）
- [ ] 當 Availability < 80% 時發送警報
- [ ] 歷史趨勢分析（Week-over-Week）

---

## 6. PRD v3.0 與 EPT 的整合點

### 6.1 無縫整合的優勢
當前 PRD v3.0 的架構已為 EPT 做好準備：

1. **完整的狀態追蹤**：
   - Equipment State (E9) 的所有轉換都記錄在 `StateTransitionLog`
   - 可直接計算 Uptime/Downtime

2. **階層化關聯**：
   - Lot → Wafers 的父子關係已建立
   - 可追蹤單一 Lot 的完整處理時間

3. **實時查詢能力**：
   - Dashboard API 已支援按 LotID 查詢
   - 只需擴展 Endpoints 加入 EPT Metrics

### 6.2 建議的 PRD v3.0 擴展

在 **Module 6: EPT (Equipment Performance Tracking)** 中新增：

#### Task 6.1: 擴展 Audit Logs
- 為 `AlarmLog` 加入 AlarmCode, AlarmCategory, ClearedTime
- 在 `UpdateSemiState` 中記錄 Throughput 計數器

#### Task 6.2: 實作 EPT Metrics Calculator
- 實作 Availability/Performance/Quality 計算邏輯
- 建立每小時排程任務，產生 `EptMetricsSnapshot`

#### Task 6.3: EPT Dashboard 與 API
- 新增 `/api/ept/oee`, `/api/ept/availability` 等 Endpoints
- Dashboard 加入 OEE 儀表板頁面

#### Task 6.4: 報表與警報（選配）
- 每日 OEE 報表
- 低可用率警報通知

---

## 7. 驗證場景：EPT 功能

### 測試案例 1: OEE 計算
1. 模擬設備運行 1 小時：
   - IDLE: 10 分鐘
   - EXECUTING: 40 分鐘 (處理 80 Wafers)
   - ALARM: 10 分鐘
2. 呼叫 `GET /api/ept/oee?start=...&end=...`
3. **預期結果**：
   ```json
   {
     "availability": 83.3,  // (10+40)/60
     "performance": 80.0,   // 80/100 (假設理論值 100)
     "quality": 95.0,       // 76 good / 80 total
     "oee": 63.3            // 83.3 * 80 * 95
   }
   ```

### 測試案例 2: State Timeline 視覺化
1. 查詢 Equipment State 歷史
2. Dashboard 顯示甘特圖：
   ```
   00:00 ─── IDLE ───┬─ EXECUTING ─┬─ ALARM ─┬─ IDLE ───
   10min             30min         40min     60min
   ```

---

## 8. 總結與建議

### ✅ 當前 PRD v3.0 已具備的 EPT 基礎
- **狀態追蹤**：完整的 E9/E87/E40 狀態轉換日誌
- **時間戳記**：所有狀態變更都有 Timestamp
- **階層關聯**：Lot/Wafer 父子關係已建立

### 🎯 達成 SEMI EPT 效果所需補充
- **KPI 計算引擎**：實作 OEE, Availability, Performance, Quality 計算邏輯
- **EPT Dashboard**：視覺化 OEE 儀表板與趨勢圖
- **報表服務**：每日/每週 OEE 報表

### 📊 建議行動
1. **優先級 P1**：擴展 AlarmLog (加入 AlarmCode/Category)
2. **優先級 P2**：實作 EptMetricsCalculator
3. **優先級 P3**：EPT Dashboard 頁面

### 🚀 結論
**答案：可以！** 當前 PRD v3.0 的架構已為 EPT 奠定堅實基礎。只需新增 **Module 6 (EPT Metrics)** 即可完整支援 SEMI E116 設備效能追蹤標準，實現 OEE 計算、實時監控與歷史趨勢分析。

**預估工作量**：
- 基礎 EPT (OEE 計算 + API): 2-3 週
- 完整 EPT (Dashboard + 報表): 4-5 週
