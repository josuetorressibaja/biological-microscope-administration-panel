using System.Security.Cryptography;
using System.Text;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.LiveClasses;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services.Implementations;

/// <summary>
/// Keeps the classes in memory, so it must be a singleton: they are short-lived, and the app runs as a
/// single instance. A restart ends them.
/// </summary>
internal sealed class LiveClassService(TimeProvider time) : ILiveClassService
{
    public const int MaxClasses = 100;

    /// <summary>How long a class survives without its teacher, who may have lost the connection.</summary>
    public static readonly TimeSpan HostTimeout = TimeSpan.FromMinutes(30);

    // Without 0/O, 1/I/L: the code is read from a projector or dictated.
    private const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int CodeLength = 6;

    private readonly Lock _lock = new();
    private readonly Dictionary<string, LiveClass> _classes = [];

    public StartedClass? Start(int slideId)
    {
        lock (_lock)
        {
            RemoveAbandoned();
            if (_classes.Count >= MaxClasses) return null;

            string code;
            do code = RandomNumberGenerator.GetString(CodeAlphabet, CodeLength);
            while (_classes.ContainsKey(code));

            var hostKey = RandomNumberGenerator.GetHexString(32, lowercase: true);
            _classes[code] = new LiveClass(hostKey, ClassView.StartingAt(slideId), time.GetUtcNow());
            return new StartedClass(code, hostKey);
        }
    }

    public ClassState? Find(string code)
    {
        lock (_lock) return Get(code)?.ToState();
    }

    public ClassState? Join(string code, string connectionId) => Change(code, liveClass =>
        liveClass.Students.Add(connectionId));

    public ClassState? Host(string code, string hostKey, string connectionId) => Change(code, liveClass =>
    {
        if (!liveClass.IsHostKey(hostKey)) return false;
        liveClass.Hosts.Add(connectionId);
        return true;
    });

    public ClassState? Show(string code, string connectionId, ClassView view) => Change(code, liveClass =>
    {
        if (!liveClass.Hosts.Contains(connectionId)) return false;
        liveClass.View = view;
        return true;
    });

    public ClassState? End(string code, string connectionId) => Change(code, liveClass =>
    {
        if (!liveClass.Hosts.Contains(connectionId)) return false;
        liveClass.HasEnded = true;
        _classes.Remove(code);
        return true;
    });

    public ClassState? Leave(string code, string connectionId) => Change(code, liveClass =>
    {
        if (!liveClass.Hosts.Remove(connectionId)) return liveClass.Students.Remove(connectionId);
        liveClass.HostLastSeen = time.GetUtcNow();
        return true;
    });

    private ClassState? Change(string code, Func<LiveClass, bool> change)
    {
        lock (_lock)
        {
            if (Get(code) is not { } liveClass || !change(liveClass)) return null;
            liveClass.Version++;
            return liveClass.ToState();
        }
    }

    private LiveClass? Get(string code) =>
        _classes.TryGetValue(code, out var liveClass) && !IsAbandoned(liveClass) ? liveClass : null;

    private bool IsAbandoned(LiveClass liveClass) =>
        liveClass.Hosts.Count == 0 && time.GetUtcNow() - liveClass.HostLastSeen > HostTimeout;

    private void RemoveAbandoned()
    {
        foreach (var (code, liveClass) in _classes)
            if (IsAbandoned(liveClass)) _classes.Remove(code);
    }

    private sealed class LiveClass(string hostKey, ClassView view, DateTimeOffset startedAt)
    {
        public ClassView View { get; set; } = view;
        public DateTimeOffset HostLastSeen { get; set; } = startedAt;
        public long Version { get; set; }
        public bool HasEnded { get; set; }

        /// <summary>Connections. The teacher may have the class open in more than one tab.</summary>
        public HashSet<string> Hosts { get; } = [];
        public HashSet<string> Students { get; } = [];

        public bool IsHostKey(string key) =>
            CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(hostKey));

        public ClassState ToState() => new(Version, View, Hosts.Count > 0, Students.Count, HasEnded);
    }
}
