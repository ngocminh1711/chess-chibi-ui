using System;
using System.Collections.Generic;
using System.Linq;

namespace ChibiRealms.Domain
{
[Serializable]
public struct Square
{
    public int file, rank;
    public Square(int f, int r)
    {
        file = f;
        rank = r;
    }
}
[Serializable]
public struct Move
{
    public Square from, to;
    public string promotion;
}
// Uppercase pieces start at rank zero in both games. Turn and coordinates are independent of the camera.
public sealed class Board
{
    public readonly bool Eastern;
    public int Width => Eastern ? 9 : 8;
    public int Height => Eastern ? 10 : 8;
    public bool First { get; private set; } = true;
    public string Outcome { get; private set; }
    public bool Check => AttackedKing(First);
    private char[] cells;
    private int ep = -1, rights = 15, quiet;
    private readonly Dictionary<string, int> repetitions = new Dictionary<string, int>();
    public Board(bool eastern)
    {
        Eastern = eastern;
        cells = Enumerable.Repeat('.', Width * Height).ToArray();
        string back = eastern ? "RHEAKAEHR" : "RNBQKBNR";
        for (int x = 0; x < Width; x++)
        {
            Put(x, 0, back[x]);
            Put(x, Height - 1, char.ToLowerInvariant(back[x]));
            if (!eastern)
            {
                Put(x, 1, 'P');
                Put(x, 6, 'p');
            }
            else if (x % 2 == 0)
            {
                Put(x, 3, 'S');
                Put(x, 6, 's');
            }
            else if (x == 1 || x == 7)
            {
                Put(x, 2, 'C');
                Put(x, 7, 'c');
            }
        }
        repetitions[Key()] = 1;
    }
    private string Key() => new string(cells) + First + "/" + rights + "/" + ep;
    public char At(int x, int y) => cells[y * Width + x];
    private void Put(int x, int y, char piece) => cells[y * Width + x] = piece;
    private bool Inside(Square s) => s.file >= 0 && s.file < Width && s.rank >= 0 && s.rank < Height;
    private bool Palace(int x, int y, bool first) => x >= 3 && x <= 5 && (first ? y <= 2 : y >= 7);
    private bool Attacked(int x, int y, bool byFirst)
    {
        for (int i = 0; i < cells.Length; i++)
            if (cells[i] != '.' && char.IsUpper(cells[i]) == byFirst &&
                Geometry(new Square(i % Width, i / Width), new Square(x, y), true))
                return true;
        return false;
    }
    private bool AttackedKing(bool first)
    {
        int i = Array.IndexOf(cells, first ? 'K' : 'k');
        return i < 0 || Attacked(i % Width, i / Width, !first);
    }
    private bool Geometry(Square a, Square b, bool attack)
    {
        int x = a.file, y = a.rank, dx = b.file - x, dy = b.rank - y, h = Math.Abs(dx), v = Math.Abs(dy);
        if (h + v == 0)
            return false;
        char piece = At(x, y), target = At(b.file, b.rank);
        bool first = char.IsUpper(piece), straight = h == 0 || v == 0, diagonal = h == v;
        int step = first ? 1 : -1, screens = 0;
        if (straight || diagonal)
        {
            int sx = Math.Sign(dx), sy = Math.Sign(dy);
            for (int n = 1; n < Math.Max(h, v); n++)
                if (At(x + n * sx, y + n * sy) != '.')
                    screens++;
        }
        switch (char.ToUpperInvariant(piece))
        {
        case 'Q':
            return (straight || diagonal) && screens == 0;
        case 'R':
            return straight && screens == 0;
        case 'B':
            return diagonal && screens == 0;
        case 'N':
            return h * v == 2;
        case 'P':
            if (attack)
                return h == 1 && dy == step;
            if (h == 1)
                return dy == step && (target != '.' || ep == b.rank * Width + b.file);
            return h == 0 && target == '.' && (dy == step || (dy == 2 * step && y == (first ? 1 : 6) && screens == 0));
        case 'K':
            if (Eastern)
                return (h + v == 1 && Palace(b.file, b.rank, first)) ||
                       (attack && h == 0 && screens == 0 && char.ToUpperInvariant(target) == 'K');
            if (Math.Max(h, v) == 1)
                return true;
            int bit = (first ? 1 : 4) * (dx > 0 ? 1 : 2);
            return !attack && x == 4 && y == (first ? 0 : 7) && v == 0 && h == 2 && (rights & bit) != 0 &&
                   At(dx > 0 ? 7 : 0, y) == (first ? 'R' : 'r') && At(x + Math.Sign(dx), y) == '.' && target == '.' &&
                   (dx > 0 || At(1, y) == '.') && !AttackedKing(first) && !Attacked(x + Math.Sign(dx), y, !first);
        case 'H':
            return h * v == 2 && At(x + (h == 2 ? Math.Sign(dx) : 0), y + (v == 2 ? Math.Sign(dy) : 0)) == '.';
        case 'E':
            return h == 2 && v == 2 && screens == 0 && (first ? b.rank <= 4 : b.rank >= 5);
        case 'A':
            return h == 1 && v == 1 && Palace(b.file, b.rank, first);
        case 'S':
            return dx == 0 && dy == step || (first ? y >= 5 : y <= 4) && h == 1 && dy == 0;
        case 'C':
            return straight && screens == (target == '.' ? 0 : 1);
        default:
            return false;
        }
    }
    private void Place(Move m)
    {
        Square a = m.from, b = m.to;
        char p = At(a.file, a.rank);
        bool pawn = char.ToUpperInvariant(p) == 'P';
        if (pawn && a.file != b.file && At(b.file, b.rank) == '.')
            Put(b.file, a.rank, '.');
        if (!Eastern && char.ToUpperInvariant(p) == 'K' && Math.Abs(a.file - b.file) == 2)
        {
            int rook = b.file > a.file ? 7 : 0;
            Put((a.file + b.file) / 2, a.rank, At(rook, a.rank));
            Put(rook, a.rank, '.');
        }
        if (!string.IsNullOrEmpty(m.promotion))
        {
            char promoted = m.promotion == "knight" ? 'N' : char.ToUpperInvariant(m.promotion[0]);
            p = First ? promoted : char.ToLowerInvariant(promoted);
        }
        Put(a.file, a.rank, '.');
        Put(b.file, b.rank, p);
    }
    public bool Legal(Move m)
    {
        if (!Inside(m.from) || !Inside(m.to))
            return false;
        char p = At(m.from.file, m.from.rank), t = At(m.to.file, m.to.rank);
        if (p == '.' || char.IsUpper(p) != First || (t != '.' && char.IsUpper(t) == First) ||
            char.ToUpperInvariant(t) == 'K')
            return false;
        bool promote = char.ToUpperInvariant(p) == 'P' && (m.to.rank == 0 || m.to.rank == 7);
        if (promote ? (m.promotion != "queen" && m.promotion != "bishop" && m.promotion != "rook" &&
                       m.promotion != "knight")
                    : !string.IsNullOrEmpty(m.promotion))
            return false;
        if (!Geometry(m.from, m.to, false))
            return false;
        var original = cells;
        cells = (char[])original.Clone();
        Place(m);
        bool valid = !AttackedKing(First);
        cells = original;
        return valid;
    }
    public IEnumerable<Move> Moves()
    {
        for (int i = 0; i < cells.Length; i++)
            if (cells[i] != '.' && char.IsUpper(cells[i]) == First)
                for (int j = 0; j < cells.Length; j++)
                {
                    var m = new Move { from = new Square(i % Width, i / Width), to = new Square(j % Width, j / Width) };
                    if (char.ToUpperInvariant(cells[i]) == 'P' && (m.to.rank == 0 || m.to.rank == 7))
                        m.promotion = "queen";
                    if (Legal(m))
                        yield return m;
                }
    }
    public bool Play(Move m)
    {
        if (Outcome != null || !Legal(m))
            return false;
        char p = At(m.from.file, m.from.rank);
        quiet = char.ToUpperInvariant(p) == 'P' || At(m.to.file, m.to.rank) != '.' ? 0 : quiet + 1;
        if (!Eastern)
        {
            if (char.ToUpperInvariant(p) == 'K')
                rights &= First ? 12 : 3;
            foreach (var s in new[] { m.from, m.to })
                if (s.rank == 0 || s.rank == 7)
                {
                    int shift = s.rank == 0 ? 0 : 2;
                    if (s.file == 0)
                        rights &= ~(2 << shift);
                    if (s.file == 7)
                        rights &= ~(1 << shift);
                }
        }
        Place(m);
        ep = char.ToUpperInvariant(p) == 'P' && Math.Abs(m.from.rank - m.to.rank) == 2
                 ? ((m.from.rank + m.to.rank) / 2) * Width + m.from.file
                 : -1;
        First = !First;
        string key = Key();
        repetitions.TryGetValue(key, out int count);
        repetitions[key] = ++count;
        if (!Moves().Any())
            Outcome = Check || Eastern ? (First ? "Black wins" : Eastern ? "Red wins" : "White wins") : "Stalemate";
        else if (count >= 3)
            Outcome = Eastern ? "Repetition · adjudication required" : "Draw by repetition";
        else if (!Eastern && (quiet >= 100 || cells.All(c => ".Kk".Contains(c)) ||
                              (cells.Count(c => c != '.') == 3 && cells.Any(c => "BbNn".Contains(c)))))
            Outcome = "Draw";
        return true;
    }
}
}
