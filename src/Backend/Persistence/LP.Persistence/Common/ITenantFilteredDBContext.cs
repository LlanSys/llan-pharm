namespace LP.Persistence.Common;

internal interface ITenantFilteredDBContext
{
    Guid CurrentTenantId { get; }
}
