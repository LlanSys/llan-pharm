using LP.Domain.Features.ControlPlane.Kyc.Entities;
using LP.Domain.Features.ControlPlane.WorkTasks.Entities;
using LP.Domain.Features.ControlPlane.Auditing.Contracts.Repositories;
using LP.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;
using System;
using LP.Domain.Features.ControlPlane.Tenants.Entities;
using LP.Domain.Shared.Contracts.Repositories;
using System.Threading;
using System.Threading.Tasks;
using LP.Domain.Features.ControlPlane.Modules.Entities;
using LP.Domain.Features.ControlPlane.Support.Entities;

namespace LP.Domain.Features.ControlPlane.Contracts;

public interface IControlPlaneUnitOfWork : IDisposable, IAsyncDisposable
{
    IRepository<OperationalTaskAssignment> TaskAssignments
    {
        get;
    }
    IRepository<OperationalTaskAssignmentEvent> TaskAssignmentEvents
    {
        get;
    }
    IRepository<KycRetentionPolicy> KycRetentionPolicies
    {
        get;
    }
    IRepository<KycRetentionPolicySelection> KycRetentionPolicySelection
    {
        get;
    }
    IRepository<KycRetentionCase> KycRetentionCases
    {
        get;
    }
    IRepository<KycRetentionAudit> KycRetentionAudit
    {
        get;
    }
    IRepository<KycUploadReservation> KycUploadReservations
    {
        get;
    }
    IRepository<KycDocument> KycDocuments
    {
        get;
    }
    IRepository<KycDocumentReview> KycDocumentReviews
    {
        get;
    }
    IRepository<KycSubmissionLink> KycSubmissionLinks
    {
        get;
    }
    IRepository<SupportGrant> SupportGrants
    {
        get;
    }
    IRepository<SupportAudit> SupportAudit
    {
        get;
    }
    IRepository<ModuleCatalogueEntry> Catalogue
    {
        get;
    }
    IRepository<ModuleFeatureFlag> FeatureFlags
    {
        get;
    }
    IRepository<ModuleDefinition> Modules
    {
        get;
    }
    IRepository<TenantModule> TenantModules
    {
        get;
    }
    IRepository<TenantAdministratorInvitation> AdministratorInvitations
    {
        get;
    }
    ITenantRepository Tenants
    {
        get;
    }
    IDeploymentStampRepository DeploymentStamps
    {
        get;
    }
    IImpersonationRecordRepository ImpersonationRecords
    {
        get;
    }

    Task<int> CompleteAsync(CancellationToken cancellationToken = default);
}
