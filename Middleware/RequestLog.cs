using System.Collections.Concurrent;

namespace SkillSwap_Second_delieverable.Middleware
{
    public record RequestLogEntry(DateTime TimeUtc, string Method, string Path, int Status, long Milliseconds, string? User);

    public interface IRequestLog
    {
        void Add(RequestLogEntry entry);
        IReadOnlyList<RequestLogEntry> Recent();
    }

    // Keeps the last 100 page requests in memory so the admin portal can show them.
    public class RequestLog : IRequestLog
    {
        private const int Capacity = 100;
        private readonly ConcurrentQueue<RequestLogEntry> _entries = new();

        public void Add(RequestLogEntry entry)
        {
            _entries.Enqueue(entry);
            while (_entries.Count > Capacity) _entries.TryDequeue(out _);
        }

        public IReadOnlyList<RequestLogEntry> Recent() => _entries.Reverse().ToList();
    }
}
