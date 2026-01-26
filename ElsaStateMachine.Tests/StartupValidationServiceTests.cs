using Xunit;
using ElsaStateMachine.Core.Services;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models.Schema;
using ElsaStateMachine.Workflows.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System.IO;

namespace ElsaStateMachine.Tests;

/// <summary>
/// Unit tests for StartupValidationService.
/// </summary>
public class StartupValidationServiceTests
{
    private readonly Mock<IDynamicWorkflowFactory> _mockFactory;
    private readonly Mock<IWorkflowSchemaValidator> _mockValidator;
    private readonly Mock<ILogger<StartupValidationService>> _mockLogger;
    private readonly Mock<IConfiguration> _mockConfig;

    public StartupValidationServiceTests()
    {
        _mockFactory = new Mock<IDynamicWorkflowFactory>();
        _mockValidator = new Mock<IWorkflowSchemaValidator>();
        _mockLogger = new Mock<ILogger<StartupValidationService>>();
        _mockConfig = new Mock<IConfiguration>();
        
        // Default config returns "configs"
        _mockConfig.Setup(c => c["WorkflowConfigPath"]).Returns((string?)null);
    }

    [Fact]
    public async Task StartAsync_NonExistentDirectory_LogsWarningAndReturns()
    {
        // Arrange
        _mockConfig.Setup(c => c["WorkflowConfigPath"]).Returns("non_existent_dir");
        var service = new StartupValidationService(
            _mockFactory.Object,
            _mockValidator.Object,
            _mockLogger.Object,
            _mockConfig.Object);

        // Act - Should not throw
        await service.StartAsync(CancellationToken.None);

        // Assert - Validator should not be called
        _mockValidator.Verify(v => v.ValidateOrThrow(It.IsAny<WorkflowDefinition>()), Times.Never);
    }

    [Fact]
    public async Task StartAsync_ValidConfig_ValidatesSuccessfully()
    {
        // Arrange - Create temp directory with valid JSON
        var tempDir = Path.Combine(Path.GetTempPath(), $"test_configs_{Guid.NewGuid()}");
        Directory.CreateDirectory(tempDir);
        
        try
        {
            var jsonPath = Path.Combine(tempDir, "test.json");
            await File.WriteAllTextAsync(jsonPath, @"{""WorkflowId"": ""Test"", ""Nodes"": []}");

            _mockConfig.Setup(c => c["WorkflowConfigPath"]).Returns(tempDir);
            
            var definition = new WorkflowDefinition { WorkflowId = "Test" };
            _mockFactory.Setup(f => f.ParseDefinition(It.IsAny<string>())).Returns(definition);
            _mockValidator.Setup(v => v.ValidateOrThrow(It.IsAny<WorkflowDefinition>()));

            var service = new StartupValidationService(
                _mockFactory.Object,
                _mockValidator.Object,
                _mockLogger.Object,
                _mockConfig.Object);

            // Act
            await service.StartAsync(CancellationToken.None);

            // Assert
            _mockFactory.Verify(f => f.ParseDefinition(It.IsAny<string>()), Times.Once);
            _mockValidator.Verify(v => v.ValidateOrThrow(definition), Times.Once);
        }
        finally
        {
            // Cleanup
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task StartAsync_InvalidConfig_ThrowsAggregateException()
    {
        // Arrange - Create temp directory with JSON
        var tempDir = Path.Combine(Path.GetTempPath(), $"test_configs_{Guid.NewGuid()}");
        Directory.CreateDirectory(tempDir);
        
        try
        {
            var jsonPath = Path.Combine(tempDir, "invalid.json");
            await File.WriteAllTextAsync(jsonPath, @"{""WorkflowId"": """"}");

            _mockConfig.Setup(c => c["WorkflowConfigPath"]).Returns(tempDir);
            
            var definition = new WorkflowDefinition { WorkflowId = "" };
            _mockFactory.Setup(f => f.ParseDefinition(It.IsAny<string>())).Returns(definition);
            _mockValidator
                .Setup(v => v.ValidateOrThrow(It.IsAny<WorkflowDefinition>()))
                .Throws(new WorkflowSchemaValidationException(new SchemaValidationResult 
                { 
                    Errors = { new ValidationError { Code = "TEST", Message = "Test error" } } 
                }));

            var service = new StartupValidationService(
                _mockFactory.Object,
                _mockValidator.Object,
                _mockLogger.Object,
                _mockConfig.Object);

            // Act & Assert
            await Assert.ThrowsAsync<AggregateException>(() => service.StartAsync(CancellationToken.None));
        }
        finally
        {
            // Cleanup
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task StartAsync_SkipsSchemaJsonFiles()
    {
        // Arrange - Create temp directory with .schema.json file
        var tempDir = Path.Combine(Path.GetTempPath(), $"test_configs_{Guid.NewGuid()}");
        Directory.CreateDirectory(tempDir);
        
        try
        {
            var schemaPath = Path.Combine(tempDir, "workflow.schema.json");
            await File.WriteAllTextAsync(schemaPath, "{}");

            _mockConfig.Setup(c => c["WorkflowConfigPath"]).Returns(tempDir);

            var service = new StartupValidationService(
                _mockFactory.Object,
                _mockValidator.Object,
                _mockLogger.Object,
                _mockConfig.Object);

            // Act
            await service.StartAsync(CancellationToken.None);

            // Assert - Should not try to parse schema files
            _mockFactory.Verify(f => f.ParseDefinition(It.IsAny<string>()), Times.Never);
        }
        finally
        {
            // Cleanup
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task StopAsync_CompletesImmediately()
    {
        var service = new StartupValidationService(
            _mockFactory.Object,
            _mockValidator.Object,
            _mockLogger.Object,
            _mockConfig.Object);

        // Should complete without issues
        await service.StopAsync(CancellationToken.None);
    }
}
