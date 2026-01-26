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
| Task 1: 安裝套件 | ⬜ 待開始 | - |
| Task 2: Tracing Provider | ⬜ 待開始 | - |
| Task 3: Service Instrumentation | ⬜ 待開始 | - |
| Task 4: Jaeger Exporter | ⬜ 待開始 | - |
| Task 5: Metrics Provider | ⬜ 待開始 | - |
| Task 6: 業務指標 | ⬜ 待開始 | - |
| Task 7: 文件更新 | ⬜ 待開始 | - |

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
