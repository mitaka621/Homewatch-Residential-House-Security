using Homewatch.Contracts.Abstractions.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;

namespace Homewatch.Controllers
{
    [Route("api")]
    [ApiController]
    [Authorize]
    public class DeviceTypeFileController : ControllerBase
    {
        private const string _unknownContentType = "application/octet-stream";

        private readonly IDeviceTypeIconStorageService _iconStorageService;
        private readonly IDeviceTypeVideoStorageService _videoStorageService;
        private readonly FileExtensionContentTypeProvider _contentTypeProvider = new();

        public DeviceTypeFileController(
            IDeviceTypeIconStorageService iconStorageService,
            IDeviceTypeVideoStorageService videoStorageService)
        {
            _iconStorageService = iconStorageService;
            _videoStorageService = videoStorageService;
        }

        [HttpGet("DeviceTypeIcon/{fileName}")]
        public IActionResult GetIcon(string fileName)
        {
            return GetFile(_iconStorageService, fileName);
        }

        [HttpGet("DeviceTypeVideo/{fileName}")]
        public IActionResult GetVideo(string fileName)
        {
            return GetFile(_videoStorageService, fileName);
        }

        private IActionResult GetFile(IDeviceTypeFileStorageService fileStorageService, string fileName)
        {
            var fullPath = fileStorageService.ResolvePath(fileName);
            if (fullPath == null || !System.IO.File.Exists(fullPath))
            {
                return NotFound();
            }

            if (!_contentTypeProvider.TryGetContentType(fullPath, out var contentType))
            {
                contentType = _unknownContentType;
            }

            Response.Headers["Cache-Control"] = "public, max-age=31536000, immutable";

            var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return File(stream, contentType, enableRangeProcessing: true);
        }
    }
}
