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
public sealed partial class MatchScreen : MonoBehaviour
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
        boardScene?.CancelCapture();
        board = new Board(eastern);
        targets.Clear();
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
        Move captureMove = default;
        bool showMove = start > 0 && board.Eastern == replay.Eastern &&
            version == seq + 1 && history != null && history.Count == version;
        bool showCapture = false;
        int index = 0;
        foreach (var m in history)
        {
            if (showMove && index == history.Count - 1)
            {
                captureMove = m;
                showCapture = CaptureMoment.TryDescribe(replay, m, out moment);
            }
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
        boardScene?.CancelCapture();
        if (showCapture) boardScene?.PlayCapture(captureMove, moment, effectsMode);
        else if (showMove) boardScene?.PlayMove(captureMove, effectsMode);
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
        selected = -1;
        promote = null;
        status = "";
    }
    private void OnDestroy() => Leave();
    private void Update()
    {
        boardScene?.TickCapture(effectsMode);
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
        if (computer && !board.First && board.Outcome == null && Time.unscaledTime >= think &&
            boardScene?.IsMovePlaying != true)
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
                boardScene?.CancelCapture();
                if (isCapture) boardScene?.PlayCapture(m, moment, effectsMode);
                else boardScene?.PlayMove(m, effectsMode);
            }
        }
        selected = -1;
        promote = null;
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
        if (lettering == null)
        {
            lettering = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold, wordWrap = true, padding = new RectOffset() };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 23, alignment = TextAnchor.MiddleLeft };
            cards = Resources.Load<Texture2D>("Art/realm-cards");
            hall = Resources.Load<Texture2D>("Art/arena-hall");
            controls = Resources.Load<Texture2D>("Art/arena-controls");
            goldType = new GUIStyle(lettering) { font = Resources.Load<Font>("Art/LiberationSerif-Bold"),
                fontStyle = FontStyle.Normal, wordWrap = false, clipping = TextClipping.Clip };
        }
        var previous = GUI.matrix;
        var safe = Screen.safeArea;
        float scale = Mathf.Min(safe.width/1280f,safe.height/720f);
        Fill(new Rect(0,0,Screen.width,Screen.height),Ink);
        if (hall != null) GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),hall,ScaleMode.ScaleAndCrop);
        GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x+(safe.width-1280*scale)/2,
            Screen.height-safe.yMax+(safe.height-720*scale)/2,0), Quaternion.identity,new Vector3(scale,scale,1));
        if (panel == Panel.Resign && (online == null || result != "")) panel = Panel.None;
        bool modal = panel != Panel.None;
        GUI.enabled = !modal;
        if (board == null) DrawPlayMenu();
        else DrawMatch();
        GUI.enabled = true;
        if (modal && panel != Panel.None) DrawPanel();
        GUI.matrix = previous;
    }

    private static readonly string[] Promotions = { "queen", "rook", "bishop", "knight" };
    private static readonly string[] PromotionLabels = { "Hậu", "Xe", "Tượng", "Mã" };

    private void DrawMatch()
    {
        bool live = online != null && online.HasMatch && result == "";
        var side = board.First ? (board.Eastern ? "Đỏ" : "Trắng") : "Đen";
        if (boardScene == null) boardScene = new BoardSceneRenderer();
        boardScene.Sync(board,online != null && !myFirst,selected,targets);
        var layout = GUI.matrix;
        if (!board.Eastern) GUI.matrix = layout * Matrix4x4.TRS(new Vector3(0,72,0),Quaternion.identity,new Vector3(.8f,.8f,1));
        Frame(new Rect(15,78,284,564),Ink);
        Caption(new Rect(23,101,268,55),board.Eastern ? "CỜ TƯỚNG" : "CỜ VUA",30,Cream);
        if (!board.Eastern && selected >= 0)
        {
            var portrait = boardScene.Portrait(board.At(selected%8,selected/8));
            if (portrait != null) GUI.DrawTexture(new Rect(38,151,238,198),portrait);
        }
        else if (cards != null)
            GUI.DrawTextureWithTexCoords(new Rect(32,174,250,125),cards,
                new Rect(0,board.Eastern ? .003f : .503f,1,.494f));
        Caption(new Rect(28,341,258,56),online != null ? "PHÒNG THƯỜNG" :
            computer ? "ĐẤU VỚI MÁY" : "HAI NGƯỜI",22,Gold);
        Caption(new Rect(28,388,258,118),result != "" ? result : status != "" ? status :
            board.Outcome ?? ("Lượt " + side + (board.Check ? " · Chiếu" : "")),24,Cream);
        Caption(new Rect(28,516,258,65),"Số nước đi  ·  " + seq,20,Gem);
        GUI.matrix = layout;
        var area = board.Eastern ? new Rect(320,14,640,640*458f/424) : new Rect(246,52,788,615.625f);
        bool pinching = !board.Eastern && GUI.enabled && boardScene.ZoomInput(area);
        GUI.DrawTexture(area,boardScene.Texture,ScaleMode.StretchToFill);
        if (!promote.HasValue && !pinching)
            for (int rank=0; rank<board.Height; rank++)
                for (int file=0; file<board.Width; file++)
                {
                    var hit = boardScene.HitRect(rank*board.Width+file);
                    var cell = Rect.MinMaxRect(area.x+Mathf.Clamp01((hit.xMin-8)/424)*area.width,
                        area.y+Mathf.Clamp01((hit.yMin-101)/458)*area.height,
                        area.x+Mathf.Clamp01((hit.xMax-8)/424)*area.width,
                        area.y+Mathf.Clamp01((hit.yMax-101)/458)*area.height);
                    if (cell.width <= 0 || cell.height <= 0) continue;
                    if (GUI.Button(cell,GUIContent.none,GUIStyle.none)) Tap(file,rank);
                }
        if (!board.Eastern)
        {
            if (Button(new Rect(1046,594,60,60),"−",Blue)) boardScene.ZoomAt(boardScene.Zoom-.25f,Vector2.one*.5f);
            if (Button(new Rect(1112,594,86,60),"1×",Blue)) boardScene.ZoomAt(1,Vector2.one*.5f);
            if (Button(new Rect(1204,594,60,60),"+",Blue)) boardScene.ZoomAt(boardScene.Zoom+.25f,Vector2.one*.5f);
            GUI.matrix = layout * Matrix4x4.TRS(new Vector3(256,72,0),Quaternion.identity,new Vector3(.8f,.8f,1));
        }
        Frame(new Rect(981,78,284,564),Ink);
        if (promote.HasValue)
        {
            Caption(new Rect(990,115,266,65),"PHONG CẤP",26,Cream);
            for (int i=0; i<4; i++)
                if (Button(new Rect(1003,205+i*93,240,73),PromotionLabels[i],Blue))
                {
                    var move = promote.Value;
                    move.promotion = Promotions[i];
                    Submit(move);
                    return;
                }
            return;
        }
        Caption(new Rect(990,110,266,60),"VÁN ĐẤU",27,Cream);
        Jewel(1123,186,21);
        if (online != null && online.HasMatch)
            Caption(new Rect(990,204,266,100),(board.Eastern ? "Đỏ" : "Trắng") + "   " +
                Clock(w,board.First) + "\nĐen   " + Clock(b,!board.First),23,Gem);
        else Caption(new Rect(990,204,266,100),online == null ? "Ngoại tuyến" : "Kết nối máy chủ",22,Gem);
        Caption(new Rect(992,326,262,52),"Hiệu ứng bắt quân",20,Cream);
        Effects(995,386,260);
        if (Button(new Rect(1002,512,242,79),live ? "Đầu hàng" :
            online != null && result == "" ? "Hủy tìm trận" : "Về menu",live ? Wine : Blue))
        {
            if (live) panel = Panel.Resign;
            else
            {
                online?.Cancel();
                Leave();
            }
        }
    }
}
}
