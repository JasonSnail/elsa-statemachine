Imports Microsoft.AspNetCore.Builder
Imports Microsoft.AspNetCore.Http
Imports Microsoft.Extensions.DependencyInjection
Imports Microsoft.Extensions.Hosting
Imports Microsoft.Extensions.Configuration
Imports Microsoft.Extensions.Logging
Imports Elsa.Extensions
Imports ElsaStateMachine.Core.Interfaces
Imports ElsaStateMachine.Core.Services
Imports ElsaStateMachine.Core.Models
Imports ElsaStateMachine.Core.Api
Imports ElsaStateMachine.Workflows.Services
Imports ElsaStateMachine.Workflows.Workflows
Imports ElsaStateMachine.Workflows.Activities
Imports ElsaStateMachine.Server
Imports System.IO
Imports System.Text.Json
Imports Elsa.EntityFrameworkCore.Extensions
Imports Elsa.EntityFrameworkCore.Modules.Management
Imports Elsa.EntityFrameworkCore.Modules.Runtime
Imports Elsa.EntityFrameworkCore.Modules.Identity
Imports Microsoft.OpenApi.Models
Imports FastEndpoints
Imports Elsa.Identity.Entities
Imports Elsa.Identity.Contracts

Module Program
    Sub Main(args As String())
        Dim builder = WebApplication.CreateBuilder(args)

        ' =====================================================
        ' Configure Services
        ' =====================================================

        ConfigureGemServices(builder.Services)
        ConfigureSchemaServices(builder.Services)
        ConfigureElsaServices(builder.Services)
        ConfigureApiServices(builder.Services)
        ConfigureSimulation(builder.Services, builder.Configuration)
        ConfigureLegacyServices(builder.Services)

        Dim app = builder.Build()

        ' =====================================================
        ' Configure HTTP Pipeline
        ' =====================================================
        app.UseCors("CorsPolicy")
        app.UseAuthentication()
        app.UseAuthorization()

        ' Enable Swagger UI
        If app.Environment.IsDevelopment() Then
            app.UseSwagger()
            app.UseSwaggerUI(Sub(options)
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "ElsaStateMachine API v1")
                options.RoutePrefix = "swagger"
            End Sub)
        End If

        ' Configure Metrics Endpoint (/metrics)
        app.UseElsaOpenTelemetry()

        ' Map API Endpoints
        app.MapWorkflowApi()
        ' 使用 Elsa 專用的 Pipeline 配置，確保正確映射 /elsa/api/* 路由
        app.UseElsaFastEndpointsApi()
        MapAdditionalEndpoints(app)

        ' Health check
        app.MapGet("/health", Function() Results.Ok(New With {
            .status = "healthy",
            .timestamp = DateTime.UtcNow,
            .version = "1.0.0"
        })).WithTags("Health")

        ' =====================================================
        ' Start Application
        ' =====================================================



        System.Console.WriteLine("==============================================")
        System.Console.WriteLine("  ElsaStateMachine Web Host")

        System.Console.WriteLine("==============================================")
        System.Console.WriteLine($"  Environment: {app.Environment.EnvironmentName}")
        System.Console.WriteLine($"  Swagger UI:  http://localhost:5005/swagger")
        System.Console.WriteLine($"  Health:      http://localhost:5005/health")
        System.Console.WriteLine("==============================================")

        app.Run()
    End Sub

    ''' <summary>
    ''' Configure core GEM/SECS services.
    ''' These services handle equipment communication.
    ''' </summary>
    Private Sub ConfigureGemServices(services As IServiceCollection)
        ' Load GEM Configuration
        Dim configText = File.ReadAllText("gem_config.json")
        Dim gemConfig = JsonSerializer.Deserialize(Of GemModelConfig)(configText)
        services.AddSingleton(gemConfig)

        ' Core GEM Services
        services.AddSingleton(Of IGemDecoder, S6F11Decoder)()
        services.AddSingleton(Of ISemiconductorStateService, SemiconductorStateService)()
        services.AddSingleton(Of IPendingSignalStore, PendingSignalStore)()

        ' GEM Message Processing (dedicated background service)
        services.AddSingleton(Of GemMessageService)()
        services.AddHostedService(Function(sp) sp.GetRequiredService(Of GemMessageService)())

        ' Workflow Starter
        services.AddHostedService(Of WorkflowStarterService)()
    End Sub

    ''' <summary>
    ''' Configure Schema Enhancement services.
    ''' </summary>
    Private Sub ConfigureSchemaServices(services As IServiceCollection)
        ' Activity Builder with Reflection-based auto-discovery
        services.AddSingleton(Of IActivityBuilder)(Function(sp)
            Return New ReflectionActivityBuilder(
                sp,
                GetType(UpdateSemiState).Assembly)
        End Function)

        ' Dynamic Workflow Factory
        services.AddSingleton(Of IDynamicWorkflowFactory, DynamicWorkflowFactory)()

        ' Schema Validator
        services.AddSingleton(Of IWorkflowSchemaValidator, WorkflowSchemaValidator)()

        ' DSL Converter
        services.AddSingleton(Of IWorkflowDslConverter, WorkflowDslConverter)()

        ' Startup Validation
        services.AddHostedService(Of StartupValidationService)()
    End Sub

    ''' <summary>
    ''' Configure Elsa Workflow Engine.
    ''' 使用 C# ElsaServerConfiguration 擴充方法，解決 VB.NET lambda 語法不相容問題。
    ''' </summary>
    Private Sub ConfigureElsaServices(services As IServiceCollection)
        Dim connectionString = "Data Source=elsa.sqlite"

        ' 調用 C# 擴充方法配置 Elsa Server
        services.AddElsaServer(connectionString, Sub(elsa)
            ' Register Workflows
            elsa.AddWorkflow(Of FoupWorkflow)()
            elsa.AddWorkflow(Of LotWorkflow)()
            elsa.AddWorkflow(Of WaferWorkflow)()
        End Sub)

        ' Signal Publisher - must be Scoped because IStimulusSender is Scoped in Elsa
        services.AddScoped(Of ISignalPublisher, ElsaSignalPublisher)()
    End Sub

    ''' <summary>
    ''' Configure API services (Swagger, etc.).
    ''' </summary>
    Private Sub ConfigureApiServices(services As IServiceCollection)
        services.AddEndpointsApiExplorer()
        services.AddEndpointsApiExplorer()
        services.AddCors(Sub(options)
            options.AddPolicy("CorsPolicy", Sub(policy)
                policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()
            End Sub)
        End Sub)
        services.AddAuthorization() ' Required by FastEndpoints/Elsa
        services.AddAuthentication() ' Required by FastEndpoints/Elsa
        
        ' Configure FastEndpoints to scan Elsa assemblies and Host assembly
        services.AddElsaFastEndpoints(GetType(Program).Assembly)

        services.AddSwaggerGen(Sub(options)
            options.CustomSchemaIds(Function(x) x.FullName) ' Fix SchemaId conflicts
            options.SwaggerDoc("v1", New OpenApiInfo With {
                .Title = "ElsaStateMachine API",
                .Version = "v1",
                .Description = "REST API for SEMI E9/E87/E40 workflow management",
                .Contact = New OpenApiContact With {
                    .Name = "ElsaStateMachine",
                    .Email = "support@example.com"
                }
            })
        End Sub)
    End Sub

    ''' <summary>
    ''' Configure optional simulation services.
    ''' </summary>
    Private Sub ConfigureSimulation(services As IServiceCollection, configuration As IConfiguration)
        ' Simulation Config
        Dim simConfig = New SimulationConfig With {
            .Enabled = configuration.GetValue(Of Boolean)("Simulation:Enabled", False),
            .StartDelayMs = configuration.GetValue(Of Integer)("Simulation:StartDelayMs", 2000),
            .StepDelayMs = configuration.GetValue(Of Integer)("Simulation:StepDelayMs", 1000)
        }
        services.AddSingleton(simConfig)

        ' Mock Driver (for simulation and testing)
        services.AddSingleton(Of MockDriver)()

        ' Simulation Service (only runs if enabled)
        services.AddHostedService(Of SimulationHostedService)()
    End Sub

    ''' <summary>
    ''' Map additional API endpoints.
    ''' </summary>
    Private Sub MapAdditionalEndpoints(app As WebApplication)
        ' Simulation control endpoints
        Dim simGroup = app.MapGroup("/api/simulation").WithTags("Simulation")

        simGroup.MapPost("/load-request/{carrierId}", Async Function(carrierId As String, driver As MockDriver) As Task(Of IResult)
            Await driver.SimulateLoadRequest(carrierId)
            Return Results.Ok(New With {.message = $"Load request sent for {carrierId}"})
        End Function).WithName("SimulateLoadRequest").WithSummary("Simulate FOUP load request")

        simGroup.MapPost("/bind/{carrierId}", Async Function(carrierId As String, driver As MockDriver) As Task(Of IResult)
            Await driver.SimulateBind(carrierId)
            Return Results.Ok(New With {.message = $"Bind sent for {carrierId}"})
        End Function).WithName("SimulateBind").WithSummary("Simulate FOUP bind")

        simGroup.MapPost("/job-start/{jobId}", Async Function(jobId As String, driver As MockDriver) As Task(Of IResult)
            Await driver.SimulateJobStart(jobId)
            Return Results.Ok(New With {.message = $"Job start sent for {jobId}"})
        End Function).WithName("SimulateJobStart").WithSummary("Simulate job start")

        simGroup.MapPost("/job-complete/{jobId}", Async Function(jobId As String, driver As MockDriver) As Task(Of IResult)
            Await driver.SimulateJobComplete(jobId)
            Return Results.Ok(New With {.message = $"Job complete sent for {jobId}"})
        End Function).WithName("SimulateJobComplete").WithSummary("Simulate job complete")

        ' State query endpoints
        Dim stateGroup = app.MapGroup("/api/state").WithTags("State")

        stateGroup.MapGet("/{entityType}/{entityId}", Function(
            entityType As String, 
            entityId As String, 
            stateService As ISemiconductorStateService) As IResult

            Dim state As String = ""
            Select Case entityType.ToLower()
                Case "carrier"
                    state = stateService.GetCarrierState(entityId)
                Case "equipment"
                    state = stateService.GetEquipmentState(entityId)
                Case "job", "lot"
                    state = stateService.GetJobState(entityId)
                Case "wafer"
                    state = stateService.GetWaferState(entityId)
                Case Else
                    Return Results.BadRequest(New With {.message = $"Unknown entity type: {entityType}"})
            End Select
            
            If String.IsNullOrEmpty(state) Then
                Return Results.NotFound(New With {.message = $"{entityType}:{entityId} not found"})
            End If
            Return Results.Ok(New With {
                .entityType = entityType,
                .entityId = entityId,
                .state = state,
                .timestamp = DateTime.UtcNow
            })
        End Function).WithName("GetEntityState").WithSummary("Get current state of an entity")
    End Sub
    ' (CreateAdminUserAsync removed)


    ''' <summary>
    ''' Configure Legacy Integration Services.
    ''' </summary>
    Private Sub ConfigureLegacyServices(services As IServiceCollection)
        ' Register the Legacy Facade as the implementation of ILegacyService
        services.AddSingleton(Of ILegacyService, Services.LegacyServiceFacade)()
    End Sub

End Module
