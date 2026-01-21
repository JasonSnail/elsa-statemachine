Imports ElsaStateMachine.Core.Interfaces
Imports ElsaStateMachine.Core.Models
Imports System.Threading

Public Class MockDriver
    Private ReadOnly _decoder As IGemDecoder
    Private ReadOnly _publisher As ISignalPublisher

    Public Sub New(decoder As IGemDecoder, publisher As ISignalPublisher)
        _decoder = decoder
        _publisher = publisher
    End Sub

    ' Helper to send event
    Private Async Function SendEvent(ceid As Integer, paramValue As String) As Task
        Dim reportList = SecsItem.List(SecsItem.ASCII(paramValue))
        Dim root = SecsItem.List(
            SecsItem.U4(1), 
            SecsItem.U4(CUInt(ceid)), ' CEID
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
            Await _publisher.PublishSignalAsync(signal.EventName, signal.Data, signal.CorrelationId)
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
End Class
