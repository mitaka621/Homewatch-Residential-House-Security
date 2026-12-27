using Homewatch.Contracts.Abstractions.Services;

namespace Homewatch.Controllers
{
    public class DeviceTypeVideoController : DeviceTypeFileController
    {
        public DeviceTypeVideoController(IDeviceTypeVideoStorageService fileStorageService) : base(fileStorageService)
        {
        }
    }
}
