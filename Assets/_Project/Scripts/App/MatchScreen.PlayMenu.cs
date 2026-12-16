using UnityEngine;
using ChibiRealms.Presentation.Combat;

namespace ChibiRealms.App
{
public sealed partial class MatchScreen
{
    private Texture2D cards, hall;
    private GUIStyle lettering, field;
    private enum Panel { None, Settings, Games, Ranked, Resign, Difficulty }
    private Panel panel;
    private static readonly Color Gold = new Color32(239, 170, 67, 255);
    private static readonly Color Cream = new Color32(255, 236, 177, 255);
    private static readonly Color Ink = new Color32(7, 20, 40, 255);
    private static readonly Color Blue = new Color32(22, 71, 142, 255);
    private static readonly Color Jade = new Color32(9, 102, 107, 255);
    private static readonly Color Wine = new Color32(131, 40, 42, 255);
    private static readonly Color Violet = new Color32(85, 44, 132, 255);
    private static readonly Color Wood = new Color32(79, 43, 34, 255);
    private static readonly Color Gem = new Color32(91, 229, 255, 255);

    private static void Fill(Rect r, Color tint, float radius = 0)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, tint, 0, radius);
    }

    private static Rect Inset(Rect r, float d) => new Rect(r.x+d, r.y+d, r.width-2*d, r.height-2*d);

    private static void Frame(Rect r, Color face, bool lit = false)
    {
        Fill(new Rect(r.x, r.y+5, r.width, r.height), Ink, 18);
        Fill(r, lit ? Gem : Gold, 18);
        Fill(Inset(r, 2), Cream, 16);
        Fill(Inset(r, 4), Wood, 14);
        Fill(Inset(r, 6), face, 12);
        Fill(new Rect(r.x+9, r.y+8, r.width-18, 3), new Color(1,1,1,.22f), 1);
        Fill(new Rect(r.x+12, r.yMax-11, r.width-24, 3), new Color(0,0,0,.22f), 1);
    }

    private void Caption(Rect r, string words, int size, Color tint)
    {
        lettering.fontSize = size;
        lettering.normal.textColor = Ink;
        GUI.Label(new Rect(r.x+1, r.y+2, r.width, r.height), words, lettering);
        lettering.normal.textColor = tint;
        GUI.Label(r, words, lettering);
    }

    private static void Jewel(float x, float y, float size)
    {
        var matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(45, new Vector2(x,y));
        var r = new Rect(x-size/2, y-size/2, size, size);
        Fill(r, Gold);
        Fill(Inset(r, 2), Blue);
        Fill(Inset(r, 4), Gem);
        GUI.matrix = matrix;
    }

    private bool Button(Rect r, string label, Color color, int size = 23)
    {
        bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
        bool down = hover && GUIUtility.hotControl != 0;
        Frame(r, down ? Color.Lerp(color, Ink, .35f) : hover ? Color.Lerp(color, Color.white, .14f) : color, hover);
        if (down) r.y += 3;
        Caption(r, label, size, Cream);
        if (down) r.y -= 3;
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    private static void DrawGear(float x, float y)
    {
        var matrix = GUI.matrix;
        for (int i=0; i<4; i++)
        {
            GUIUtility.RotateAroundPivot(45,new Vector2(x,y));
            Fill(new Rect(x-4,y-20,8,40),Cream,2);
        }
        GUI.matrix = matrix;
        Fill(new Rect(x-15,y-15,30,30),Cream,15);
        Fill(new Rect(x-7,y-7,14,14),Ink,7);
    }

    private Texture2D controls;
    private GUIStyle goldType;

    // Pixel coordinates use the top-left origin of the 1752 x 897 transparent atlas.
    private void Ornament(Rect target, Rect source)
    {
        if (controls == null) { Frame(target, Ink); return; }
        GUI.DrawTextureWithTexCoords(target, controls, new Rect(source.x/1752f,
            1-source.yMax/897f, source.width/1752f, source.height/897f));
    }

    private void GoldLabel(Rect r, string label, int size)
    {
        goldType.fontSize = size;
        var content = new GUIContent(label);
        float width = goldType.CalcSize(content).x;
        if (width > r.width) goldType.fontSize = Mathf.FloorToInt(size*r.width/width);
        void Layer(float dy, Color color)
        {
            goldType.normal.textColor = color;
            GUI.Label(new Rect(r.x,r.y+dy,r.width,r.height),content,goldType);
        }
        Layer(3,Ink);
        Layer(1.5f,Gold);
        Layer(0,Cream);
    }

    private bool ArtButton(Rect r, Rect sprite, Rect textArea, string label, int size, bool selectedCard = false)
    {
        bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
        bool pressed = hover && GUIUtility.hotControl != 0;
        float lift = pressed ? 3 : hover ? -5 : selectedCard ? -3 : 0;
        Rect display = r;
        display.y += lift;
        // Keep glyphs on the same pixel coordinates while hovering.
        if (pressed) textArea.y += 3;
        Ornament(display,sprite);
        GoldLabel(textArea,label,size);
        if (selectedCard)
        {
            var mark = new Rect(display.x+24,display.y+46,40,40);
            Fill(mark,Gold,20);
            Fill(Inset(mark,3),Jade,17);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(-45,mark.center);
            Fill(new Rect(mark.x+10,mark.y+13,4,12),Cream,2);
            Fill(new Rect(mark.x+10,mark.y+21,22,4),Cream,2);
            GUI.matrix = matrix;
        }
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    private void DrawPlayMenu()
    {
        if (Button(new Rect(38,28,94,72),"",Ink)) panel = Panel.Games;
        for (int row=0; row<3; row++) Fill(new Rect(66,50+12*row,38,5),Cream,2);
        if (Button(new Rect(1148,28,94,72),"",Ink)) panel = Panel.Settings;
        DrawGear(1195,64);
        var title = new Rect(258,23,764,82);
        Frame(title,Wood);
        GoldLabel(title,"ĐẤU TRƯỜNG KỲ ĐÀI",46);
        Jewel(640,23,28);
        Jewel(640,105,18);

        if (ArtButton(new Rect(75,111,540,369),new Rect(58,6,811,535),
            new Rect(264,386,184,63),"CỜ VUA",39,!eastern))
        {
            eastern = false;
            status = "";
        }
        if (ArtButton(new Rect(665,111,540,369),new Rect(889,6,796,535),
            new Rect(830,386,207,63),"CỜ TƯỚNG",38,eastern))
        {
            eastern = true;
            status = "";
        }
        Ornament(new Rect(218,478,844,60),new Rect(243,542,1264,97));
        GoldLabel(new Rect(494,480,292,56),"CHẾ ĐỘ CHƠI",28);
        if (ArtButton(new Rect(94,530,350,146),new Rect(21,639,560,241),
            new Rect(246,579,179,58),"ĐẤU VỚI MÁY",26))
        {
            if (!eastern) panel = Panel.Difficulty;
            else StartComputer();
        }
        if (ArtButton(new Rect(465,530,350,146),new Rect(582,639,571,241),
            new Rect(655,564,141,88),"PHÒNG\nTHƯỜNG",26)) EnterOnline();
        if (ArtButton(new Rect(836,530,350,146),new Rect(1155,639,581,241),
            new Rect(980,579,185,58),"XẾP HẠNG",27)) panel = Panel.Ranked;
        if (status.Length > 0) Caption(new Rect(80,676,1120,42),status,18,Cream);
    }

    private void StartComputer()
    {
        panel = Panel.None;
        computer = true;
        NewBoard();
        SaveOffline();
    }

    private void DrawPanel()
    {
        Fill(new Rect(0,0,1280,720),new Color(0,.02f,.08f,.79f));
        Frame(new Rect(290,119,700,482),Ink);
        var title = panel == Panel.Difficulty ? "CHỌN ĐỘ KHÓ" :
            panel == Panel.Games ? "TÙY CHỌN VÁN ĐẤU" : panel == Panel.Settings ? "CÀI ĐẶT" :
            panel == Panel.Resign ? "ĐẦU HÀNG?" : "XẾP HẠNG";
        Caption(new Rect(300,144,680,65),title,32,Cream);
        if (panel == Panel.Difficulty)
        {
            string[] labels = { "Dễ", "Khó", "Siêu khó" };
            int[] skills = { 3, 12, 20 };
            for (int i = 0; i < labels.Length; i++)
                if (Button(new Rect(340,220+i*87,600,72),labels[i],Blue))
                {
                    engineSkill = skills[i];
                    StartComputer();
                    return;
                }
        }
        else if (panel == Panel.Settings)
        {
            Caption(new Rect(330,215,620,40),"Địa chỉ máy chủ",21,Cream);
            Fill(new Rect(334,260,612,62),Blue,8);
            endpoint = GUI.TextField(new Rect(342,267,596,48),endpoint,field);
            Caption(new Rect(330,336,620,43),"Hiệu ứng bắt quân",21,Cream);
            Effects(340,394,600);
        }
        else if (panel == Panel.Games)
        {
            GUI.enabled = PlayerPrefs.HasKey(SaveKey);
            if (Button(new Rect(340,244,600,76),GUI.enabled ? "Tiếp tục ván đã lưu" : "Chưa có ván đã lưu",Blue))
            {
                panel = Panel.None;
                ResumeOffline();
            }
            GUI.enabled = true;
            if (Button(new Rect(340,354,600,76),"Hai người trên cùng máy",Jade))
            {
                panel = Panel.None;
                computer = false;
                NewBoard();
                SaveOffline();
            }
        }
        else if (panel == Panel.Resign)
        {
            if (Button(new Rect(340,303,600,78),"Xác nhận đầu hàng",Wine))
            {
                panel = Panel.None;
                online.Resign(seq);
            }
        }
        else Caption(new Rect(330,247,620,146),"Chế độ xếp hạng chưa mở trong bản demo.",25,Cream);
        if (Button(new Rect(500,498,280,69),"Quay lại",Wood)) panel = Panel.None;
    }

    private void Effects(float x, float y, float width)
    {
        float step = width / 3;
        for (int i=0; i<3; i++)
            if (Button(new Rect(x+i*step,y,step-4,62), i==0 ? "Đầy đủ" : i==1 ? "Giảm" : "Tắt",
                i==(int)effectsMode ? Jade : Ink, width < 400 ? 16 : 21))
            {
                effectsMode = (CaptureEffectsMode)i;
                boardScene?.CancelCapture();
            }
    }
}
}
