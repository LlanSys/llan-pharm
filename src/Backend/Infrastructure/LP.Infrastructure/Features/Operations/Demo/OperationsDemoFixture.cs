using LP.Application.Features.ControlPlane.Demo;
using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.Operations.DataContext;
using LP.SharedKernel.Features.ControlPlane.Demo;
using Microsoft.EntityFrameworkCore;

namespace LP.Infrastructure.Features.Operations.Demo;

/// <summary>Makes sure the demo workspace has one fictional legal owner with two branches. It never removes what demo users added.</summary>
internal sealed class OperationsDemoFixture(OperationsDBContext context, ICurrentTenantProvider tenant, TimeProvider clock) : IDemoFixture
{
    internal const string OwnerCode = "MWANGAZA";
    private const string Actor = "demo-setup";
    private static readonly (string Code, string Name)[] Branches = [("WESTGATE", "Westgate Road (demo)"), ("RIVERSIDE", "Riverside (demo)")];

    public int Version => 1;

    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        if (tenant.TenantId != DemoWorkspace.TenantId)
        {
            throw new InvalidOperationException("Demo fixtures cannot target a customer workspace.");
        }

        var owner = await context.LegalOwners.FirstOrDefaultAsync(item => item.Code == OwnerCode, cancellationToken).ConfigureAwait(false);

        if (owner is null)
        {
            owner = new LegalOwner(OwnerCode, "Mwangaza Community Pharmacy Ltd (fictional demo)", "DEMO-PVT-0001", Actor) { TenantId = tenant.TenantId };
            context.LegalOwners.Add(owner);
        }

        foreach (var (code, name) in Branches)
        {
            var branch = await context.Branches.FirstOrDefaultAsync(item => item.Code == code, cancellationToken).ConfigureAwait(false);

            if (branch is null)
            {
                branch = new PharmacyBranch { TenantId = tenant.TenantId, Code = code, Name = name, CreatedBy = Actor };
                context.Branches.Add(branch);
            }

            branch.BindOwner(owner.Id, "Africa/Nairobi", Actor, clock.GetUtcNow());
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
