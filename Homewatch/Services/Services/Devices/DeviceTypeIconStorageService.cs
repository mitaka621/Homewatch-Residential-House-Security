using Homewatch.Contracts.Abstractions.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Homewatch.Core.Services.Devices
{
    public class DeviceTypeIconStorageService : DeviceTypeFileStorageService, IDeviceTypeIconStorageService
    {
        public override IReadOnlyCollection<string> AllowedExtension => [".svg", ".png", ".jpg", ".jpeg"];

        public override IReadOnlyCollection<string> AllowedContentTypes => ["image/svg+xml", "image/png", "image/jpeg"];

        public DeviceTypeIconStorageService(
            IConfiguration configuration,
            IHostEnvironment hostEnvironment)
            : base(configuration, hostEnvironment, "DeviceTypeIconsConfig", "IconsFolder", "MaxIconSizeBytes")
        {
        }
    }
}
