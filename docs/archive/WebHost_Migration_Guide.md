# Web Host 遷移與架構說明

> **版本**: 1.0.0  
> **更新日期**: 2026-01-26  
> **文件狀態**: 正式發布

---

## 1. 📋 專案概述

本文件說明 `ElsaStateMachine.Host` 從 Console Application 遷移至 ASP.NET Core Web Host 的架構變更、新增功能及操作指南。此遷移旨在提供更強大的整合能力，同時確保核心 SEMI/GEM 事件處理的即時性與穩定性。

---

## 2. 🏗️ 系統架構

採用 **混合式架構 (Hybrid Architecture)**，結合 ASP.NET Core 的 HTTP 處理能力與 BackgroundService 的長期執行能力。

```
┌─────────────────────────────────────────────────────┐
│                    Web Host                          │
├─────────────────────────────────────────────────────┤
│  ┌──────────────────┐   ┌──────────────────────────┐│
│  │   Kestrel        │   │  BackgroundServices      ││
│  │   (HTTP API)     │   │  ════════════════════    ││
│  │   Thread Pool    │   │  • GemMessageService     ││
│  │                  │   │    (獨立 Thread)         ││
│  │  /api/workflow/* │   │  • WorkflowStarterService││
│  │  /api/simulation │   │  • StartupValidation     ││
│  │  /api/state      │   │  • SimulationService     ││
│  │  /health         │   │    (可選)                ││
│  └────────┬─────────┘   └──────────┬───────────────┘│
│           │                        │                 │
│           └────────┬───────────────┘                 │
│                    ↓                                 │
│  ┌──────────────────────────────────────────────────┐│
│  │           Shared Services (Scoped/Singleton)     ││
│  │  • ISignalPublisher (Scoped)                     ││
│  │  • ISemiconductorStateService (Singleton)        ││
│  │  • IPendingSignalStore (Singleton)               ││
│  └──────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────┘
```

### 關鍵元件說明

1.  **GemMessageService**:
    *   **職責**: 負責接收與處理 SECS/GEM 訊息。
    *   **技術**: 使用 `System.Threading.Channels` 實現生產者-消費者模式，確保訊息處理與 HTTP 請求完全解耦，提供高吞吐量與低延遲。
    *   **執行環境**: 獨立執行緒 (BackgroundService)。

2.  **Web API (Kestrel)**:
    *   **職責**: 提供外部系統整合介面 (MES/EAP) 及監控端點。
    *   **技術**: ASP.NET Core Minimal APIs。

3.  **Workflow Runtime**:
    *   **職責**: 執行 Elsa 工作流程。
    *   **技術**: Elsa Core 3.x，透過 `WorkflowStarterService` 監聽信號並觸發流程。

---

## 3. ✨ 新增功能 (Features)

本次遷移涵蓋以下主要功能增強：

### 3.1 Web Host 整合
*   將專案類型轉換為 `Microsoft.NET.Sdk.Web`。
*   整合 Swagger UI (僅在 Development 模式下啟用)。
*   實作 Health Checks (`/health`)。

### 3.2 REST API 端點
提供完整的 API 支援，分為四大類：

| 群組 | 方法 | 端點 | 說明 |
|:---|:---:|:---|:---|
| **Health** | GET | `/health` | 系統健康檢查 |
| **Simulation** | POST | `/api/simulation/load-request/{carrierId}` | 模擬 FOUP 載入請求 |
| **Simulation** | POST | `/api/simulation/bind/{carrierId}` | 模擬 FOUP 綁定 |
| **Simulation** | POST | `/api/simulation/job-start/{jobId}` | 模擬 Job 開始 |
| **Simulation** | POST | `/api/simulation/job-complete/{jobId}` | 模擬 Job 完成 |
| **State** | GET | `/api/state/{entityType}/{entityId}` | 查詢實體狀態 (Carrier, Equipment, etc.) |
| **Elsa Native** | GET/POST | `/elsa/api/*` | Elsa 官方標準 API (Workflow Definitions, Instances, Identity) |
| **Workflow (Custom)** | GET | `/api/workflow/preview/{workflowId}` | 取得 Elsa DSL 預覽 |
| **Workflow** | POST | `/api/workflow/preview` | JSON 定義轉換為 Elsa DSL |
| **Workflow** | GET | `/api/workflow/activities` | 列出可用 Activity 類型 |
| **Workflow** | POST | `/api/workflow/validate` | 驗證工作流程定義 |
| **Workflow** | GET | `/api/workflow/configs` | 列出系統內的配置檔案 |

### 3.3 技術優化
*   **DI Scope 修復**: 解決了 BackgroundService (Singleton) 無法直接注入 Scoped 服務的問題。
*   **Elsa Native API**: 啟用 `Elsa.Workflows.Api` 並整合 FastEndpoints，提供標準 dashboard 所需的 API 介面。
*   **配置管理**: 引入 `appsettings.json` 與 `appsettings.Development.json` 進行環境區隔。

---

## 4. 🚀 啟動與操作指南

### 4.1 開發模式 (Development)
啟用 Swagger UI 與模擬服務。

```bash
cd ElsaStateMachine.Host
ASPNETCORE_ENVIRONMENT=Development dotnet run
```
*   **Swagger UI**: http://localhost:5000/swagger
*   **Health Check**: http://localhost:5000/health

### 4.2 生產模式 (Production)
僅啟用核心服務與 API，停用 Swagger 與模擬器。

```bash
cd ElsaStateMachine.Host
dotnet run
```
*(或設定環境變數 `ASPNETCORE_ENVIRONMENT=Production`)*

---

## 5. 🔍 驗證與測試

系統已通過完整單元測試驗證：
*   **總測試數**: 105
*   **通過**: 105
*   **失敗**: 0

測試範圍涵蓋：Schema 驗證、DSL 轉換、Activity 反射註冊、狀態機邏輯。
