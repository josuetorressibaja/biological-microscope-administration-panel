namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Live;

/// <summary>Connection to a live class.</summary>
public interface IClassroom : IAsyncDisposable
{
    event Func<ClassState, Task>? StateChanged;

    /// <summary>The connection was lost and is being retried.</summary>
    event Func<Task>? Reconnecting;

    /// <summary>The connection is back, but the server no longer knows who this is: enter the class again.</summary>
    event Func<Task>? Reconnected;

    /// <summary>The connection was lost for good.</summary>
    event Func<Task>? Closed;

    Task StartAsync();

    /// <summary>Enters as a student. Returns null if there is no such class.</summary>
    Task<ClassState?> JoinAsync(string code);

    /// <summary>Enters as the teacher. Returns null if there is no such class or the key is wrong.</summary>
    Task<ClassState?> HostAsync(string code, string hostKey);

    Task ShowAsync(ClassView view);
    Task EndAsync();
}
