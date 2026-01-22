# Elsa StateMachine - 半導體自動化工作流引擎

> SEMI E87/E40/E9 Compliant Workflow Engine powered by Elsa 3.0

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)](https://dotnet.microsoft.com/)
[![Elsa](https://img.shields.io/badge/Elsa-3.5.3-blue)](https://elsa-workflows.github.io/elsa-core/)
[![Tests](https://img.shields.io/badge/Tests-82%20Passing-green)]()

## 📋 概述

本專案將 Elsa 3.0 工作流引擎整合至半導體設備自動化控制系統，支援 SEMI 標準狀態機管理和動態工作流配置。

### 核心特性

- ✅ **動態工作流工廠** - 從 JSON 配置動態建立工作流
- ✅ **SEMI E9 狀態驗證** - 設備狀態轉換驗證
- ✅ **Multi-tier 事件路由** - CEID-based 分層路由
- ✅ **JSON Schema 驗證** - 工作流定義完整性檢查
- ✅ **EPT 效能追蹤** - OEE/可用性/吞吐量計算

## 🏗️ 專案結構

```
ElsaStateMachine/
├── ElsaStateMachine.Core/       # 核心邏輯 (C#)
├── ElsaStateMachine.Workflows/  # Elsa 工作流 (C#)
├── ElsaStateMachine.Host/       # VB.NET 主機
├── ElsaStateMachine.Tests/      # 單元測試 (82 tests)
└── docs/                        # 文件
```

## ⚡ 快速開始

### 環境需求

- .NET 8.0 SDK
- Visual Studio 2022 / VS Code

### 建置與執行

```bash
# 建置
dotnet build ElsaStateMachine.sln

# 執行測試
dotnet test ElsaStateMachine.Tests/ElsaStateMachine.Tests.csproj

# 啟動主機
dotnet run --project ElsaStateMachine.Host
```

## 📚 文件

| 文件 | 說明 |
|------|------|
| [Architecture_PRDv3.md](docs/Architecture_PRDv3.md) | PRD v3.0 架構設計 |
| [implementation_checklist.md](docs/implementation_checklist.md) | 實作完成清單 |
| [task_checklist.md](docs/task_checklist.md) | 任務清單 |
| [PRD3.md](PRD3.md) | 產品需求文件 v3.0 |

## 🧪 測試覆蓋

| 模組 | 測試數 |
|------|--------|
| Dynamic Workflow Factory | 12 |
| Equipment State Validator | 23 |
| Event Router | 24 |
| Schema Validator | 13 |
| EPT Metrics Calculator | 10 |
| **Total** | **82** |

## 📝 JSON 工作流範例

```json
{
  "WorkflowId": "FoupWorkflow",
  "Type": "PerInstance",
  "SEMI_Standard": "E87",
  "CorrelationKey": "CarrierID",
  "Nodes": [
    {
      "Id": "Start",
      "Type": "WriteLine",
      "Props": { "Text": "Workflow Started" }
    }
  ],
  "Edges": [
    { "From": "Start", "To": "WaitLoad" }
  ]
}
```

## 📄 授權

MIT License
