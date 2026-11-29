using LP.SharedKernel.Features.IAM.Users.Dtos;
namespace LP.SharedKernel.Features.ControlPlane.Support;
public sealed record SupportResult(SupportGrantResponse Grant, LoginResponse? Session = null);
