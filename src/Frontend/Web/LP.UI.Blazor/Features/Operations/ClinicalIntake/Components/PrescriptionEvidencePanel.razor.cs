using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.UI.Blazor.Features.Operations.ClinicalIntake.Services;
using LP.UI.Blazor.Features.Shared.Messaging;

namespace LP.UI.Blazor.Features.Operations.ClinicalIntake.Components;

public partial class PrescriptionEvidencePanel
{
    [Inject] private ClinicalIntakeClient Api { get; set; } = null!;
    [Inject] private IJSRuntime Javascript { get; set; } = null!;
    [Parameter, EditorRequired] public Guid BranchId { get; set; }
    [Parameter, EditorRequired] public Guid IntakeId { get; set; }
    [Parameter, EditorRequired] public string Caption { get; set; } = "";

    private readonly CancellationTokenSource _lifetime = new();
    private IReadOnlyList<PrescriptionEvidenceResponse> _files = [];
    private IBrowserFile? _file;
    private Guid _operationId;
    private int _fileInput;
    private bool _busy;
    private bool _failed;
    private string? _message;
    private string Endpoint => $"branches/{BranchId:D}/prescriptions/{IntakeId:D}/evidence";

    protected override Task OnInitializedAsync()
    {
        return RefreshAsync();
    }

    private void SelectFile(InputFileChangeEventArgs args)
    {
        _file = args.File;
        _operationId = Guid.CreateVersion7();
        _failed = _file.Size is < 1 or > PrescriptionEvidenceLimits.MaxBytes;
        _message = _failed ? "Choose a non-empty file up to 2 MiB." : null;

        if (_failed)
        {
            _file = null;
        }
    }

    private Task UploadAsync()
    {
        return RunAsync(async ct =>
        {
            if (_file is not { } file)
            {
                return;
            }

            using var stream = file.OpenReadStream(PrescriptionEvidenceLimits.MaxBytes, ct);
            using var form = new MultipartFormDataContent();
            using var fileContent = new StreamContent(stream);
            form.Add(fileContent, "File", "prescription-evidence");
            using var operationField = new StringContent(_operationId.ToString("D"));
            form.Add(operationField, "OperationId");

            var response = await Api.UploadAsync<PrescriptionEvidenceResponse>(Endpoint, form, ct);

            if (Accept(response))
            {
                _file = null;
                _fileInput++;
                await LoadAsync(ct);

                if (!_failed)
                {
                    _message = "File received in quarantine.";
                }
            }
        });
    }

    private Task CheckAsync(Guid id)
    {
        return RunAsync(async ct =>
        {
            var response = await Api.PostAsync<PrescriptionEvidenceResponse>($"{Endpoint}/{id:D}/check",
                new { }, ct);

            if (Accept(response))
            {
                await LoadAsync(ct);
            }
        });
    }

    private Task DownloadAsync(PrescriptionEvidenceResponse file)
    {
        return RunAsync(async ct =>
        {
            var response = await Api.DownloadAsync($"{Endpoint}/{file.Id:D}/content", ct);

            if (!Accept(response) || response.Data is not { } data)
            {
                return;
            }

            var extension = data.ContentType switch
            {
                "application/pdf" => "pdf",
                "image/png" => "png",
                _ => "jpg"
            };

            await using var module = await Javascript.InvokeAsync<IJSObjectReference>("import", ct,
                "./js/documentDownload.js");

            using var stream = new MemoryStream(data.Content, writable: false);
            using var reference = new DotNetStreamReference(stream);
            await module.InvokeVoidAsync("download", ct, $"prescription-evidence.{extension}", data.ContentType,
                reference);
        });
    }

    private Task RefreshAsync()
    {
        return RunAsync(LoadAsync);
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        _files = [];
        var response = await Api.ReadAsync<IReadOnlyList<PrescriptionEvidenceResponse>>(Endpoint, 0, ct);

        if (Accept(response) && response.Data is { } files)
        {
            _files = files;
        }
    }

    private bool Accept<T>(AppResponse<T> response)
    {
        if (response.IsSuccess)
        {
            return true;
        }

        _failed = true;
        _message = UserMessageSanitizer.Normalize(response.Message,
            "The request did not complete. Check your access and retry.");

        return false;
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        _message = null;
        _failed = false;

        try
        {
            await action(_lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The draft panel was closed.
        }
        catch (IOException)
        {
            _failed = true;
            _message = "The file could not be read. Choose the file again.";
        }
        catch (JSException)
        {
            _failed = true;
            _message = "The browser could not start the download.";
        }
        finally
        {
            _busy = false;
        }
    }

    private static string StatusLabel(string status)
    {
        return status switch
        {
            "Pending" => "In quarantine",
            "Checking" => "Safety check running",
            "Clean" => "Safety check passed",
            "Blocked" => "File blocked",
            "RetryRequired" => "Safety check unavailable. Retry in a moment.",
            _ => "Unavailable"
        };
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }
}
