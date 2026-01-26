# 未來發展藍圖與建議 (Roadmap & Recommendations)

> **建立日期**: 2026-01-26
> **狀態**: 規劃中

本文件列出針對 `ElsaStateMachine` 專案邁向生產環境 (Production Readiness) 的關鍵建議與技術藍圖。

---

## 📅 Phase 3: Production Readiness (生產就緒)

### 1. 導入 Elsa Studio Dashboard (優先執行)
*   **現狀**: API 已啟用，但尚未部署 UI。
*   **建議**: 建立一個獨立的 ASP.NET Core Blazor WebAssembly 專案，作為 Workflow Dashboard。
*   **價值**: 提供視覺化的操作介面，讓現場工程師能查詢 Workflow 執行歷史 (History)、變數狀態與 Blueprint 圖形化顯示。這對於 Troubleshooting 至關重要。
*   **執行計畫**:
    1. 新增 `ElsaStateMachine.Studio` 專案。
    2. 設定 Blazor Wasm 連結到 `ElsaStateMachine.Host` API。

### 2. 熱載入 (Hot Reload)
*   **現狀**: 修改 JSON 配置 (`configs/*.json`) 後需重啟 Host 才能生效。
*   **建議**: 對 `configs/` 目錄實作 `FileSystemWatcher`。
*   **價值**: 允許在不中斷生產的情況下，動態更新機台的 State Machine 定義或配方參數。
*   **執行計畫**:
    1. 修改 `DynamicWorkflowFactory` 支援 `UpdateDefinition`。
    2. 在 `BackgroundService` 中監控檔案變更事件。

### 3. 資料庫遷移 (Database Migration)
*   **現狀**: 使用 SQLite (`elsa.sqlite`)，適合開發測試。
*   **建議**: 在生產環境遷移至 **PostgreSQL** 或 **SQL Server**。
*   **價值**: 半導體廠需要高可用性 (HA) 與高併發寫入能力，SQLite 在大量 Log/Workflow Instance 下會成為效能瓶頸。

### 4. 真實 SECS/GEM Driver 整合
*   **現狀**: 使用 `MockDriver` 模擬。
*   **建議**: 定義 `IGemDriver` 介面並實作真實驅動層 (如 Cimetrix, SecsDriver 或開源方案)。
*   **價值**: `GemMessageService` 目前架構已經與業務邏輯解耦，只需替換掉底層 Driver 即可上線對接真實機台。

### 5. 安全性強化 (Security)
*   **現狀**: 啟用 Basic Auth 中介軟體，但無實際 Policy。
*   **建議**: 實作 **JWT Bearer Token** 驗證，並整合廠內 AD/LDAP。
*   **價值**: 避免未授權人員誤觸發 `LOAD_REQUEST` 或修改重要配方參數，符合資安規範。

### 6. 可觀測性 (Observability)
*   **現狀**: Console Logging。
*   **建議**: 整合 **OpenTelemetry** (Jaeger/Prometheus)。
*   **價值**: 當有多個設備 (Host, EAP, Equipment) 交互時，分散式追蹤能幫你快速定位 "指令卡在哪一段"，縮短 MTTR (Mean Time To Repair)。

---

## 🛠️ 實作優先級

1.  **Elsa Studio Dashboard**: 立即提升開發與除錯體驗。
2.  **Hot Reload**: 提升現場運維彈性。
3.  **Database Migration**: 上線前必須完成。
4.  **Security**: 上線前必須完成。
