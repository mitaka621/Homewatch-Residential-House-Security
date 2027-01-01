namespace SmokeAlarmMockClient.Models;

public record LogEntry(DateTime Time, string Text)
{
    public override string ToString()
    {
        return $"{Time:HH:mm:ss}  {Text}";
    }
}
