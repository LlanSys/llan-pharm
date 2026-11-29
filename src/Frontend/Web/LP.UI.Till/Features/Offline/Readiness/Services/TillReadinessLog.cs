using Microsoft.Extensions.Logging;

namespace LP.UI.Till.Features.Offline.Readiness.Services;

internal static partial class TillReadinessLog
{
    [LoggerMessage(1, LogLevel.Warning, "Till storage readiness could not be checked.")]
    internal static partial void StorageCheckFailed(ILogger logger, Exception exception);
}
