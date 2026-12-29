using VentFanMockClient.Enums;

namespace VentFanMockClient.Models;

public record UserCommand(UserAction Action, decimal Degrees = 0);
