using Homewatch.Contracts.Abstractions.Services;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Homewatch.Core.Services.Devices
{
    public abstract class DeviceTypeFileStorageService : IDeviceTypeFileStorageService
    {
        private const string _uploadedFileNameFormat = "N";

        private readonly string _absoluteFolder;
        private readonly string _baseApiUrl;

        public abstract IReadOnlyCollection<string> AllowedExtension { get; }

        public abstract IReadOnlyCollection<string> AllowedContentTypes { get; }

        public long MaxFileSizeBytes { get; }

        protected DeviceTypeFileStorageService(
            IConfiguration configuration,
            IHostEnvironment hostEnvironment,
            string sectionName,
            string folderKey,
            string maxSizeKey)
        {
            var section = configuration.GetSection(sectionName);

            var folder = section[folderKey]
                ?? throw new ArgumentNullException($"{sectionName}:{folderKey} not configured");

            MaxFileSizeBytes = long.Parse(
                section[maxSizeKey]
                ?? throw new ArgumentNullException($"{sectionName}:{maxSizeKey} not configured"));

            _baseApiUrl = section["BaseApiUrl"]
                ?? throw new ArgumentNullException($"{sectionName}:BaseApiUrl not configured");

            _absoluteFolder = Path.IsPathRooted(folder)
                ? folder
                : Path.Combine(hostEnvironment.ContentRootPath, folder);

            Directory.CreateDirectory(_absoluteFolder);
        }

        public async Task<string> SaveAsync(IBrowserFile file, CancellationToken ct)
        {
            if (file is null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            var extension = Path.GetExtension(file.Name).ToLowerInvariant();
            if (!AllowedExtension.Contains(extension))
            {
                throw new InvalidOperationException($"Only {string.Join(", ", AllowedExtension)} files are accepted.");
            }

            if (!AllowedContentTypes.Contains(file.ContentType))
            {
                throw new InvalidOperationException($"Only {string.Join(", ", AllowedContentTypes)} content types are accepted.");
            }

            if (file.Size <= 0 || file.Size > MaxFileSizeBytes)
            {
                throw new InvalidOperationException($"File must be between 1 byte and {MaxFileSizeBytes} bytes.");
            }

            var fileName = $"{Guid.NewGuid().ToString(_uploadedFileNameFormat)}{extension}";
            var fullPath = Path.Combine(_absoluteFolder, fileName);

            await using var sourceStream = file.OpenReadStream(MaxFileSizeBytes, ct);
            await using var destinationStream = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);

            await sourceStream.CopyToAsync(destinationStream, ct);

            return fileName;
        }

        public Task DeleteAsync(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || !IsUploadedFile(fileName))
            {
                return Task.CompletedTask;
            }

            var fullPath = ResolvePath(fileName);
            if (fullPath is not null && File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            return Task.CompletedTask;
        }

        public string? ResolvePath(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            var sanitized = Path.GetFileName(fileName);
            if (sanitized != fileName)
            {
                return null;
            }

            return Path.Combine(_absoluteFolder, sanitized);
        }

        public string BuildPublicUrl(string fileName, DateTime updatedAt)
        {
            return $"{_baseApiUrl}{fileName}?v={updatedAt.Ticks}";
        }

        private bool IsUploadedFile(string fileName)
        {
            return Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), _uploadedFileNameFormat, out _);
        }
    }
}
