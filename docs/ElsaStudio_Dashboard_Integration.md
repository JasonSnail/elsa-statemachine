# Elsa Studio Dashboard 整合指南

> **建立日期**: 2026-01-26
> **版本**: 1.0

本文件說明如何使用 Docker Compose 整合 Elsa Studio Dashboard，提供視覺化的工作流程管理介面。

---

## 1. 架構說明

我們採用官方推薦的容器化部署方式：

*   **ElsaStateMachine.Host**: 您的後端服務，負責執行工作流程與 SEMI 邏輯。
*   **Elsa Studio**: 官方提供的 Blazor WebAssembly Dashboard 容器 (Nginx Hosting)。

兩者透過 REST API 進行通訊。

## 2. 快速啟動

### 前置需求
*   Docker Desktop (已安裝並執行中)

### 啟動指令
在專案根目錄下執行：

```bash
docker-compose up -d
```

### 訪問位址
*   **Elsa Studio Dashboard**: [http://localhost:5001](http://localhost:5001)
*   **Web Host API**: [http://localhost:5000/swagger](http://localhost:5000/swagger)

---

## 3. 設定詳解

### docker-compose.yml

```yaml
services:
  # 官方 Dashboard
  elsa-studio:
    image: ghcr.io/elsa-workflows/elsa-studio-v3:latest
    ports:
      - "5001:80"
    environment:
      # 指向 Host 的 API 位址 (瀏覽器可訪問的位址)
      - ELSA__SERVER__BASEADDRESS=http://localhost:5000/elsa/api

  # 您的 Host 應用程式
  elsa-web-host:
    build: 
      context: .
      dockerfile: Dockerfile
    ports:
      - "5000:5000"
    environment:
      - ASPNETCORE_URLS=http://+:5000
    volumes:
      # 掛載 config 目錄，支援熱重啟 (需配合 FileSystemWatcher)
      - ./ElsaStateMachine.Host/configs:/app/configs
```

### Host 端配置 (已完成)

為了讓 Studio 能夠連線，Host 端已完成以下設定：
1.  **CORS**: 允許 `AnyOrigin` / `AnyMethod` / `AnyHeader`。
2.  **API**: 啟用 `Elsa.Workflows.Api` 並配置 `CustomSchemaIds` 避免 Swagger 衝突。
3.  **Auth**: 啟用基礎驗證中介軟體。

---

## 4. 常見問題

### Q: Dashboard 顯示 "Network Error" 或無法連線？
*   **检查**: 確認 Host 是否正確啟動 (訪問 http://localhost:5000/health)。
*   **CORS**: 確認瀏覽器 Console 是否有 CORS 錯誤。
*   **URL**: 確認 `ELSA__SERVER__BASEADDRESS` 設定為瀏覽器可訪問的 Host 位址。

### Q: 如何更新 Workflow 定義？
*   **JSON 修改**: 直接修改本機 `configs/` 目錄下的 JSON 檔案，重啟 Host 容器即可生效。
*   **Dashboard 修改**: 目前專案配置為唯讀 (JSON Provider)，Dashboard 上的修改不會寫回 JSON 檔案 (需實作 Saver 介面)。

### Q: 為什麼不使用 NuGet 套件直接整合？
*   **原因**: Elsa Studio 的 Blazor Wasm NuGet 套件依賴複雜，且版本間 API 變動頻繁。使用官方 Docker Image 是最穩定、最易於維護的部署方式，也符合微服務架構原則。
