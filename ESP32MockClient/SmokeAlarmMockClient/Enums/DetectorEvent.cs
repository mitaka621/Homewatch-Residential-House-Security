namespace SmokeAlarmMockClient.Enums;

public enum DetectorEvent : byte
{
    None = 0,
    FireAlarm = 1,
    AlarmLowBatteryChirp = 2,
    BatteryWelfare = 3,
    BatteryCharging = 4
}
