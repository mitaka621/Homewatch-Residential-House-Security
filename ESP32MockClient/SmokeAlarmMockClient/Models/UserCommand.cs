using SmokeAlarmMockClient.Enums;

namespace SmokeAlarmMockClient.Models;

public record UserCommand(UserAction Action, decimal Volts = 0);
