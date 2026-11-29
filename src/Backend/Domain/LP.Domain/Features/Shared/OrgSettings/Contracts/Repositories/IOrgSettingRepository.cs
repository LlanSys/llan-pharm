using LP.Domain.Features.Shared.OrgSettings.Entities;
using LP.Domain.Shared.Contracts.Repositories;

namespace LP.Domain.Features.Shared.OrgSettings.Contracts.Repositories;

public interface IOrgSettingRepository : IRepository<OrgSetting>
{
    Task LockSettingAsync(string key, CancellationToken cancellationToken);
    Task RecordChangeAsync(OrgSettingChange change, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrgSettingChange>> GetChangesAsync(CancellationToken cancellationToken);
}
