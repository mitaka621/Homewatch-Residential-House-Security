using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Homewatch.Core.Utilities
{
    public static class LogCategoryUtilities
    {
        private static readonly string[] _categoriesStoredFromWarning =
        [
            DbLoggerCategory.Database.Command.Name,
            "Microsoft.AspNetCore"
        ];

        public static LogLevel GetMinimumStoredLogLevel(string? category)
        {
            var isStoredFromWarning = category != null && _categoriesStoredFromWarning.Any(x => category.StartsWith(x, StringComparison.Ordinal));

            return isStoredFromWarning ? LogLevel.Warning : LogLevel.Information;
        }

        public static string GetComponentName(string category)
        {
            var componentName = category[(category.LastIndexOf('.') + 1)..];

            return string.IsNullOrEmpty(componentName) ? category : componentName;
        }
    }
}
