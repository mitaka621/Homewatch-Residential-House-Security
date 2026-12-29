namespace VentFanMockClient.Enums;

[Flags]
public enum ReportFlags : byte
{
    None = 0,
    FanRunning = 0x01,
    LimitSwitchEngaged = 0x04,
    AlarmSounding = 0x08,
    DoorPositionAbnormal = 0x10,
    FanJammed = 0x20
}
