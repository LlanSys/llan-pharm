namespace LP.Domain.Features.Accounting.Assets.Enums;

/// <summary>A sale brings money in, a write-off does not, and a correction takes a wrongly registered asset off the register.</summary>
public enum AssetDisposalKind
{
    Sale = 1,
    WriteOff = 2,
    Correction = 3
}
