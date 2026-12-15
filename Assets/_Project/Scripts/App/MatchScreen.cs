using System;
using System.Linq;
using System.Collections.Generic;
using ChibiRealms.Domain;
using ChibiRealms.Infrastructure;
using ChibiRealms.Presentation.Combat;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ChibiRealms.App
{
public sealed class MatchScreen : MonoBehaviour
{
    private Board board;
    private CasualClient online;
    private int selected = -1, seq;
    private bool myFirst, computer = true, eastern;
    private Move? promote;
    private string endpoint = "http://127.0.0.1:3000", status = "", result = "";
    private readonly List<Move> moves = new List<Move>();
    private long w, b, start, server;
    private float received, nextSync, think, renewAt;
    private bool renewing;
    private const string SaveKey = "casual.offline.v1";
    private void SaveOffline()
    {
        PlayerPrefs.SetString(SaveKey, new JObject { ["eastern"] = eastern, ["computer"] = computer,
                                                     ["moves"] = JArray.FromObject(moves) }
                                           .ToString());
        PlayerPrefs.Save();
    }
    private void ResumeOffline()
    {
        try
        {
            var saved = JObject.Parse(PlayerPrefs.GetString(SaveKey));
            eastern = (bool)saved["eastern"];
            computer = (bool)saved["computer"];
            NewBoard();
            foreach (var m in saved["moves"].ToObject<List<Move>>())
            {
                if (!board.Play(m))
                    throw new FormatException();
                moves.Add(m);
            }
            seq = moves.Count;
        }
        catch (Exception)
        {
            Leave();
            status = "Could not restore the saved game.";
        }
    }
    private readonly HashSet<int> targets=new HashSet<int>();
    private readonly System.Random random = new System.Random();
    private BoardSceneRenderer boardScene;
    private CaptureCinematic capture;
    private CaptureEffectsMode effectsMode = CaptureEffectsMode.Full;
    private void Awake()
    {
        // The board uses a render texture. Keep a display camera for the menu and IMGUI.
        if (Camera.main != null) return;
        var display = new GameObject("Game display camera");
        display.transform.SetParent(transform, false);
        display.tag = "MainCamera";
        var camera = display.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.12f, .09f, .07f);
        camera.cullingMask = 0;
        camera.depth = -100;
    }
    private void NewBoard()
    {
        capture?.Stop();
        board = new Board(eastern);
        seq = 0;
        selected = -1;
        promote = null;
        result = "";
        status = "";
        start = 0;
        moves.Clear();
    }
    private async void EnterOnline(bool resume = false)
    {
        online?.Dispose();
        if (!resume)
            NewBoard();
        renewAt = Time.realtimeSinceStartup + 780;
        var client = new CasualClient();
        online = client;
        renewing = false;
        status = "Connecting…";
        client.Status += message =>
        {
            if (online == client)
                status = message;
        };
        client.Snapshot += snapshot =>
        {
            if (online == client)
                Restore(snapshot);
        };
        try
        {
            await client.Start(endpoint, eastern ? "xiangqi" : "chess");
        }
        catch (Exception)
        {
            if (online == client)
            {
                Leave();
                status = "Connection failed. Check the server address and try again.";
            }
        }
    }
    private void Restore(MatchSnapshot data)
    {
        int version = data.sequence;
        if (version < seq)
            return;
        if(version!=seq || board.Eastern!=(data.gameType=="xiangqi") || start==0){
        var replay = new Board(data.gameType == "xiangqi");
        var history = data.moves;
        CaptureMoment moment = default;
        bool showCapture = start > 0 && board.Eastern == replay.Eastern &&
            version == seq + 1 && history != null && history.Count == version;
        int index = 0;
        foreach (var m in history)
        {
            if (showCapture && index == history.Count - 1)
                showCapture = CaptureMoment.TryDescribe(replay, m, out moment);
            if (!replay.Play(m))
            {
                status = "Board sync failed";
                return;
            }
            index++;
        }
        board = replay;

        moves.Clear();
        moves.AddRange(history);
        selected=-1;promote=null;seq = version;
        if (showCapture) PlayCapture(moment);
        }
        myFirst=data.whiteAccountId==online.Account;
        w = data.clockWhiteMs;
        b = data.clockBlackMs;
        start = data.turnStartedAt;
        server = data.serverTime;
        received = Time.realtimeSinceStartup;
        result = data.reason ?? "";
        if (result == "rules-review" || result == "abort")
            result = "Game ended · " + result;
        else if (result.Length > 0)
        {
            var winner = data.winnerAccountId;
            result = (winner == null ? "Draw" : winner == online.Account ? "You won" : "You lost") + " · " + result;
        }
        status = "";
        nextSync = received + 5;
    }
    private void Leave()
    {
        online?.Dispose();
        online = null;
        board = null;
        boardScene?.Dispose();
        boardScene = null;
        capture?.Dispose();
        capture = null;
        selected = -1;
        promote = null;
        status = "";
    }
    private void OnDestroy() => Leave();
    private void Update()
    {
        capture?.Tick();
        if (board == null)
            return;
        if (online != null)
        {
            if (!renewing && result == "" && Time.realtimeSinceStartup >= renewAt)
            {
                renewing = true;
                EnterOnline(true);
                return;
            }
            if (online.HasMatch && result == "" && Time.realtimeSinceStartup > nextSync)
            {
                nextSync = Time.realtimeSinceStartup + 5;
                online.Sync();
            }
            return;
        }
        if (computer && !board.First && board.Outcome == null && Time.unscaledTime >= think)
        {
            var legal = board.Moves().ToList();
            if (legal.Count > 0)
                Submit(legal[random.Next(legal.Count)]);
        }
    }
    private void Submit(Move m)
    {
        if (online != null)
            online.Play(m, seq);
        else
        {
            bool isCapture = CaptureMoment.TryDescribe(board, m, out var moment);
            if (board.Play(m))
            {
                moves.Add(m);
                seq++;
                SaveOffline();
                think = Time.unscaledTime + .4f;
                if (isCapture) PlayCapture(moment);
            }
        }
        selected = -1;
        promote = null;
    }
    private void PlayCapture(CaptureMoment moment)
    {
        if (effectsMode == CaptureEffectsMode.Off) return;
        if (capture == null) capture = new CaptureCinematic();
        capture.Play(moment, effectsMode);
    }
    private void Tap(int x, int y)
    {
        if (result.Length > 0 || board.Outcome != null ||
            (online != null ? (!online.HasMatch || myFirst != board.First) : (computer && !board.First)))
            return;
        var piece = board.At(x, y);
        if (piece != '.' && char.IsUpper(piece) == board.First)
        {
            selected = y * board.Width + x;
            targets.Clear();
            foreach(var target in board.Moves())if(target.from.file==x&&target.from.rank==y)targets.Add(target.to.rank*board.Width+target.to.file);
            return;
        }
        if (selected < 0)
            return;
        var m = new Move { from = new Square(selected % board.Width, selected / board.Width), to = new Square(x, y) };
        if (char.ToUpperInvariant(board.At(m.from.file, m.from.rank)) == 'P' && (y == 0 || y == 7))
        {
            m.promotion = "queen";
            if (board.Legal(m))
                promote = m;
            return;
        }
        if (board.Legal(m))
            Submit(m);
    }
    private string Clock(long ms, bool active)
    {
        if (active && result == "" && start > 0)
            ms -= (long)((Time.realtimeSinceStartup - received) * 1000) + server - start;
        return TimeSpan.FromMilliseconds(Math.Max(0, ms)).ToString(@"mm\:ss");
    }
    private void OnGUI()
    {
        var safe = Screen.safeArea;
        float scale = Mathf.Min(safe.width / 440f, safe.height / 670f);
        GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x + (safe.width - 440 * scale) / 2, Screen.height - safe.yMax, 0),
                                   Quaternion.identity, Vector3.one * scale);
        GUI.Label(new Rect(12, 10, 420, 36), "CHIBI REALMS   /   Chess & Xiangqi");
        if (board == null)
        {
            eastern =
                GUI.SelectionGrid(new Rect(12, 80, 416, 54), eastern ? 1 : 0, new[] { "Chess", "Xiangqi" }, 2) == 1;
            computer = GUI.SelectionGrid(new Rect(12, 150, 416, 46), computer ? 0 : 1,
                                         new[] { "Play the computer", "Two players" }, 2) == 0;
            if (GUI.Button(new Rect(12, 215, 416, 45), "Start offline game"))
            {
                NewBoard();
                SaveOffline();
            }
            if (PlayerPrefs.HasKey(SaveKey) && GUI.Button(new Rect(12, 265, 416, 37), "Resume offline game"))
                ResumeOffline();
            GUI.Label(new Rect(12, 310, 410, 28), "Casual server");
            endpoint = GUI.TextField(new Rect(12, 342, 416, 42), endpoint);
            if (GUI.Button(new Rect(12, 402, 416, 54), "Find casual opponent"))
                EnterOnline();
            GUI.Label(new Rect(12, 472, 416, 80), status);
            return;
        }
        GUI.Label(new Rect(12, 46, 416, 30),
                  result != ""   ? result
                  : status != "" ? status
                                 : board.Outcome ?? ((board.First ? (board.Eastern ? "Red" : "White") : "Black") +
                                                     " to move" + (board.Check ? " · Check" : "")));
        if (online != null && online.HasMatch)
            GUI.Label(new Rect(12, 76, 416, 25), Clock(w, board.First) + "   /   " + Clock(b, !board.First));
        if (boardScene == null) boardScene = new BoardSceneRenderer();
        boardScene.Sync(board, online != null && !myFirst, selected, targets);
        GUI.DrawTexture(new Rect(8, 101, 424, 458), boardScene.Texture, ScaleMode.StretchToFill);
        var overlay = new Rect(16, 215, 408, 214);
        bool overCapture = capture != null && capture.IsPlaying && capture.IsFull && overlay.Contains(Event.current.mousePosition);
        if (capture != null && capture.IsPlaying)
        {
            capture.Draw(capture.IsFull ? overlay : new Rect(16, 110, 408, 32));
            if (capture.IsFull && GUI.Button(new Rect(340, 218, 80, 30), "Skip")) capture.Stop();
        }
        for (int rank = 0; rank < board.Height && !overCapture; rank++)
            for (int file = 0; file < board.Width; file++)
            {
                var rect = boardScene.HitRect(rank * board.Width + file);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                    Tap(file, rank);
            }
        GUI.backgroundColor = Color.white;
        if (promote.HasValue)
        {
            var choices = new[] { "queen", "rook", "bishop", "knight" };
            for (int i = 0; i < 4; i++)
                if (GUI.Button(new Rect(10 + i * 106, 578, 102, 48), choices[i]))
                {
                    var m = promote.Value;
                    m.promotion = choices[i];
                    Submit(m);
                }
        }
        else
        {
            if (online != null && online.HasMatch && result == "")
            {
                if (GUI.Button(new Rect(12, 590, 190, 48), "Resign"))
                    online.Resign(seq);
            }
            else if (GUI.Button(new Rect(12, 590, 190, 48), "Back to menu"))
            {
                if (online != null)
                    online.Cancel();
                Leave();
            }
            GUI.Label(new Rect(215, 600, 210, 28), "Moves played   " + seq);
        }
        int mode = GUI.SelectionGrid(new Rect(12, 638, 416, 26), (int)effectsMode,
            new[] { "Full effects", "Reduced", "Off" }, 3);
        if (mode != (int)effectsMode)
        {
            effectsMode = (CaptureEffectsMode)mode;
            capture?.Stop();
        }
    }
}
}
