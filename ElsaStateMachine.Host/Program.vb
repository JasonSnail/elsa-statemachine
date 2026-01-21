Imports Microsoft.Extensions.Hosting
Imports Microsoft.Extensions.DependencyInjection
Imports Microsoft.Extensions.Configuration
Imports Elsa.Extensions
Imports ElsaStateMachine.Core.Interfaces
Imports ElsaStateMachine.Core.Services
Imports ElsaStateMachine.Core.Models
Imports ElsaStateMachine.Workflows.Services
Imports ElsaStateMachine.Workflows.Workflows
Imports System.IO
Imports System.Text.Json
Imports Elsa.EntityFrameworkCore.Extensions
Imports Elsa.EntityFrameworkCore.Modules.Management
Imports Elsa.EntityFrameworkCore.Modules.Runtime
Imports Elsa.EntityFrameworkCore.Modules.Identity

Module Program
    Sub Main(args As String())
        Dim appHost = Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder(args) _
            .ConfigureServices(Sub(context, services)
                ' Load Configuration
                Dim configText = File.ReadAllText("gem_config.json")
                Dim gemConfig = JsonSerializer.Deserialize(Of GemModelConfig)(configText)
                services.AddSingleton(gemConfig)

                ' Core Services
                services.AddSingleton(Of IGemDecoder, S6F11Decoder)()
                services.AddSingleton(Of ISemiconductorStateService, SemiconductorStateService)()
                services.AddSingleton(Of IPendingSignalStore, PendingSignalStore)()
                services.AddHostedService(Of WorkflowStarterService)()
                
                ' Elsa Services
                services.AddElsa(Sub(elsa)
                                     ' Database Connection String
                                     Dim connectionString = "Data Source=elsa.sqlite"

                                     ' Configure Workflow Management with SQLite
                                     elsa.UseWorkflowManagement(Sub(management)
                                                                    management.UseEntityFrameworkCore(Sub(ef)
                                                                                                          ef.UseSqlite(connectionString)
                                                                                                          ef.RunMigrations = True
                                                                                                      End Sub)
                                                                End Sub)

                                     ' Configure Workflow Runtime with SQLite (for Bookmarks)
                                     elsa.UseWorkflowRuntime(Sub(runtime)
                                                                 runtime.UseEntityFrameworkCore(Sub(ef)
                                                                                                    ef.UseSqlite(connectionString)
                                                                                                    ef.RunMigrations = True
                                                                                                End Sub)
                                                             End Sub)
                                     
                                     ' Use Identity (required for Management)
                                     elsa.UseIdentity(Sub(identity)
                                                          identity.UseEntityFrameworkCore(Sub(ef)
                                                                                              ef.UseSqlite(connectionString)
                                                                                              ef.RunMigrations = True
                                                                                          End Sub)
                                                          identity.TokenOptions = Sub(options)
                                                                                      options.SigningKey = "very-secure-signing-key-for-dev-only-12345"
                                                                                      options.AccessTokenLifetime = TimeSpan.FromDays(1)
                                                                                  End Sub
                                                      End Sub)
                                     
                                     ' Register Workflows
                                     elsa.AddWorkflow(Of FoupWorkflow)()
                                     elsa.AddWorkflow(Of LotWorkflow)()
                                     elsa.AddWorkflow(Of WaferWorkflow)()
                                 End Sub)

                ' Workflow Services (that depend on Elsa)
                services.AddSingleton(Of ISignalPublisher, ElsaSignalPublisher)()
                
                ' Driver
                services.AddSingleton(Of MockDriver)()

            End Sub) _
            .Build()

        ' Start the host (and Elsa runtime)
        appHost.Start()

        Console.WriteLine("Elsa StateMachine Host Started.")

        ' Note: FoupWorkflow started via WorkflowStarterService

        
        ' Run Simulation
        Dim driver = appHost.Services.GetRequiredService(Of MockDriver)()
        
        System.Threading.Thread.Sleep(2000) 
        
        Console.WriteLine("Simulating E87 Sequence...")
        
        ' 1. Load Request
        driver.SimulateLoadRequest("FOO-CARRIER-01").GetAwaiter().GetResult()
        
        System.Threading.Thread.Sleep(1000)
        
        ' 2. Bind
        driver.SimulateBind("FOO-CARRIER-01").GetAwaiter().GetResult()
        
        System.Threading.Thread.Sleep(2000)
        
        ' 3. Process Job Start (Lot Workflow)
        ' Logic: FoupWorkflow spawned LotWorkflow with LotID = "L-" + CarrierID
        driver.SimulateJobStart("L-FOO-CARRIER-01").GetAwaiter().GetResult()
        
        System.Threading.Thread.Sleep(2000)
        
        ' 4. Process Job Complete
        driver.SimulateJobComplete("L-FOO-CARRIER-01").GetAwaiter().GetResult()

        Console.WriteLine("Press Enter to exit...")
        Console.ReadLine()

        appHost.StopAsync().GetAwaiter().GetResult()
    End Sub
End Module
