using Microsoft.Extensions.Logging;

namespace Homewatch.Contracts.Dtos.LogEventDtos
{
    public class LogEventDto
    {
        public DateTime TimestampUtc { get; set; }

        public LogLevel LogLevel { get; set; }

        public required string Category { get; set; }

        public required string Message { get; set; }

        public string? Exception { get; set; }

        public bool IsStoredInDatabase { get; set; } = true;
    }
}
