# OpenTelemetry 可觀測性整合計畫

## 目標
整合 OpenTelemetry 實現分散式追蹤 (Jaeger) 與指標收集 (Prometheus)，提升系統可觀測性。

## 價值
- 快速定位「指令卡在哪一段」
- 縮短 MTTR (Mean Time To Repair)
- 多設備 (Host, EAP, Equipment) 交互時的端到端追蹤

---

## 實作任務

### Task 1: 安裝 OpenTelemetry NuGet 套件 ⬜
**範圍**: `ElsaStateMachine.Core`, `ElsaStateMachine.Server`
**驗證**: `dotnet build` 成功

### Task 2: 設定 Tracing Provider ⬜
**範圍**: Server 啟動配置
**驗證**: 應用程式啟動時 Console 顯示 Tracer 初始化訊息

### Task 3: 加入 Domain Service Instrumentation ⬜
**範圍**: `CarrierDomainService`, `JobDomainService`, `WaferDomainService`
**驗證**: 執行單元測試時產生 Trace Spans

### Task 4: 設定 Jaeger Exporter ⬜
**範圍**: Docker Compose + Server 配置
**驗證**: Jaeger UI 可看到 Trace

### Task 5: 加入 Metrics Provider ⬜
**範圍**: Prometheus metrics endpoint
**驗證**: `/metrics` endpoint 返回 Prometheus 格式資料

### Task 6: 加入業務指標 ⬜
**範圍**: Workflow 執行、狀態轉換計數器
**驗證**: `/metrics` 顯示自訂指標

### Task 7: 文件更新 ⬜
**範圍**: 更新 `docs/` 說明使用方式
**驗證**: 文件包含 Jaeger/Prometheus 啟動與查看說明

---

## 進度追蹤

| Task | 狀態 | 完成時間 |
|------|------|----------|
| Task 1: 安裝套件 | ✅ 已完成 | 2026-01-27 |
| Task 2: Tracing Provider | ✅ 已完成 | 2026-01-28 |
| Task 3: Service Instrumentation | ✅ 已完成 | 2026-01-28 |
| Task 4: Jaeger Exporter | ✅ 已完成 | 2026-01-28 |
| Task 5: Metrics Provider | ✅ 已完成 | 2026-01-28 |
| Task 6: 業務指標 | ✅ 已完成 | 2026-01-28 |
| Task 7: 文件更新 | ✅ 已完成 | 2026-01-28 |

---

## 技術選型

| 組件 | 選擇 | 原因 |
|------|------|------|
| Tracing | OpenTelemetry.Trace | .NET 標準 |
| Exporter | Jaeger (OTLP) | 開源、UI 友好 |
| Metrics | OpenTelemetry.Metrics | 與 Trace 統一 SDK |
| Metrics Export | Prometheus | 業界標準、易整合 Grafana |

## 套件清單
```xml
<PackageReference Include="OpenTelemetry" Version="1.9.*" />
<PackageReference Include="OpenTelemetry.Extensions.Hosting" Version="1.9.*" />
<PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.9.*" />
<PackageReference Include="OpenTelemetry.Instrumentation.Http" Version="1.9.*" />
<PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.9.*" />
<PackageReference Include="OpenTelemetry.Exporter.Prometheus.AspNetCore" Version="1.9.*-*" />
```

---

## 使用指南

### 1. 啟動可觀測性後端
使用 Docker Compose 啟動 Jaeger (Tracing) 與 Prometheus 為未來的擴充。

```bash
docker-compose up -d
```
*   **Jaeger UI**: [http://localhost:16686](http://localhost:16686)
*   **Prometheus Metrics**: [http://localhost:5005/metrics](http://localhost:5005/metrics) (由應用程式提供)

### 2. 驗證 Tracing
發送 API 請求（例如 `/api/simulation/load-request/FOUP-999`），然後在 Jaeger UI 搜尋 Service `ElsaStateMachine.Core`。
您將看到完整的調用鏈：
*   Workflow Execution
*   Activity Execution (`CreateControlJob`, `BindCarrier`)
*   Domain Service Calls (`Carrier.Bind`, `Wafer.Transfer`)
*   DB Operations (Implicit via EF Core)

### 3. 驗證 Metrics
訪問 `/metrics`，您將看到以下業務指標：
*   `elsa_carrier_arrived_total`: 到達 Carrier 總數
*   `elsa_job_cj_created_total`: 建立 Control Job 總數
*   `elsa_wafer_transferred_total`: Wafer 轉移次數

### 4. 開發除錯
Console 也會輸出 Tracing 資訊（因啟用了 `ConsoleExporter`），方便在不啟動 Docker 時進行除錯。
