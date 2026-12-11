using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using TimeTracker.Api.Shared.Dto.Entity;
using TimeTracker.Client.Core.Core.Helpers;
using TimeTracker.Client.Core.Services.UI.Modal;

namespace TimeTracker.Client.Web.Ui.Shared.Components.Storage;

public partial class AttachmentPreviewModal
{
    [Parameter]
    public IReadOnlyList<StoredFileDto> Files { get; set; } = Array.Empty<StoredFileDto>();

    [Parameter]
    public int InitialIndex { get; set; }

    [CascadingParameter]
    public AppModalInstance? ModalInstance { get; set; }

    [Inject]
    public ILogger<AttachmentPreviewModal> _logger { get; set; } = default!;

    private int _currentIndex;
    private bool _isInitialized;
    private bool _isImageLoading;
    private bool _hasImageLoadError;
    private bool _isCopying;
    private ElementReference _modalRoot;

    private StoredFileDto? CurrentAttachment =>
        Files.Count > 0 && _currentIndex >= 0 && _currentIndex < Files.Count
            ? Files[_currentIndex]
            : null;

    private bool HasMultipleFiles => Files.Count > 1;

    private bool HasPrevious => _currentIndex > 0;

    private bool HasNext => _currentIndex < Files.Count - 1;

    private bool IsCurrentImage => CurrentAttachment != null && StoredFileHelper.IsImage(CurrentAttachment);

    protected override void OnParametersSet()
    {
        if (!_isInitialized)
        {
            _isInitialized = true;
            SelectIndex(InitialIndex);
            return;
        }

        if (Files.Count == 0)
        {
            _currentIndex = 0;
            _isImageLoading = false;
            _hasImageLoadError = false;
            return;
        }

        if (_currentIndex >= Files.Count)
        {
            SelectIndex(Files.Count - 1);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender)
        {
            try
            {
                await _modalRoot.FocusAsync();
            }
            catch
            {
                // Ignored if element focus fails
            }
        }
    }

    private void SelectIndex(int index)
    {
        if (Files.Count == 0)
        {
            _currentIndex = 0;
            _isImageLoading = false;
            _hasImageLoadError = false;
            return;
        }

        _currentIndex = Math.Clamp(index, 0, Files.Count - 1);
        _hasImageLoadError = false;
        _isImageLoading = IsCurrentImage;
    }

    private void OnPreviousClick()
    {
        if (HasPrevious)
        {
            SelectIndex(_currentIndex - 1);
        }
    }

    private void OnNextClick()
    {
        if (HasNext)
        {
            SelectIndex(_currentIndex + 1);
        }
    }

    private void HandleKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "ArrowLeft" && HasPrevious)
        {
            SelectIndex(_currentIndex - 1);
        }
        else if (e.Key == "ArrowRight" && HasNext)
        {
            SelectIndex(_currentIndex + 1);
        }
    }

    private void OnImageLoaded()
    {
        _isImageLoading = false;
        _hasImageLoadError = false;
    }

    private void OnImageError()
    {
        _isImageLoading = false;
        _hasImageLoadError = true;
    }

    private async Task OnCopyImage()
    {
        if (_isCopying || CurrentAttachment == null)
        {
            return;
        }

        _isCopying = true;
        // Trigger re-render synchronously without awaiting to preserve browser user-gesture activation
        StateHasChanged();
        try
        {
            var isCopied = await Js.InvokeAsync<bool>("copyImageToClipboard", [GetAttachmentUrl(CurrentAttachment)]);
            if (isCopied)
            {
                ToastService.ShowSuccess(DashboardLocalizer["AttachmentsBlock_ImageCopied"].Value);
            }
            else
            {
                ToastService.ShowError(DashboardLocalizer["AttachmentsBlock_ImageCopyError"].Value);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to copy image attachment {AttachmentId} to clipboard", CurrentAttachment.Id);
            ToastService.ShowError(DashboardLocalizer["AttachmentsBlock_ImageCopyError"].Value);
        }
        finally
        {
            _isCopying = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private string GetAttachmentUrl(StoredFileDto attachment)
    {
        return UrlService.GetStorageFileUrl(attachment);
    }

    private string GetAttachmentDownloadUrl(StoredFileDto attachment)
    {
        return UrlService.GetStorageFileDownloadUrl(attachment);
    }
}
