namespace LP.Infrastructure.Contracts.Implementations.Common;

internal sealed record ClamAvEndpoint(
    string Host, int Port, bool UseTls, int TimeoutSeconds, int MaxDefinitionsAgeHours, long MaxFileBytes);
