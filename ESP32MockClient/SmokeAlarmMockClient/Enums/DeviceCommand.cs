namespace SmokeAlarmMockClient.Enums;

public enum DeviceCommand : byte
{
    None = 0,
    SaveNewConfiguration = 3,
    AcknowledgeReport = 4
}
