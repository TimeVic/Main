using TimeTracker.Api.Shared.Dto.Entity;

namespace TimeTracker.Client.Core.Core.Helpers;

public static class StoredFileHelper
{
    public static bool IsImage(StoredFileDto attachment)
    {
        return IsImage(attachment.MimeType, attachment.OriginalFileName);
    }

    public static bool IsImage(string? mimeType, string? fileName)
    {
        if (!string.IsNullOrWhiteSpace(mimeType) && mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var extension = GetNormalizedExtension(fileName);
        return extension is "jpg" or "jpeg" or "png" or "gif" or "bmp" or "webp" or "svg";
    }

    public static bool IsSvg(StoredFileDto attachment)
    {
        if (string.Equals(attachment.MimeType, "image/svg+xml", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var extension = !string.IsNullOrWhiteSpace(attachment.Extension)
            ? attachment.Extension.TrimStart('.').ToLowerInvariant()
            : GetNormalizedExtension(attachment.OriginalFileName);
        return extension == "svg";
    }

    public static string GetExtensionLabel(StoredFileDto attachment)
    {
        if (!string.IsNullOrWhiteSpace(attachment.Extension))
        {
            return attachment.Extension.TrimStart('.').ToUpperInvariant();
        }

        return GetExtensionLabel(attachment.OriginalFileName);
    }

    public static string GetExtensionLabel(string? fileName)
    {
        return GetNormalizedExtension(fileName).ToUpperInvariant();
    }

    private static string GetNormalizedExtension(string? fileName)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty).TrimStart('.');
        return string.IsNullOrWhiteSpace(extension) ? "file" : extension.ToLowerInvariant();
    }
}
