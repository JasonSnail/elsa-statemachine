using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ElsaStateMachine.Studio;
using Elsa.Studio.Core.BlazorWasm.Extensions;
using Elsa.Studio.Shell.Extensions;
using Elsa.Studio.Workflows.Extensions;
using Elsa.Studio.Dashboard.Extensions;
using Elsa.Studio.Login.BlazorWasm.Extensions;
using Elsa.Studio.Extensions;
using Microsoft.Extensions.DependencyInjection;

// using Elsa.Studio.Shell; // Reverted
// using Elsa.Studio.Workflows; // Reverted
// ...

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<ElsaStateMachine.Studio.App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Register Elsa Studio
// Use explicit builder.Services.AddElsaStudio if available?
// Or maybe it is AddElsaStudio(builder.Services)?
// Standard pattern:
builder.Services.AddElsaStudio(options =>
{
    options.ConfigureBackend(backend =>
    {
        backend.Url = new Uri("http://localhost:5000/elsa/api");
    });
});

builder.Services.AddElsaStudioShell();
builder.Services.AddElsaStudioDashboard();
builder.Services.AddElsaStudioWorkflows();
builder.Services.AddElsaStudioLogin();

await builder.Build().RunAsync();
