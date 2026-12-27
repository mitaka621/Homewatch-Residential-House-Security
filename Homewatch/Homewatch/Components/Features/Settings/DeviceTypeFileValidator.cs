using Homewatch.Contracts.Abstractions.Services;
using Microsoft.AspNetCore.Components.Forms;

namespace Homewatch.Components.Features.Settings
{
    public static class DeviceTypeFileValidator
    {
        private const int _bytesInKilobyte = 1024;

        public static string? GetError(IBrowserFile file, IDeviceTypeFileStorageService storageService)
        {
            var extension = Path.GetExtension(file.Name).ToLowerInvariant();

            if (!storageService.AllowedExtension.Contains(extension) || !storageService.AllowedContentTypes.Contains(file.ContentType))
            {
                return $"Only {string.Join(", ", storageService.AllowedExtension)} files are allowed.";
            }

            if (file.Size > storageService.MaxFileSizeBytes)
            {
                return $"File must be smaller than {storageService.MaxFileSizeBytes / _bytesInKilobyte} KB.";
            }

            return null;
        }
    }
}
