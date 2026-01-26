Imports ElsaStateMachine.Core.Interfaces
Imports Microsoft.Extensions.Hosting
Imports Microsoft.Extensions.Logging
Imports System.Threading

''' <summary>
''' Background service for simulation mode.
''' Runs the E87 simulation sequence independently of HTTP requests.
''' This is optional and can be disabled in production.
''' </summary>
Public Class SimulationHostedService
    Inherits BackgroundService

    Private ReadOnly _driver As MockDriver
    Private ReadOnly _logger As ILogger(Of SimulationHostedService)
    Private ReadOnly _config As SimulationConfig

    Public Sub New(driver As MockDriver, logger As ILogger(Of SimulationHostedService), config As SimulationConfig)
        _driver = driver
        _logger = logger
        _config = config
    End Sub

    Protected Overrides Async Function ExecuteAsync(stoppingToken As CancellationToken) As Task
        If Not _config.Enabled Then
            _logger.LogInformation("[Simulation] Simulation mode is disabled.")
            Return
        End If

        _logger.LogInformation("[Simulation] Starting E87 simulation sequence in {Delay}ms...", _config.StartDelayMs)
        
        Try
            ' Wait for system startup
            Await Task.Delay(_config.StartDelayMs, stoppingToken)

            _logger.LogInformation("[Simulation] Simulating E87 Sequence...")

            ' 1. Load Request
            Await _driver.SimulateLoadRequest("FOO-CARRIER-01")
            Await Task.Delay(_config.StepDelayMs, stoppingToken)

            ' 2. Bind
            Await _driver.SimulateBind("FOO-CARRIER-01")
            Await Task.Delay(_config.StepDelayMs * 2, stoppingToken)

            ' 3. Process Job Start (Lot Workflow)
            Await _driver.SimulateJobStart("L-FOO-CARRIER-01")
            Await Task.Delay(_config.StepDelayMs * 2, stoppingToken)

            ' 4. Process Job Complete
            Await _driver.SimulateJobComplete("L-FOO-CARRIER-01")

            _logger.LogInformation("[Simulation] E87 simulation sequence completed.")

        Catch ex As OperationCanceledException
            _logger.LogInformation("[Simulation] Simulation cancelled.")
        Catch ex As Exception
            _logger.LogError(ex, "[Simulation] Error during simulation.")
        End Try
    End Function
End Class

''' <summary>
''' Configuration for simulation mode.
''' </summary>
Public Class SimulationConfig
    ''' <summary>
    ''' Enable or disable simulation mode.
    ''' </summary>
    Public Property Enabled As Boolean = False

    ''' <summary>
    ''' Delay before starting simulation (ms).
    ''' </summary>
    Public Property StartDelayMs As Integer = 2000

    ''' <summary>
    ''' Delay between simulation steps (ms).
    ''' </summary>
    Public Property StepDelayMs As Integer = 1000
End Class
