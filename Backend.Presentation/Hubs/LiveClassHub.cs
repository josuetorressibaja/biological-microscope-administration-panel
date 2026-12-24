using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.LiveClasses;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Hubs;

/// <summary>What the server tells the microscopes in a class.</summary>
public interface ILiveClassClient
{
    Task StateChanged(ClassState state);
}

/// <summary>
/// Live classes. Anyone with the code can follow one; showing something takes the key given to whoever
/// started it. Each connection takes part in one class.
/// </summary>
[AllowAnonymous]
public sealed class LiveClassHub(ILiveClassService classes) : Hub<ILiveClassClient>
{
    public const string Path = "/hubs/live-class";
    private const string CodeItem = "code";

    /// <summary>Enters a class as a student. Returns null if there is none with that code.</summary>
    public async Task<ClassState?> Join(string code)
    {
        code = Enter(code);
        // In the group first, so nothing is missed in between; the version tells which state is newer.
        await Groups.AddToGroupAsync(Context.ConnectionId, code);
        if (classes.Join(code, Context.ConnectionId) is not { } state)
        {
            await ExitAsync(code);
            return null;
        }
        await Clients.Group(HostsOf(code)).StateChanged(state);
        return state;
    }

    /// <summary>Enters a class as its teacher. Returns null if there is none with that code and key.</summary>
    public async Task<ClassState?> Host(string code, string hostKey)
    {
        code = Enter(code);
        if (classes.Host(code, hostKey, Context.ConnectionId) is not { } state)
        {
            await ExitAsync(code);
            return null;
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, HostsOf(code));
        await Groups.AddToGroupAsync(Context.ConnectionId, code);
        await Clients.OthersInGroup(code).StateChanged(state);
        return state;
    }

    /// <summary>Shows something to the class.</summary>
    public async Task Show(ClassView view)
    {
        if (!view.IsValid) throw new HubException("Invalid view.");
        if (Context.Items[CodeItem] is not string code || classes.Show(code, Context.ConnectionId, view) is not { } state)
            throw new HubException("Only the teacher can do this.");
        await Clients.OthersInGroup(code).StateChanged(state);
    }

    /// <summary>Ends the class for everyone.</summary>
    public async Task End()
    {
        if (Context.Items[CodeItem] is not string code || classes.End(code, Context.ConnectionId) is not { } state)
            throw new HubException("Only the teacher can do this.");
        await Clients.Group(code).StateChanged(state);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items[CodeItem] is string code && classes.Leave(code, Context.ConnectionId) is { } state)
        {
            // Students only care about the teacher leaving, not about each other.
            await Clients.Group(state.HostIsPresent ? HostsOf(code) : code).StateChanged(state);
        }
        await base.OnDisconnectedAsync(exception);
    }

    private string Enter(string code)
    {
        if (Context.Items.ContainsKey(CodeItem)) throw new HubException("Already in a class.");
        code = ClassCode.Normalize(code);
        Context.Items[CodeItem] = code;
        return code;
    }

    private async Task ExitAsync(string code)
    {
        Context.Items.Remove(CodeItem);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, code);
    }

    private static string HostsOf(string code) => $"{code}:hosts";
}
