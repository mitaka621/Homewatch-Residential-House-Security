namespace SmokeAlarmMockClient.Enums;

[Flags]
public enum ReportFlags : byte
{
    None = 0,
    Charging = 0x01,
    AlarmSounding = 0x02
}
