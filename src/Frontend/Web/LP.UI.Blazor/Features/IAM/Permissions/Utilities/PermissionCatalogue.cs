using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Permissions.Dtos;

namespace LP.UI.Blazor.Features.IAM.Permissions.Utilities;

/// <summary>Loads every active permission, page by page, for pickers that must offer the whole catalogue.</summary>
internal static class PermissionCatalogue
{
    public const int PageSize = 100;

    public static async Task<AppResponse<IReadOnlyList<PermissionResponse>>> LoadAllActiveAsync(
        Func<PermissionSearchRequest, Task<AppResponse<PagedResponse<PermissionResponse, Guid>>>> search)
    {
        ArgumentNullException.ThrowIfNull(search);
        var permissions = new List<PermissionResponse>();
        Guid? cursor = null;
        while (true)
        {
            var response = await search(new PermissionSearchRequest(IsActive: true, PageSize: PageSize, Cursor: cursor)).ConfigureAwait(false);
            if (!response.IsSuccess || response.Data is null)
            {
                return AppResponses.Failure<IReadOnlyList<PermissionResponse>>(response.Message ?? "We could not load permissions.");
            }

            permissions.AddRange(response.Data.Items);
            Guid? next = response.Data.HasNextPage ? response.Data.NextCursor : null;
            // A repeated cursor would loop forever; stop with what has loaded.
            if (next is null || next == cursor) break;
            cursor = next;
        }

        return AppResponses.Success<IReadOnlyList<PermissionResponse>>(permissions
            .DistinctBy(permission => permission.Key, StringComparer.OrdinalIgnoreCase)
            .ToArray());
    }
}
