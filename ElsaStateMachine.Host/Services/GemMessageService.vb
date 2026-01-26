Imports ElsaStateMachine.Core.Interfaces
Imports ElsaStateMachine.Core.Models
Imports Microsoft.Extensions.DependencyInjection
Imports Microsoft.Extensions.Hosting
Imports Microsoft.Extensions.Logging
Imports System.Threading
Imports System.Threading.Channels

''' <summary>
''' Background service for processing SECS/GEM messages.
''' Runs on a dedicated thread, completely independent of HTTP requests.
''' This is the core service for real equipment communication.
''' </summary>
Public Class GemMessageService
    Inherits BackgroundService

    Private ReadOnly _decoder As IGemDecoder
    Private ReadOnly _scopeFactory As IServiceScopeFactory
    Private ReadOnly _logger As ILogger(Of GemMessageService)
    Private ReadOnly _messageChannel As Channel(Of SecsMessageWrapper)

    ''' <summary>
    ''' Channel for receiving SECS messages from the equipment driver.
    ''' </summary>
    Public ReadOnly Property MessageChannel As ChannelWriter(Of SecsMessageWrapper)
        Get
            Return _messageChannel.Writer
        End Get
    End Property

    Public Sub New(
        decoder As IGemDecoder,
        scopeFactory As IServiceScopeFactory,
        logger As ILogger(Of GemMessageService))

        _decoder = decoder
        _scopeFactory = scopeFactory
        _logger = logger

        ' Unbounded channel for high-throughput message processing
        _messageChannel = Channel.CreateUnbounded(Of SecsMessageWrapper)(New UnboundedChannelOptions With {
            .SingleReader = True,
            .SingleWriter = False
        })
    End Sub

    Protected Overrides Async Function ExecuteAsync(stoppingToken As CancellationToken) As Task
        _logger.LogInformation("[GEM] GemMessageService started. Listening for SECS/GEM events...")

        Try
            ' Process messages from the channel using a while loop
            While Not stoppingToken.IsCancellationRequested
                Dim msg As SecsMessageWrapper = Nothing
                
                ' Try to read from channel with cancellation support
                If Await _messageChannel.Reader.WaitToReadAsync(stoppingToken) Then
                    While _messageChannel.Reader.TryRead(msg)
                        Await ProcessMessageAsync(msg, stoppingToken)
                    End While
                End If
            End While
        Catch ex As OperationCanceledException
            _logger.LogInformation("[GEM] GemMessageService stopping...")
        Catch ex As Exception
            _logger.LogError(ex, "[GEM] Critical error in GemMessageService.")
            Throw
        End Try

        _logger.LogInformation("[GEM] GemMessageService stopped.")
    End Function

    Private Async Function ProcessMessageAsync(wrapper As SecsMessageWrapper, stoppingToken As CancellationToken) As Task
        Try
            Dim signal = _decoder.Decode(wrapper.Message)

            If signal IsNot Nothing Then
                _logger.LogDebug("[GEM] Decoded: {EventName} | CorrelationId: {CorrelationId}",
                    signal.EventName, signal.CorrelationId)

                ' Create a scope for Scoped services
                Using scope = _scopeFactory.CreateScope()
                    Dim publisher = scope.ServiceProvider.GetRequiredService(Of ISignalPublisher)()
                    Await publisher.PublishSignalAsync(signal.EventName, signal.Data, signal.CorrelationId)
                End Using
            Else
                _logger.LogWarning("[GEM] Failed to decode SECS message S{Stream}F{Function}",
                    wrapper.Message.Stream, wrapper.Message.Function)
            End If

            ' Call the completion callback if provided
            wrapper.OnCompleted?.Invoke()

        Catch ex As Exception
            _logger.LogError(ex, "[GEM] Error processing message.")
            wrapper.OnError?.Invoke(ex)
        End Try
    End Function

    ''' <summary>
    ''' Enqueue a SECS message for processing.
    ''' This method is thread-safe and non-blocking.
    ''' </summary>
    Public Function EnqueueMessageAsync(message As SecsMessage, Optional onCompleted As Action = Nothing, Optional onError As Action(Of Exception) = Nothing) As ValueTask
        Return _messageChannel.Writer.WriteAsync(New SecsMessageWrapper With {
            .Message = message,
            .ReceivedAt = DateTime.UtcNow,
            .OnCompleted = onCompleted,
            .OnError = onError
        })
    End Function
End Class

''' <summary>
''' Wrapper for SECS messages with metadata.
''' </summary>
Public Class SecsMessageWrapper
    Public Property Message As SecsMessage
    Public Property ReceivedAt As DateTime
    Public Property OnCompleted As Action
    Public Property OnError As Action(Of Exception)
End Class
