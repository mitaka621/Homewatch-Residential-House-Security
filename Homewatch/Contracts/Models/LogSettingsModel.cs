using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Models
{
    public class LogSettingsModel
    {
        public RetentionPeriod LogRetention { get; set; } = SystemSettingsDefaults.LogRetention;
    }
}
