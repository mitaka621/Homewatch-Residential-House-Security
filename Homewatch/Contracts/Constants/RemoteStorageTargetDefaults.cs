using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Constants
{
    public static class RemoteStorageTargetDefaults
    {
        public const RetentionPeriod Retention = RetentionPeriod.ThreeMonths;

        public const int LoadNotificationThresholdPercent = 90;
    }
}
