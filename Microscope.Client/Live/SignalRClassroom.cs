using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Live;

internal sealed class SignalRClassroom : IClassroom
{
    private readonly HubConnection _connection;

    public SignalRClassroom(NavigationManager nav)
    {
        _connection = new HubConnectionBuilder()
            .WithUrl(nav.ToAbsoluteUri("hubs/live-class"))
            .WithAutomaticReconnect(new RetryForAWhile())
            .Build();
        _connection.On<ClassState>("StateChanged", state => StateChanged?.Invoke(state) ?? Task.CompletedTask);
        _connection.Reconnecting += _ => Reconnecting?.Invoke() ?? Task.CompletedTask;
        _connection.Reconnected += _ => Reconnected?.Invoke() ?? Task.CompletedTask;
        _connection.Closed += _ => Closed?.Invoke() ?? Task.CompletedTask;
    }

    public event Func<ClassState, Task>? StateChanged;
    public event Func<Task>? Reconnecting;
    public event Func<Task>? Reconnected;
    public event Func<Task>? Closed;

    public Task StartAsync() => _connection.StartAsync();
    public Task<ClassState?> JoinAsync(string code) => _connection.InvokeAsync<ClassState?>("Join", code);
    public Task<ClassState?> HostAsync(string code, string hostKey) => _connection.InvokeAsync<ClassState?>("Host", code, hostKey);
    public Task ShowAsync(ClassView view) => _connection.InvokeAsync("Show", view);
    public Task EndAsync() => _connection.InvokeAsync("End");
    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    /// <summary>Classroom Wi-Fi comes and goes: insist for ten minutes.</summary>
    private sealed class RetryForAWhile : IRetryPolicy
    {
        public TimeSpan? NextRetryDelay(RetryContext context) =>
            context.ElapsedTime > TimeSpan.FromMinutes(10) ? null
            : TimeSpan.FromSeconds(Math.Min(context.PreviousRetryCount * 2, 10) + Random.Shared.NextDouble());
    }
}
