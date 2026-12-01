namespace LP.Infrastructure.Contracts.Implementations.Common;

internal sealed record ClamAvResult(
    ClamAvVerdict Verdict, string Engine, string Definitions, DateTimeOffset? DefinitionsAt, string Reason);
