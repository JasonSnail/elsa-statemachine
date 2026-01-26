# C# Elsa Server 分離架構實作計劃

## 背景

VB.NET 的 lambda 語法與 Elsa 的某些擴充方法（如 `UseDefaultAuthentication()`）不相容，因此將 Elsa 配置邏輯抽離至獨立的 C# 類別庫，VB.NET 專案作為主入口點調用。

---

## 架構變更

```mermaid
graph LR
    A[VB.NET Host<br/>Program.vb] -->|調用| B[C# Server<br/>ElsaServerConfiguration]
    B --> C[Elsa Workflow Engine]
    A --> D[GEM Services]
    A --> E[API Services]
```

---

## Proposed Changes

### [NEW] ElsaStateMachine.Server (C# 類別庫)

#### [NEW] [ElsaStateMachine.Server.csproj](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Server/ElsaStateMachine.Server.csproj)

新建 C# 類別庫專案，包含 Elsa 相關 NuGet 套件：
- `Elsa` 3.5.3
- `Elsa.Identity` 3.5.3
- `Elsa.Workflows.Api` 3.5.3
- `Elsa.EntityFrameworkCore.Sqlite` 3.5.3

#### [NEW] [ElsaServerConfiguration.cs](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Server/ElsaServerConfiguration.cs)

封裝所有 Elsa 配置邏輯為 `IServiceCollection` 擴充方法：

```csharp
public static class ElsaServerConfiguration
{
    public static IServiceCollection AddElsaServer(
        this IServiceCollection services,
        string connectionString,
        Action<ElsaOptionsBuilder>? configure = null)
    {
        services.AddElsa(elsa =>
        {
            // Workflow Management
            elsa.UseWorkflowManagement(m => m.UseEntityFrameworkCore(ef => {
                ef.UseSqlite(connectionString);
                ef.RunMigrations = true;
            }));
            
            // Identity with Default Authentication
            elsa.UseIdentity(identity => {
                identity.UseEntityFrameworkCore(ef => {
                    ef.UseSqlite(connectionString);
                    ef.RunMigrations = true;
                });
                identity.TokenOptions = opts => {
                    opts.SigningKey = "...";
                    opts.AccessTokenLifetime = TimeSpan.FromDays(1);
                };
            });
            
            // 可使用 VB.NET 難以表達的方法
            elsa.UseDefaultAuthentication();
            elsa.UseWorkflowsApi();
            
            configure?.Invoke(elsa);
        });
        
        return services;
    }
}
```

---

### [MODIFY] ElsaStateMachine.Host (VB.NET)

#### [MODIFY] [ElsaStateMachine.Host.vbproj](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Host/ElsaStateMachine.Host.vbproj)

- 移除 Elsa 相關 NuGet 套件
- 新增對 `ElsaStateMachine.Server` 的專案參考

#### [MODIFY] [Program.vb](file:///Users/jayceonchang/VibeCode/elsa-statemachine/ElsaStateMachine.Host/Program.vb)

簡化 `ConfigureElsaServices` 方法：

```vb
Private Sub ConfigureElsaServices(services As IServiceCollection)
    ' 調用 C# 擴充方法
    services.AddElsaServer(
        "Data Source=elsa.sqlite",
        Sub(elsa)
            elsa.AddWorkflow(Of FoupWorkflow)()
            elsa.AddWorkflow(Of LotWorkflow)()
            elsa.AddWorkflow(Of WaferWorkflow)()
        End Sub)
    
    services.AddScoped(Of ISignalPublisher, ElsaSignalPublisher)()
End Sub
```

---

## Verification Plan

### Automated Tests

| 測試項目 | 命令 |
|---------|------|
| 編譯測試 | `dotnet build ElsaStateMachine.sln` |
| 單元測試 | `dotnet test ElsaStateMachine.Tests` |

### Manual Verification

```bash
# 1. 啟動 Host
cd ElsaStateMachine.Host
dotnet run

# 2. 驗證 Health Check
curl http://localhost:5005/health

# 3. 驗證 Elsa API
curl http://localhost:5005/elsa/api/workflow-definitions

# 4. 驗證 Swagger UI
open http://localhost:5005/swagger
```

### 驗證清單

- [ ] `dotnet build` 成功無錯誤
- [ ] Health API 回傳 `{"status":"healthy"}`
- [ ] Elsa Workflow Definitions API 正常回應
- [ ] Swagger UI 可正常存取
- [ ] 執行 Simulation 測試 Workflow 流程
