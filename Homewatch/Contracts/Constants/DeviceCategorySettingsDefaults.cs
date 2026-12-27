using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Constants
{
    public static class DeviceCategorySettingsDefaults
    {
        public const CommunicationPeriod ExpectedCommunicationPeriod = CommunicationPeriod.DoNotCheck;

        public const MissedCommunicationAction MissedCommunicationAction = Enums.MissedCommunicationAction.SendNotification;

        public const RetentionPeriod TelemetryRetention = RetentionPeriod.OneYear;
    }
}
