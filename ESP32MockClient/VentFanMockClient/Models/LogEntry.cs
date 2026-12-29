namespace VentFanMockClient.Models;

public record LogEntry(DateTime Time, string Text, bool IsReport)
{
    public override string ToString()
    {
        return $"{Time:HH:mm:ss}  {Text}";
    }
}
