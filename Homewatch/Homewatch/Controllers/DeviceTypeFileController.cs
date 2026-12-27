using Homewatch.Contracts.Abstractions.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;

namespace Homewatch.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public abstract class DeviceTypeFileController : ControllerBase
    {
        private const string _unknownContentType = "application/octet-stream";

        private readonly IDeviceTypeFileStorageService _fileStorageService;
        private readonly FileExtensionContentTypeProvider _contentTypeProvider = new();

        protected DeviceTypeFileController(IDeviceTypeFileStorageService fileStorageService)
        {
            _fileStorageService = fileStorageService;
        }

        [HttpGet("{fileName}")]
        public IActionResult Get(string fileName)
        {
            var fullPath = _fileStorageService.ResolvePath(fileName);
            if (fullPath is null || !System.IO.File.Exists(fullPath))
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
