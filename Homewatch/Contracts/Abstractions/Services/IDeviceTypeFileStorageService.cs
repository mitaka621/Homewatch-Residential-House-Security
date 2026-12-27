using Microsoft.AspNetCore.Components.Forms;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IDeviceTypeFileStorageService
    {
        IReadOnlyCollection<string> AllowedExtension { get; }

        IReadOnlyCollection<string> AllowedContentTypes { get; }

        long MaxFileSizeBytes { get; }

        Task<string> SaveAsync(IBrowserFile file, CancellationToken ct);

        Task DeleteAsync(string? fileName);

        string? ResolvePath(string fileName);

        string BuildPublicUrl(string fileName, DateTime updatedAt);
    }
}
