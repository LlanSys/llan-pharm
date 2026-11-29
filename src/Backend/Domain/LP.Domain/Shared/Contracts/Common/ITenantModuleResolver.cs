using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LP.Domain.Shared.Contracts.Common;

public interface ITenantModuleResolver
{
    Task<IReadOnlyList<string>> GetEnabledModulesAsync(CancellationToken cancellationToken = default);
}
