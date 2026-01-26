Imports ElsaStateMachine.Core.Interfaces
Imports ElsaStateMachine.Core.Models
Imports ElsaStateMachine.Core.Services.Domain
Imports ElsaStateMachine.Core.StateMachines.E87_Carrier
Imports ElsaStateMachine.Core.StateMachines.E90_Substrate
Imports ElsaStateMachine.Core.StateMachines.E94_ControlJob
Imports ElsaStateMachine.Core.StateMachines.E40_ProcessJob
Imports Microsoft.Extensions.DependencyInjection
Imports System.Threading

''' <summary>
''' Mock driver for simulating SECS/GEM events and Domain Service operations.
''' Supports two modes:
''' 1. Event-based: Send SECS messages that trigger Elsa Workflows
''' 2. Domain-based: Directly call Domain Services (for integration testing)
''' </summary>
Public Class MockDriver
    Private ReadOnly _decoder As IGemDecoder
    Private ReadOnly _scopeFactory As IServiceScopeFactory

    Public Sub New(decoder As IGemDecoder, scopeFactory As IServiceScopeFactory)
        _decoder = decoder
        _scopeFactory = scopeFactory
    End Sub

    ' ============================================================
    ' Event-Based Simulation (triggers Elsa Workflows via SECS)
    ' ============================================================

    Private Async Function SendEvent(ceid As Integer, paramValue As String) As Task
        Dim reportList = SecsItem.List(SecsItem.ASCII(paramValue))
        Dim root = SecsItem.List(
            SecsItem.U4(1), 
            SecsItem.U4(CUInt(ceid)),
            reportList
        )

        Dim msg As New SecsMessage With {
            .Stream = 6,
            .Function = 11,
            .ReplyExpected = True,
            .Root = root
        }

        Console.WriteLine($"[MockDriver] Sending Event CEID={ceid} Value={paramValue}")

        Dim signal = _decoder.Decode(msg)
        If signal IsNot Nothing Then
            Console.WriteLine($"[MockDriver] Decoded Signal: {signal.EventName} CorrelationID: {signal.CorrelationId}")
            
            Using scope = _scopeFactory.CreateScope()
                Dim publisher = scope.ServiceProvider.GetRequiredService(Of ISignalPublisher)()
                Await publisher.PublishSignalAsync(signal.EventName, signal.Data, signal.CorrelationId)
            End Using
        Else
            Console.WriteLine("[MockDriver] Failed to decode message.")
        End If
    End Function

    Public Async Function SimulateLoadRequest(carrierId As String) As Task
        Await SendEvent(1001, carrierId)
    End Function

    Public Async Function SimulateBind(carrierId As String) As Task
        Await SendEvent(1002, carrierId)
    End Function

    Public Async Function SimulateJobStart(jobId As String) As Task
        Await SendEvent(2001, jobId)
    End Function

    Public Async Function SimulateJobComplete(jobId As String) As Task
        Await SendEvent(2002, jobId)
    End Function

    ' ============================================================
    ' Domain-Based Simulation (直接使用 Domain Services)
    ' 適用於整合測試，無需 Elsa Workflow
    ' ============================================================

    ''' <summary>
    ''' 模擬 FOUP 到達並完成 Bind (完整 E87 流程)
    ''' </summary>
    Public Async Function SimulateCarrierArrivalAndBind(carrierId As String, Optional setAutoMode As Boolean = True) As Task
        Console.WriteLine($"[MockDriver.Domain] Simulating Carrier {carrierId} arrival and bind...")
        
        Using scope = _scopeFactory.CreateScope()
            Dim carrierService = scope.ServiceProvider.GetRequiredService(Of CarrierDomainService)()
            
            ' Bind (auto-advances through Arrival -> IdRead -> Bind)
            Await carrierService.BindCarrierAsync(carrierId)
            
            ' Read SlotMap
            Await carrierService.UpdateStateAsync(carrierId, E87Trigger.SlotMapRead)
            
            ' Optionally set to Auto mode
            If setAutoMode Then
                Await carrierService.SetAccessModeAsync(carrierId, E87AccessMode.Auto)
            End If
            
            Console.WriteLine($"[MockDriver.Domain] Carrier {carrierId} ready for processing")
        End Using
    End Function

    ''' <summary>
    ''' 模擬完整 Control Job 生命週期
    ''' </summary>
    Public Async Function SimulateControlJobLifecycle(cjId As String, carrierId As String) As Task
        Console.WriteLine($"[MockDriver.Domain] Creating and executing ControlJob {cjId}...")
        
        Using scope = _scopeFactory.CreateScope()
            Dim jobService = scope.ServiceProvider.GetRequiredService(Of JobDomainService)()
            
            ' Create CJ
            Await jobService.CreateControlJobAsync(cjId, carrierId)
            
            ' Select and Start
            Await jobService.UpdateControlJobStateAsync(cjId, E94Trigger.Select)
            Await jobService.UpdateControlJobStateAsync(cjId, E94Trigger.Start)
            
            Console.WriteLine($"[MockDriver.Domain] ControlJob {cjId} is now executing")
        End Using
    End Function

    ''' <summary>
    ''' 模擬 Process Job 從建立到執行中
    ''' </summary>
    Public Async Function SimulateProcessJobStart(pjId As String, cjId As String, recipeId As String) As Task
        Console.WriteLine($"[MockDriver.Domain] Creating and starting ProcessJob {pjId}...")
        
        Using scope = _scopeFactory.CreateScope()
            Dim jobService = scope.ServiceProvider.GetRequiredService(Of JobDomainService)()
            
            ' Create PJ
            Await jobService.CreateProcessJobAsync(pjId, cjId, recipeId)
            
            ' Advance to Processing
            Await jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.DefineOK)
            Await jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.Queue)
            Await jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.StartSetup)
            Await jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.SetupComplete)
            
            Console.WriteLine($"[MockDriver.Domain] ProcessJob {pjId} is now processing")
        End Using
    End Function

    ''' <summary>
    ''' 模擬單片 Wafer 完整製程 (Transfer In -> Process -> Transfer Out)
    ''' </summary>
    Public Async Function SimulateWaferProcess(waferId As String, carrierId As String, slot As Integer) As Task
        Console.WriteLine($"[MockDriver.Domain] Processing Wafer {waferId} from slot {slot}...")
        
        Using scope = _scopeFactory.CreateScope()
            Dim waferService = scope.ServiceProvider.GetRequiredService(Of WaferDomainService)()
            
            ' Create and track
            Await waferService.CreateOrGetWaferAsync(waferId, carrierId, slot)
            
            ' Transfer In
            Await waferService.UpdateWaferStateAsync(waferId, E90Trigger.TransferIn)
            Console.WriteLine($"  [Wafer {waferId}] Transferred to work station")
            
            ' Process
            Await waferService.UpdateWaferStateAsync(waferId, E90Trigger.StartProcess)
            Console.WriteLine($"  [Wafer {waferId}] Processing started")
            
            ' Complete
            Await waferService.UpdateWaferStateAsync(waferId, E90Trigger.CompleteProcess)
            Console.WriteLine($"  [Wafer {waferId}] Processing completed")
            
            ' Transfer Out
            Await waferService.UpdateWaferStateAsync(waferId, E90Trigger.TransferOut)
            Console.WriteLine($"  [Wafer {waferId}] Transferred to destination")
        End Using
    End Function

    ''' <summary>
    ''' 模擬完整 FOUP 生產週期 (從到達到卸載)
    ''' </summary>
    Public Async Function SimulateFullProductionCycle(
        carrierId As String, 
        cjId As String, 
        pjId As String, 
        recipeId As String, 
        waferCount As Integer) As Task
        
        Console.WriteLine($"[MockDriver.Domain] ========================================")
        Console.WriteLine($"[MockDriver.Domain] Starting full production cycle for {carrierId}")
        Console.WriteLine($"[MockDriver.Domain] ========================================")
        
        ' 1. Carrier Arrival & Bind
        Await SimulateCarrierArrivalAndBind(carrierId, True)
        
        ' 2. Create Jobs
        Await SimulateControlJobLifecycle(cjId, carrierId)
        Await SimulateProcessJobStart(pjId, cjId, recipeId)
        
        ' 3. Start Carrier Access
        Using scope = _scopeFactory.CreateScope()
            Dim carrierService = scope.ServiceProvider.GetRequiredService(Of CarrierDomainService)()
            Await carrierService.UpdateStateAsync(carrierId, E87Trigger.ProceedWithCarrier)
        End Using
        
        ' 4. Process Wafers
        For slot As Integer = 1 To waferCount
            Dim waferId = $"W-{carrierId}-{slot:D3}"
            Await SimulateWaferProcess(waferId, carrierId, slot)
        Next
        
        ' 5. Complete Jobs
        Using scope = _scopeFactory.CreateScope()
            Dim jobService = scope.ServiceProvider.GetRequiredService(Of JobDomainService)()
            Await jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.Complete)
            Await jobService.UpdateControlJobStateAsync(cjId, E94Trigger.Complete)
        End Using
        
        ' 6. Unload Carrier
        Using scope = _scopeFactory.CreateScope()
            Dim carrierService = scope.ServiceProvider.GetRequiredService(Of CarrierDomainService)()
            Await carrierService.UpdateStateAsync(carrierId, E87Trigger.CarrierProcessingComplete)
            Await carrierService.UpdateStateAsync(carrierId, E87Trigger.UnloadRequest)
        End Using
        
        Console.WriteLine($"[MockDriver.Domain] ========================================")
        Console.WriteLine($"[MockDriver.Domain] Production cycle for {carrierId} completed!")
        Console.WriteLine($"[MockDriver.Domain] ========================================")
    End Function
End Class
