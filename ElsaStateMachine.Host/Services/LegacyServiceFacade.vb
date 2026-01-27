Imports ElsaStateMachine.Core.Interfaces
Imports ElsaStateMachine.Host.Legacy

Namespace Services
    ''' <summary>
    ''' Service Facade adapting legacy global state for use in Elsa Workflows.
    ''' Handles locking and encapsulation of legacy logic.
    ''' </summary>
    Public Class LegacyServiceFacade
        Implements ILegacyService

        Private ReadOnly _lock As New Object()

        Public Function CheckMachineStatusForStart() As Boolean Implements ILegacyService.CheckMachineStatusForStart
            ' Encapsulate legacy logic: Ready and No Alarm
            Return GlobalVariables.IsReady AndAlso Not GlobalVariables.IsAlarm
        End Function

        Public Sub IncrementProductionCount(lotId As String) Implements ILegacyService.IncrementProductionCount
            SyncLock _lock
                GlobalVariables.ProductionCount += 1
                GlobalVariables.SystemState = "RUNNING"
                
                ' Simulate some legacy side-effects
                Console.WriteLine($"[LEGACY] Production incremented for Lot {lotId}. Total: {GlobalVariables.ProductionCount}")
                GlobalVariables.UpdateDashboard()
            End SyncLock
        End Sub

        Public Sub UpdateRecipeParameters(recipeName As String) Implements ILegacyService.UpdateRecipeParameters
            SyncLock _lock
                GlobalVariables.CurrentRecipe = recipeName
                Console.WriteLine($"[LEGACY] Recipe updated to: {recipeName}")
            End SyncLock
        End Sub
    End Class
End Namespace
