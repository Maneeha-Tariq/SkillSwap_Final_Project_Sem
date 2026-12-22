using System.Reflection;
using Microsoft.AspNetCore.SignalR;
using SkillSwap_Second_delieverable.Hubs;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap.Tests
{
    // In-memory IRepository<T>. Behaves like the Dapper repository: ids are assigned on insert,
    // FindAsync matches every property of the filter object.
    public class FakeRepository<T> : IRepository<T> where T : class
    {
        private readonly PropertyInfo _key;
        private int _nextId = 1;
        public List<T> Rows { get; } = new();

        public FakeRepository(string keyProperty) => _key = typeof(T).GetProperty(keyProperty)!;

        private int IdOf(T row) => (int)_key.GetValue(row)!;

        public Task<IEnumerable<T>> GetAllAsync() => Task.FromResult<IEnumerable<T>>(Rows.ToList());

        public Task<T?> GetByIdAsync(int id) => Task.FromResult(Rows.FirstOrDefault(r => IdOf(r) == id));

        public Task<IEnumerable<T>> FindAsync(object filter)
        {
            var props = filter.GetType().GetProperties();
            var result = Rows.Where(row => props.All(p =>
                Equals(typeof(T).GetProperty(p.Name)!.GetValue(row), p.GetValue(filter)))).ToList();
            return Task.FromResult<IEnumerable<T>>(result);
        }

        public Task<int> AddAsync(T entity)
        {
            var id = _nextId++;
            _key.SetValue(entity, id);
            Rows.Add(entity);
            return Task.FromResult(id);
        }

        public Task UpdateAsync(T entity) => Task.CompletedTask; // rows are shared references

        public Task DeleteAsync(int id)
        {
            Rows.RemoveAll(r => IdOf(r) == id);
            return Task.CompletedTask;
        }
    }

    public class FakeSkillRepository : ISkillRepository
    {
        public List<Skill> Skills { get; } = new();
        public Task<IReadOnlyList<Skill>> GetAllSkills() => Task.FromResult<IReadOnlyList<Skill>>(Skills.ToList());
        public Task<Skill?> GetSkillById(int id) => Task.FromResult(Skills.FirstOrDefault(s => s.SkillId == id));
        public Task<IReadOnlyList<Skill>> GetSkillsByStudent(string id) =>
            Task.FromResult<IReadOnlyList<Skill>>(Skills.Where(s => s.StudentId == id).ToList());
        public Task AddSkill(Skill skill) { Skills.Add(skill); return Task.CompletedTask; }
        public Task UpdateSkill(Skill skill) => Task.CompletedTask;
        public Task DeleteSkill(int id) { Skills.RemoveAll(s => s.SkillId == id); return Task.CompletedTask; }
    }

    public class FakeStudentDirectory : IStudentDirectory
    {
        private readonly Dictionary<string, StudentSummary> _students = new();

        public FakeStudentDirectory(params string[] ids)
        {
            foreach (var id in ids) _students[id] = new StudentSummary(id, "Student " + id, null, null, null, null);
        }

        public Task<IReadOnlyDictionary<string, StudentSummary>> GetAllAsync() =>
            Task.FromResult<IReadOnlyDictionary<string, StudentSummary>>(_students);
        public Task<StudentSummary?> FindAsync(string id) => Task.FromResult(_students.GetValueOrDefault(id));
        public void Invalidate() { }
    }

    public class FakeAvailabilityService : IAvailabilityService
    {
        public Dictionary<string, List<string>> Slots { get; } = new();
        public Task<List<string>> GetAsync(string userId) => Task.FromResult(Slots.GetValueOrDefault(userId) ?? new());
        public Task<IReadOnlyDictionary<string, List<string>>> GetAllAsync() =>
            Task.FromResult<IReadOnlyDictionary<string, List<string>>>(Slots);
        public Task SaveAsync(string userId, IEnumerable<string> slots) { Slots[userId] = slots.ToList(); return Task.CompletedTask; }
    }

    // Records what the SignalR hub would have sent, without a running server.
    public class FakeHubContext : IHubContext<NotificationHub>
    {
        public List<(string Group, string Method, object?[] Args)> Sent { get; } = new();
        public bool Throw { get; set; }
        public IHubClients Clients => new FakeClients(this);
        public IGroupManager Groups => throw new NotSupportedException();

        private class FakeClients : IHubClients
        {
            private readonly FakeHubContext _owner;
            public FakeClients(FakeHubContext owner) => _owner = owner;
            public IClientProxy Group(string groupName) => new Proxy(_owner, groupName);
            public IClientProxy All => throw new NotSupportedException();
            public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
            public IClientProxy Client(string connectionId) => throw new NotSupportedException();
            public IClientProxy Clients(IReadOnlyList<string> connectionIds) => throw new NotSupportedException();
            public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
            public IClientProxy Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
            public IClientProxy User(string userId) => throw new NotSupportedException();
            public IClientProxy Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
        }

        private class Proxy : IClientProxy
        {
            private readonly FakeHubContext _owner;
            private readonly string _group;
            public Proxy(FakeHubContext owner, string group) { _owner = owner; _group = group; }
            public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
            {
                if (_owner.Throw) throw new InvalidOperationException("hub down");
                _owner.Sent.Add((_group, method, args));
                return Task.CompletedTask;
            }
        }
    }

    // Minimal ASP.NET Core Session for the learning-plan tests.
    public class FakeSession : Microsoft.AspNetCore.Http.ISession
    {
        private readonly Dictionary<string, byte[]> _data = new();
        public bool IsAvailable => true;
        public string Id => "test";
        public IEnumerable<string> Keys => _data.Keys;
        public void Clear() => _data.Clear();
        public Task CommitAsync(CancellationToken c = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken c = default) => Task.CompletedTask;
        public void Remove(string key) => _data.Remove(key);
        public void Set(string key, byte[] value) => _data[key] = value;
        public bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out byte[]? value) => _data.TryGetValue(key, out value);
    }

    // Quick builders so each test only states what matters.
    public static class TestData
    {
        public static Skill NewSkill(int id, string student, string title, string category,
            string level = "Beginner", string type = SkillOptions.Teach) =>
            new() { SkillId = id, StudentId = student, Title = title, Category = category, Level = level, ListingType = type };

        public static ExchangeRequest NewRequest(string sender = "ali", string receiver = "sara",
            string status = RequestStatus.Accepted) =>
            new() { RequestId = 1, SenderId = sender, ReceiverId = receiver, Status = status, SkillTitle = "C#" };

        public static LearningSession NewSession(string status = SessionStatus.Scheduled,
            string proposedBy = "ali", DateTime? at = null) =>
            new() { SessionId = 1, RequestId = 1, ProposedById = proposedBy, Status = status,
                    ScheduledAt = at ?? new DateTime(2030, 1, 1, 10, 0, 0, DateTimeKind.Utc), Topic = "C#" };
    }
}
