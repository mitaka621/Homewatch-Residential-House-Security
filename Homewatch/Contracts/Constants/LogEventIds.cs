using Microsoft.Extensions.Logging;

namespace Homewatch.Contracts.Constants
{
    public static class LogEventIds
    {
        public static readonly EventId NotStoredInDatabase = new(900001, nameof(NotStoredInDatabase));
    }
}
