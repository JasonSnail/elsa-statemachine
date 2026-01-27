using System.Diagnostics;

namespace ElsaStateMachine.Core.Telemetry;

public static class TelemetryConstants
{
    public const string ServiceName = "ElsaStateMachine.Core";
    public const string ServiceVersion = "1.0.0";

    public static readonly ActivitySource ActivitySource = new(ServiceName, ServiceVersion);
    public static readonly System.Diagnostics.Metrics.Meter Meter = new(ServiceName, ServiceVersion);

    public static readonly System.Diagnostics.Metrics.Counter<long> CarrierArrivedCounter = Meter.CreateCounter<long>("elsa.carrier.arrived", "carriers", "Number of carriers arrived/bound");
    public static readonly System.Diagnostics.Metrics.Counter<long> ControlJobCreatedCounter = Meter.CreateCounter<long>("elsa.job.cj.created", "jobs", "Number of ControlJobs created");
    public static readonly System.Diagnostics.Metrics.Counter<long> WaferTransferredCounter = Meter.CreateCounter<long>("elsa.wafer.transferred", "wafers", "Number of wafer transfers");
}
