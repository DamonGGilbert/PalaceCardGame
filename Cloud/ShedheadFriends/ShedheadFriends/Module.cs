using System.Text.Json;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace ShedheadFriends;

public class ModuleConfig : ICloudCodeSetup
{
    public void Setup(ICloudCodeConfig config) => config.AddGameApiClient();
}

// What the game calls. Friend requests, answers and invites between phones.
public class Module
{
    [CloudCodeFunction("Sync")]
    public Task<List<Entry>> Sync(IExecutionContext ctx, IGameApiClient api, string id, string secret, List<string> friends, List<string> sent, List<string> blocked, bool push, List<string> got) =>
        RulesFor(ctx, api).Sync(ctx.PlayerId, id, secret, friends, sent, blocked, push, got);

    [CloudCodeFunction("Send")]
    public Task<string> Send(IExecutionContext ctx, IGameApiClient api, string id, string secret, string to, string kind, string name, string look, string code) =>
        RulesFor(ctx, api).Send(ctx.PlayerId, id, secret, to, kind, name, look, code);

    [CloudCodeFunction("Forget")]
    public async Task<string> Forget(IExecutionContext ctx, IGameApiClient api, string id, string secret)
    {
        await RulesFor(ctx, api).Forget(ctx.PlayerId, id, secret);
        return "gone";
    }

    private static Rules RulesFor(IExecutionContext ctx, IGameApiClient api) => new(new CloudStore(ctx, api), () => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
}

// Keeps the records in Unity Cloud Save.
public class CloudStore : IStore
{
    private const string BoxKey = "box", NoteKey = "note";
    private readonly IExecutionContext ctx;
    private readonly IGameApiClient api;

    public CloudStore(IExecutionContext ctx, IGameApiClient api) { this.ctx = ctx; this.api = api; }

    public async Task<(Box box, string stamp)> Load(string id)
    {
        try
        {
            var found = await api.CloudSaveData.GetPrivateCustomItemsAsync(ctx, ctx.ServiceToken, ctx.ProjectId, "friend-" + id, new List<string> { BoxKey });
            var item = found.Data.Results.FirstOrDefault();
            return item?.Value == null ? (null, null) : (JsonSerializer.Deserialize<Box>(item.Value.ToString()), item.WriteLock);
        }
        catch (ApiException e) when (e.Response?.StatusCode == System.Net.HttpStatusCode.NotFound) { return (null, null); }
    }

    public async Task<bool> Save(string id, Box box, string stamp)
    {
        try
        {
            await api.CloudSaveData.SetPrivateCustomItemAsync(ctx, ctx.ServiceToken, ctx.ProjectId, "friend-" + id, new SetItemBody(BoxKey, JsonSerializer.Serialize(box), stamp));
            return true;
        }
        catch (ApiException e) when (e.Response?.StatusCode == System.Net.HttpStatusCode.Conflict) { return false; }
    }

    public async Task Delete(string id, string player)
    {
        try { if (id != null) await api.CloudSaveData.DeletePrivateCustomItemAsync(ctx, ctx.ServiceToken, ctx.ProjectId, "friend-" + id, BoxKey); }
        catch (ApiException e) when (e.Response?.StatusCode == System.Net.HttpStatusCode.NotFound) { }
        try { await api.CloudSaveData.DeleteProtectedItemAsync(ctx, ctx.ServiceToken, ctx.ProjectId, player, NoteKey); }
        catch (ApiException e) when (e.Response?.StatusCode == System.Net.HttpStatusCode.NotFound) { }
    }

    // Saved in the receiver's own data (which they can read but not write): the trigger on it notifies only them.
    public Task Notify(string player, Note note) => api.CloudSaveData.SetProtectedItemAsync(ctx, ctx.ServiceToken, ctx.ProjectId, player, new SetItemBody(NoteKey, note));
}
