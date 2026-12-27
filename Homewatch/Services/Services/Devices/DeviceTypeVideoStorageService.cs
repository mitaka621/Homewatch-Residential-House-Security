using Homewatch.Contracts.Abstractions.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Homewatch.Core.Services.Devices
{
    public class DeviceTypeVideoStorageService : DeviceTypeFileStorageService, IDeviceTypeVideoStorageService
    {
        public override IReadOnlyCollection<string> AllowedExtension => [".webm", ".mp4"];

        public override IReadOnlyCollection<string> AllowedContentTypes => ["video/webm", "video/mp4"];

        public DeviceTypeVideoStorageService(
            IConfiguration configuration,
            IHostEnvironment hostEnvironment)
            : base(configuration, hostEnvironment, "DeviceTypeVideosConfig", "VideosFolder", "MaxVideoSizeBytes")
        {
        }
    }
}
