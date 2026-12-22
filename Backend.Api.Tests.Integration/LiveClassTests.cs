using System.Net;
using System.Net.Http.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

/// <summary>Live classes over real SignalR connections.</summary>
[Collection(ApiCollection.Name)]
public class LiveClassTests(ApiFactory api)
{
    /// <summary>Someone's microscope: a connection and what it has been told.</summary>
    private sealed class Microscope(HubConnection connection, ChannelReader<ClassState> received) : IAsyncDisposable
    {
        public Task<ClassState?> JoinAsync(string code) => connection.InvokeAsync<ClassState?>("Join", code);
        public Task<ClassState?> HostAsync(StartClassResponse c) => connection.InvokeAsync<ClassState?>("Host", c.Code, c.HostKey);
        public Task ShowAsync(ClassView view) => connection.InvokeAsync("Show", view);
        public Task EndAsync() => connection.InvokeAsync("End");
        public async Task<ClassState> NextAsync() => await received.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        public bool HasNews => received.TryPeek(out _);
        public ValueTask DisposeAsync() => connection.DisposeAsync();
    }

    private async Task<Microscope> ConnectAsync()
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(api.Server.BaseAddress, "hubs/live-class"), options =>
            {
                options.HttpMessageHandlerFactory = _ => api.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
            })
            .Build();
        var received = Channel.CreateUnbounded<ClassState>();
        connection.On<ClassState>("StateChanged", state => { received.Writer.TryWrite(state); });
        await connection.StartAsync();
        return new Microscope(connection, received.Reader);
    }

    private async Task<int> PublishedSlideAsync()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        (await admin.PutAsJsonAsync($"/api/slides/{slide.Id}/publication", new { isPublished = true })).EnsureSuccessStatusCode();
        return slide.Id;
    }

    private async Task<StartClassResponse> StartClassAsync(int? slideId = null) =>
        await (await api.ViewerClient().PostAsJsonAsync("/api/classes", new { slideId = slideId ?? await PublishedSlideAsync() }))
            .ReadAsync<StartClassResponse>();

    [Fact]
    public async Task Start_NeedsASession_AndAPublishedSlide()
    {
        var draft = await TestData.CreateSlideWithParentsAsync(api.AdminClient());

        var anonymous = await api.CreateClient().PostAsJsonAsync("/api/classes", new { slideId = await PublishedSlideAsync() });
        var onDraft = await api.AdminClient().PostAsJsonAsync("/api/classes", new { slideId = draft.Id });

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, onDraft.StatusCode);
    }

    [Fact]
    public async Task Students_SeeWhatTheTeacherShows()
    {
        var slideId = await PublishedSlideAsync();
        var started = await StartClassAsync(slideId);
        await using var teacher = await ConnectAsync();
        await using var student = await ConnectAsync();

        var beforeTeacher = await student.JoinAsync(started.Code.ToLowerInvariant());
        Assert.Equal((slideId, false, 1), (beforeTeacher!.View.SlideId, beforeTeacher.HostIsPresent, beforeTeacher.Students));

        Assert.Equal(1, (await teacher.HostAsync(started))!.Students);
        Assert.True((await student.NextAsync()).HostIsPresent);

        var view = new ClassView(slideId, 5, 0.25, 0.75, 3.5, "Heterocisto", true);
        await teacher.ShowAsync(view);
        Assert.Equal(view, (await student.NextAsync()).View);
        Assert.False(teacher.HasNews);

        await using var late = await ConnectAsync();
        Assert.Equal(view, (await late.JoinAsync(started.Code))!.View);
        Assert.Equal(2, (await teacher.NextAsync()).Students);
        Assert.False(student.HasNews); // Other students are none of their business.
    }

    [Fact]
    public async Task Students_CannotShowNorEnd()
    {
        var started = await StartClassAsync();
        await using var student = await ConnectAsync();
        await student.JoinAsync(started.Code);

        await Assert.ThrowsAsync<HubException>(() => student.ShowAsync(new ClassView(1, 1, 0, 0, 1, null, false)));
        await Assert.ThrowsAsync<HubException>(student.EndAsync);

        await using var impostor = await ConnectAsync();
        Assert.Null(await impostor.HostAsync(started with { HostKey = "adivinada" }));
    }

    [Fact]
    public async Task InvalidView_IsRejected()
    {
        var started = await StartClassAsync();
        await using var teacher = await ConnectAsync();
        await teacher.HostAsync(started);

        await Assert.ThrowsAsync<HubException>(() => teacher.ShowAsync(new ClassView(1, 1, 2, 0, 1, null, false)));
    }

    [Fact]
    public async Task Disconnecting_IsNoticed_ByWhoeverCares()
    {
        var started = await StartClassAsync();
        await using var student = await ConnectAsync();
        await student.JoinAsync(started.Code);
        await using (var teacher = await ConnectAsync())
        {
            await teacher.HostAsync(started);
            await student.NextAsync();

            var visitor = await ConnectAsync();
            await visitor.JoinAsync(started.Code);
            Assert.Equal(2, (await teacher.NextAsync()).Students);
            await visitor.DisposeAsync();
            Assert.Equal(1, (await teacher.NextAsync()).Students);
        }
        Assert.False((await student.NextAsync()).HostIsPresent);
    }

    [Fact]
    public async Task End_TellsEveryone_AndTheCodeStopsWorking()
    {
        var started = await StartClassAsync();
        await using var teacher = await ConnectAsync();
        await using var student = await ConnectAsync();
        await teacher.HostAsync(started);
        await student.JoinAsync(started.Code);

        await teacher.EndAsync();

        Assert.True((await student.NextAsync()).HasEnded);
        await using var late = await ConnectAsync();
        Assert.Null(await late.JoinAsync(started.Code));
        Assert.Equal(HttpStatusCode.NotFound, (await api.CreateClient().GetAsync($"/clase/{started.Code}")).StatusCode);
    }

    [Fact]
    public async Task JoinPage_TakesTheCodeAsTyped()
    {
        var started = await StartClassAsync();
        var client = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var typed = await client.GetAsync($"/clase?codigo={started.Code[..3].ToLowerInvariant()}+{started.Code[3..]}");
        var page = await client.GetStringAsync($"/clase/{started.Code}");
        var wrong = await client.GetAsync("/clase?codigo=nada");

        Assert.Equal(HttpStatusCode.Redirect, typed.StatusCode);
        Assert.EndsWith($"/clase/{started.Code}", typed.Headers.Location!.ToString());
        Assert.Contains("\"type\":\"webassembly\"", page);
        Assert.DoesNotContain(started.HostKey, page);
        Assert.Contains("No hay ninguna clase con el código NADA", WebUtility.HtmlDecode(await wrong.Content.ReadAsStringAsync()));
    }
}
