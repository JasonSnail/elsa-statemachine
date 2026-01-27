Namespace Legacy
    ''' <summary>
    ''' Simulates a legacy VB.NET Module with global variables.
    ''' This represents the existing code we want to integrate with.
    ''' </summary>
    Public Module GlobalVariables
        Public ProductionCount As Integer = 0
        Public SystemState As String = "IDLE"
        Public CurrentRecipe As String = "DEFAULT_RECIPE"
        Public IsAlarm As Boolean = False
        Public IsReady As Boolean = True

        ' Simulates legacy business logic
        Public Sub UpdateDashboard()
            Console.WriteLine($"[LEGACY DASHBOARD] Count: {ProductionCount}, State: {SystemState}")
        End Sub
    End Module
End Namespace
