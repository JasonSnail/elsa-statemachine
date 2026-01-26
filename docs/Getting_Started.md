# 啟動指南

## 快速啟動

```bash
# 1. 進入專案目錄
cd /Users/jayceonchang/VibeCode/elsa-statemachine

# 2. 編譯專案
dotnet build ElsaStateMachine.sln

# 3. 啟動 Host
cd ElsaStateMachine.Host
dotnet run
```

---

## 驗證啟動成功

| 端點 | 用途 | 預期結果 |
|------|------|---------|
| http://localhost:5005/health | Health Check | `{"status":"healthy"}` |
| http://localhost:5005/swagger | Swagger UI | API 文件頁面 |

```bash
# Health Check
curl http://localhost:5005/health

# Simulation 測試
curl -X POST http://localhost:5005/api/simulation/load-request/FOUP001
```

---

## 專案依賴關係

```
ElsaStateMachine.Host (VB.NET) - 主入口點
├── ElsaStateMachine.Server (C#) - Elsa 配置封裝
│   ├── ElsaStateMachine.Core
│   └── ElsaStateMachine.Workflows
├── ElsaStateMachine.Core (C#) - 核心介面和模型
└── ElsaStateMachine.Workflows (C#) - Elsa Activities
```

---

## 環境需求

- .NET 8.0 SDK
- SQLite（自動產生 `elsa.sqlite`）

---

## 常見問題

### Q: 為什麼需要 ElsaStateMachine.Server 專案？
**A**: VB.NET 的 lambda 語法與 Elsa 的某些擴充方法（如 `UseDefaultAuthentication()`）不相容。Server 專案將 Elsa 配置封裝在 C# 中，VB.NET 只需調用 `AddElsaServer()` 擴充方法。

### Q: Studio 專案編譯失敗怎麼辦？
**A**: Studio 專案是獨立的 Blazor WASM 應用，可使用 Docker 部署。Host 專案不依賴 Studio。

### Q: 資料庫在哪裡？
**A**: SQLite 資料庫檔案 `elsa.sqlite` 位於 `ElsaStateMachine.Host/` 目錄，首次啟動時自動建立。
