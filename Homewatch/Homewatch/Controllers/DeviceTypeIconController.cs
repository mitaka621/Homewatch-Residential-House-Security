using Homewatch.Contracts.Abstractions.Services;

namespace Homewatch.Controllers
{
    public class DeviceTypeIconController : DeviceTypeFileController
    {
        public DeviceTypeIconController(IDeviceTypeIconStorageService fileStorageService) : base(fileStorageService)
        {
        }
    }
}
