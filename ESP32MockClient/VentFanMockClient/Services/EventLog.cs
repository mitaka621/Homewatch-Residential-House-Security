using VentFanMockClient.Models;

namespace VentFanMockClient.Services;

public class EventLog
{
    private const int _keptEntries = 100;

    private readonly Lock _lock = new();
    private readonly Queue<LogEntry> _entries = new();

    public event Action<LogEntry>? EntryAdded;

    public void Add(string text)
    {
        var entry = new LogEntry(DateTime.Now, text, false);

        lock (_lock)
        {
            _entries.Enqueue(entry);

            if (_entries.Count > _keptEntries)
            {
                _entries.Dequeue();
            }
        }

        EntryAdded?.Invoke(entry);
    }

    public void AddReport(VentFanReport report)
    {
        EntryAdded?.Invoke(new LogEntry(DateTime.Now, $"Report sent: {report}", true));
    }

    public List<LogEntry> GetLatest(int count)
    {
        lock (_lock)
        {
            return _entries.TakeLast(count).Reverse().ToList();
        }
    }
}
