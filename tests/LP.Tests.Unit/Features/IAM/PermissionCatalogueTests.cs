using System.Collections.ObjectModel;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Permissions.Dtos;
using LP.UI.Blazor.Features.IAM.Permissions.Utilities;

namespace LP.Tests.Unit.Features.IAM;

public sealed class PermissionCatalogueTests
{
    [Fact]
    public async Task LoadsEveryPageSoPermissionsPastTheFirstPageCanBeGranted()
    {
        var all = Enumerable.Range(1, 230).Select(i => Permission($"module.permission_{i:000}")).ToArray();
        var requests = new List<PermissionSearchRequest>();

        var result = await PermissionCatalogue.LoadAllActiveAsync(request =>
        {
            requests.Add(request);
            var start = request.Cursor is { } cursor ? Array.FindIndex(all, p => p.Id == cursor) + 1 : 0;
            var page = all.Skip(start).Take(request.PageSize).ToArray();
            var more = start + page.Length < all.Length;
            return Task.FromResult(AppResponses.Success(new PagedResponse<PermissionResponse, Guid>(
                new Collection<PermissionResponse>(page), all.Length, requests.Count, request.PageSize, start == 0, more ? page[^1].Id : default)
            { HasNextPage = more }));
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(all.Select(p => p.Key), result.Data!.Select(p => p.Key));
        Assert.Equal(3, requests.Count);
        Assert.All(requests, request => Assert.True(request.IsActive));
    }

    [Fact]
    public async Task StopsWhenTheServerRepeatsACursor()
    {
        var only = Permission("users.view");
        var calls = 0;
        var result = await PermissionCatalogue.LoadAllActiveAsync(request =>
        {
            calls++;
            return Task.FromResult(AppResponses.Success(new PagedResponse<PermissionResponse, Guid>(
                [only], 1, 1, request.PageSize, request.Cursor is null, only.Id) { HasNextPage = true }));
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(2, calls);
        Assert.Equal(["users.view"], result.Data!.Select(p => p.Key));
    }

    [Fact]
    public async Task ReportsAFailedPage()
    {
        var result = await PermissionCatalogue.LoadAllActiveAsync(_ =>
            Task.FromResult(AppResponses.Failure<PagedResponse<PermissionResponse, Guid>>("IAM is unavailable.")));

        Assert.False(result.IsSuccess);
        Assert.Equal("IAM is unavailable.", result.Message);
    }

    private static PermissionResponse Permission(string key)
        => new(Guid.CreateVersion7(), key, "context", "resource", "action", key, true);
}
