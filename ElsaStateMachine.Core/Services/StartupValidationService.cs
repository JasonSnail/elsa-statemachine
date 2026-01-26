using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ElsaStateMachine.Core.Interfaces;

namespace ElsaStateMachine.Core.Services;

/// <summary>
/// Validates all workflow JSON configurations at application startup.
/// Throws WorkflowSchemaValidationException if any configuration is invalid.
/// </summary>
public class StartupValidationService : IHostedService
{
    private readonly IDynamicWorkflowFactory _factory;
    private readonly IWorkflowSchemaValidator _validator;
    private readonly ILogger<StartupValidationService> _logger;
    private readonly string _configDirectory;

    public StartupValidationService(
        IDynamicWorkflowFactory factory,
        IWorkflowSchemaValidator validator,
        ILogger<StartupValidationService> logger,
        IConfiguration configuration)
    {
        _factory = factory;
        _validator = validator;
        _logger = logger;
        _configDirectory = configuration["WorkflowConfigPath"] ?? "configs";
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, _configDirectory);
        
        if (!Directory.Exists(configPath))
        {
            _logger.LogWarning("[StartupValidation] Config directory not found: {Path}", configPath);
            return Task.CompletedTask;
        }

        var jsonFiles = Directory.GetFiles(configPath, "*.json")
            .Where(f => !f.EndsWith(".schema.json", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (jsonFiles.Count == 0)
        {
            _logger.LogInformation("[StartupValidation] No workflow JSON files found in {Path}", configPath);
            return Task.CompletedTask;
        }

        _logger.LogInformation("[StartupValidation] Validating {Count} workflow configuration(s)...", jsonFiles.Count);

        var errors = new List<(string File, Exception Error)>();

        foreach (var file in jsonFiles)
        {
            try
            {
                var json = File.ReadAllText(file);
                var definition = _factory.ParseDefinition(json);
                _validator.ValidateOrThrow(definition);
                _logger.LogInformation("[StartupValidation] ✓ {File}: OK", Path.GetFileName(file));
            }
            catch (Exception ex)
            {
                errors.Add((Path.GetFileName(file), ex));
                _logger.LogError(ex, "[StartupValidation] ✗ {File}: FAILED", Path.GetFileName(file));
            }
        }

        if (errors.Count > 0)
        {
            var message = $"Workflow configuration validation failed for {errors.Count} file(s): " +
                          string.Join(", ", errors.Select(e => e.File));
            throw new AggregateException(message, errors.Select(e => e.Error));
        }

        _logger.LogInformation("[StartupValidation] All workflow configurations validated successfully.");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
