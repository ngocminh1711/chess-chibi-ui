using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using ChibiRealms.Domain;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SocketIOClient;
using SocketIOClient.Newtonsoft.Json;

namespace ChibiRealms.Infrastructure
{
[Serializable, UnityEngine.Scripting.Preserve]
public sealed class MatchSnapshot
{
    public string gameType, whiteAccountId, reason, winnerAccountId, status;
    public int sequence;
    public long clockWhiteMs, clockBlackMs, turnStartedAt, serverTime;
    public List<Move> moves;
}
public sealed class CasualClient : IDisposable
{
    private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    private SocketIOUnity socket;
    private string match, game;
    private bool disposed;
    public string Account { get; private set; }
    public bool HasTicket { get; private set; }
    public bool HasMatch => match != null;
    public event Action<string> Status;
    public event Action<MatchSnapshot> Snapshot;
    public async Task Start(string origin, string gameType)
    {
        var uri = new Uri(origin);
        if (uri.Scheme != "https" && !(uri.Scheme == "http" && uri.IsLoopback))
            throw new ArgumentException("Use HTTPS or loopback.");
        var root = uri.GetLeftPart(UriPartial.Authority);
        var refresh = GuestVault.Read(root);
        var body = new JObject();
        if (!string.IsNullOrEmpty(refresh))
            body["refreshToken"] = refresh;
        using var response =
            await http.PostAsync(root + "/v1/identity/" + (body.HasValues ? "sessions/refresh" : "guest"),
                                 new StringContent(body.ToString(), Encoding.UTF8, "application/json"));
        response.EnsureSuccessStatusCode();
        var session = JObject.Parse(await response.Content.ReadAsStringAsync());
        GuestVault.Write(root, (string)session["refreshToken"]);
        Account = (string)session["account"]["accountId"];
        game = gameType;
        if (disposed)
            return;
        socket = new SocketIOUnity(new Uri(root + "/game"), new SocketIOOptions {
            Auth = new Dictionary<string, string> { { "accessToken", (string)session["accessToken"] } },
            ReconnectionAttempts = 8
        });
        socket.JsonSerializer = new NewtonsoftJsonSerializer();
        socket.OnConnected += (s, e) => UnityThread.executeInUpdate(
            () =>
            {
                if (socket == null)
                    return;
                if (match != null)
                    Sync();
                else
                    Send("queue:join", new JObject { ["mode"] = "casual", ["gameType"] = game });
            });
        socket.OnDisconnected += (s, e) => UnityThread.executeInUpdate(() => Status?.Invoke("Reconnecting…"));
        socket.OnUnityThread("queue:status", r =>
                                             {
                                                 var q = r.GetValue<JObject>();
                                                 HasTicket = (string)q["status"] == "waiting";
                                                 Status?.Invoke((string)q["status"]);
                                                 if (q["matchId"] != null)
                                                 {
                                                     match = (string)q["matchId"];
                                                     Sync();
                                                 }
                                             });
        foreach (string name in new[] { "match:snapshot", "match:move:committed", "match:finished" })
            socket.OnUnityThread(name, r => Snapshot?.Invoke(r.GetValue<MatchSnapshot>()));
        await socket.ConnectAsync();
    }
    public void Sync()
    {
        if (match != null)
            Send("match:join", new JObject());
    }
    public void Play(Move move, int sequence) => Send("match:move:submit",
                                                      new JObject { ["move"] = JObject.FromObject(move),
                                                                    ["expectedSequence"] = sequence });
    public void Resign(int sequence) => Send("match:resign", new JObject { ["expectedSequence"] = sequence });
    public void Cancel() => Send("queue:cancel", new JObject());
    private void Send(string name, JObject data)
    {
        if (socket == null || !socket.Connected)
            return;
        data["protocolVersion"] = 1;
        data["eventId"] = Guid.NewGuid().ToString();
        data["traceId"] = Guid.NewGuid().ToString("N");
        if (match != null)
            data["matchId"] = match;
        socket.Emit(name,
                    r =>
                    {
                        var ack = r.GetValue<JObject>();if((bool?)ack["ok"]==false)
                            UnityThread.executeInUpdate(() =>
                                                        {
                                                            Status?.Invoke((string)ack["error"]["code"]);
                                                            if (name == "match:move:submit")
                                                                Sync();
                                                        });
                    },
                    data);
    }
    public void Dispose()
    {
        disposed = true;
        var old = socket;
        socket = null;
        if (old != null)
        {
            old.Disconnect();
        }
    }
}
}
