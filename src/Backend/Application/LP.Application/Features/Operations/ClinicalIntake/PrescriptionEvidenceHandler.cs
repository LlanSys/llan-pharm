using System.Security.Cryptography;
using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using LP.Domain.Features.Operations.ClinicalIntake.Enums;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

internal sealed class PrescriptionEvidenceHandler(
    IOperationsUnitOfWork unit,
    ICurrentTenantProvider tenant,
    ICurrentActorProvider actor,
    IActiveHumanAccount accounts,
    IPrescriptionEvidenceProtector protector,
    IPrescriptionEvidenceScanner scanner,
    TimeProvider clock) :
    IRequestHandler<UploadPrescriptionEvidenceCommand, AppResponse<PrescriptionEvidenceResponse>>,
    IRequestHandler<CheckPrescriptionEvidenceCommand, AppResponse<PrescriptionEvidenceResponse>>,
    IRequestHandler<ListPrescriptionEvidenceQuery, AppResponse<IReadOnlyList<PrescriptionEvidenceResponse>>>,
    IRequestHandler<DownloadPrescriptionEvidenceQuery, AppResponse<PrescriptionEvidenceDownload>>
{
    private const string Unavailable = "Prescription evidence is unavailable for this draft or branch.";
    private const string NotReady = "This file has no current clean safety result.";

    public async Task<AppResponse<PrescriptionEvidenceResponse>> Handle(UploadPrescriptionEvidenceCommand command,
        CancellationToken ct)
    {
        if (command.Length is < 1 or > PrescriptionEvidenceLimits.MaxBytes)
        {
            return Fail<PrescriptionEvidenceResponse>("Choose a file within the 2 MiB limit.");
        }

        var bytes = new byte[checked((int)command.Length)];

        try
        {
            try
            {
                await command.Content.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
            }
            catch (EndOfStreamException)
            {
                return Fail<PrescriptionEvidenceResponse>("The file upload was incomplete.");
            }

            var extra = new byte[1];

            if (await command.Content.ReadAsync(extra, ct).ConfigureAwait(false) != 0)
            {
                return Fail<PrescriptionEvidenceResponse>("The file upload length did not match.");
            }

            var contentType = GetContentType(bytes);

            if (contentType is null)
            {
                return Fail<PrescriptionEvidenceResponse>("Choose a PDF, PNG, or JPEG file.");
            }

            var checksum = Convert.ToHexString(SHA256.HashData(bytes));
            return await UnderScope(command.BranchId, command.IntakeId, async now =>
            {
                var prior = await unit.PrescriptionEvidenceRecords.FirstOrDefaultAsync(
                    x => x.OperationId == command.OperationId, ct).ConfigureAwait(false);

                if (prior is not null)
                {
                    return prior.IntakeId == command.IntakeId && prior.CreatedBy == actor.ActorId
                        && prior.Checksum == checksum && prior.Length == bytes.Length
                        ? AppResponses.Success(ToResponse(prior, now))
                        : Fail<PrescriptionEvidenceResponse>("This upload already has different details.");
                }

                var existing = await unit.PrescriptionEvidenceRecords.ListAsync(q => q
                    .Where(x => x.IntakeId == command.IntakeId).Select(x => x.Id)
                    .Take(PrescriptionEvidenceLimits.MaxFilesPerDraft), ct).ConfigureAwait(false);

                if (existing.Count >= PrescriptionEvidenceLimits.MaxFilesPerDraft)
                {
                    return Fail<PrescriptionEvidenceResponse>("This draft has reached its attachment limit.");
                }

                var id = Guid.CreateVersion7();
                var record = new PrescriptionEvidence(id, command.OperationId, command.IntakeId, contentType,
                    bytes.Length, checksum, protector.Protect(tenant.TenantId, id, bytes), actor.ActorId, now)
                {
                    TenantId = tenant.TenantId
                };

                await unit.PrescriptionEvidenceRecords.CreateAsync(record, ct).ConfigureAwait(false);
                await unit.CompleteAsync(ct).ConfigureAwait(false);
                return AppResponses.Success(ToResponse(record, now));
            }, ct).ConfigureAwait(false);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public async Task<AppResponse<PrescriptionEvidenceResponse>> Handle(CheckPrescriptionEvidenceCommand command,
        CancellationToken ct)
    {
        var lease = Guid.CreateVersion7();
        var claim = await UnderScope(command.BranchId, command.IntakeId, async now =>
        {
            var record = await Find(command.IntakeId, command.EvidenceId, ct).ConfigureAwait(false);

            if (record is null)
            {
                return Fail<PrescriptionEvidence>(Unavailable);
            }

            if (record.TryBeginCheck(lease, actor.ActorId, now))
            {
                await unit.PrescriptionEvidenceRecords.UpdateAsync(record, ct).ConfigureAwait(false);
                await unit.CompleteAsync(ct).ConfigureAwait(false);
            }

            return AppResponses.Success(record);
        }, ct).ConfigureAwait(false);

        if (!claim.IsSuccess || claim.Data is not { } leased)
        {
            return Fail<PrescriptionEvidenceResponse>(Unavailable);
        }

        if (leased.LeaseId != lease)
        {
            return AppResponses.Success(ToResponse(leased, clock.GetUtcNow()));
        }

        var result = await CheckContentsAsync(leased, ct).ConfigureAwait(false);
        return await UnderScope(command.BranchId, command.IntakeId, async now =>
        {
            var record = await Find(command.IntakeId, command.EvidenceId, ct).ConfigureAwait(false);

            if (record is null)
            {
                return Fail<PrescriptionEvidenceResponse>(Unavailable);
            }

            if (record.TryFinishCheck(lease, result.Status, result.Engine, result.Definitions, actor.ActorId, now))
            {
                await unit.PrescriptionEvidenceRecords.UpdateAsync(record, ct).ConfigureAwait(false);
                await unit.CompleteAsync(ct).ConfigureAwait(false);
            }

            return AppResponses.Success(ToResponse(record, now));
        }, ct).ConfigureAwait(false);
    }

    public Task<AppResponse<IReadOnlyList<PrescriptionEvidenceResponse>>> Handle(ListPrescriptionEvidenceQuery query,
        CancellationToken ct)
    {
        return UnderScope<IReadOnlyList<PrescriptionEvidenceResponse>>(query.BranchId, query.IntakeId, async now =>
        {
            var items = await unit.PrescriptionEvidenceRecords.ListAsync(q => q
                .Where(x => x.IntakeId == query.IntakeId)
                .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
                .Take(PrescriptionEvidenceLimits.MaxFilesPerDraft)
                .Select(x => new
                {
                    x.Id, x.ContentType, x.Length, x.CreatedAt, x.CheckedAt, x.RetryAfter, x.Status, x.LeaseUntil
                }), ct).ConfigureAwait(false);

            return AppResponses.Success<IReadOnlyList<PrescriptionEvidenceResponse>>(items.Select(x =>
                new PrescriptionEvidenceResponse(x.Id, x.ContentType, x.Length, DisplayStatus(x.Status,
                    x.LeaseUntil, now), x.CreatedAt, x.CheckedAt, x.RetryAfter)).ToArray());
        }, ct);
    }

    public Task<AppResponse<PrescriptionEvidenceDownload>> Handle(DownloadPrescriptionEvidenceQuery query,
        CancellationToken ct)
    {
        return UnderScope(query.BranchId, query.IntakeId, async _ =>
        {
            var record = await Find(query.IntakeId, query.EvidenceId, ct).ConfigureAwait(false);

            if (record is null)
            {
                return Fail<PrescriptionEvidenceDownload>(Unavailable);
            }

            if (record.Status != PrescriptionEvidenceStatus.Clean)
            {
                return Fail<PrescriptionEvidenceDownload>(NotReady);
            }

            var content = OpenVerified(record, tenant.TenantId, protector);

            if (content is null)
            {
                return Fail<PrescriptionEvidenceDownload>("The stored file failed integrity verification.");
            }

            var extension = record.ContentType switch
            {
                "application/pdf" => "pdf",
                "image/png" => "png",
                _ => "jpg"
            };

            return AppResponses.Success(new PrescriptionEvidenceDownload(content, record.ContentType,
                $"prescription-evidence.{extension}"));
        }, ct);
    }

    private async Task<PrescriptionScanResult> CheckContentsAsync(PrescriptionEvidence record, CancellationToken ct)
    {
        var content = OpenVerified(record, tenant.TenantId, protector);

        if (content is null)
        {
            return new PrescriptionScanResult(PrescriptionEvidenceStatus.RetryRequired, null, null);
        }

        try
        {
            using var stream = new MemoryStream(content, writable: false);
            return await scanner.ScanAsync(stream, ct).ConfigureAwait(false);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(content);
        }
    }

    internal static byte[]? OpenVerified(PrescriptionEvidence record, Guid tenantId, IPrescriptionEvidenceProtector protector)
    {
        var content = protector.TryUnprotect(tenantId, record.Id, record.ProtectedContent);

        if (content is null)
        {
            return null;
        }

        if (content.Length == record.Length && Convert.ToHexString(SHA256.HashData(content)) == record.Checksum
            && GetContentType(content) == record.ContentType)
        {
            return content;
        }

        CryptographicOperations.ZeroMemory(content);
        return null;
    }

    private Task<PrescriptionEvidence?> Find(Guid intakeId, Guid evidenceId, CancellationToken ct)
    {
        return unit.PrescriptionEvidenceRecords.FirstOrDefaultAsync(
            x => x.IntakeId == intakeId && x.Id == evidenceId, ct);
    }

    private Task<AppResponse<T>> UnderScope<T>(Guid branchId, Guid intakeId,
        Func<DateTimeOffset, Task<AppResponse<T>>> operation, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var now = clock.GetUtcNow();

            if (!await accounts.IsEligibleAsync(actor.ActorId, ct).ConfigureAwait(false)
                || !await ClinicalIntakeScope.CanUseBranchAsync(unit, branchId, actor.ActorId, now, ct)
                    .ConfigureAwait(false)
                || !await unit.PrescriptionIntakes.AnyAsync(x => x.Id == intakeId && x.BranchId == branchId, ct)
                    .ConfigureAwait(false))
            {
                return Fail<T>(Unavailable);
            }

            return await operation(now).ConfigureAwait(false);
        }, ct);
    }

    private static PrescriptionEvidenceResponse ToResponse(PrescriptionEvidence record, DateTimeOffset now)
    {
        return new PrescriptionEvidenceResponse(record.Id, record.ContentType, record.Length,
            DisplayStatus(record.Status, record.LeaseUntil, now), record.CreatedAt, record.CheckedAt, record.RetryAfter);
    }

    private static string DisplayStatus(PrescriptionEvidenceStatus status, DateTimeOffset? leaseUntil,
        DateTimeOffset now)
    {
        return status == PrescriptionEvidenceStatus.Checking && leaseUntil <= now
            ? nameof(PrescriptionEvidenceStatus.RetryRequired)
            : status.ToString();
    }

    private static string? GetContentType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith("%PDF-"u8))
        {
            return "application/pdf";
        }

        if (bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }))
        {
            return "image/png";
        }

        return bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff }) ? "image/jpeg" : null;
    }

    private static AppResponse<T> Fail<T>(string message)
    {
        return AppResponses.Failure<T>(message);
    }
}
