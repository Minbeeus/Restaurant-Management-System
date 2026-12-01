using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Logging;

namespace Restaurant.Web.Services;

public class CrashLoggingCircuitHandler : CircuitHandler
{
    private readonly ILogger<CrashLoggingCircuitHandler> _logger;

    public CrashLoggingCircuitHandler(ILogger<CrashLoggingCircuitHandler> logger)
    {
        _logger = logger;
    }

    public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _logger.LogWarning("Circuit {CircuitId} went down.", circuit.Id);
        return base.OnConnectionDownAsync(circuit, cancellationToken);
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Circuit {CircuitId} closed.", circuit.Id);
        return base.OnCircuitClosedAsync(circuit, cancellationToken);
    }
}
