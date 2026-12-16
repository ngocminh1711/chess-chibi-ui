using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using ChibiRealms.Domain;

namespace ChibiRealms.Infrastructure
{
    public static class StockfishOpponent
    {
#if UNITY_IOS && !UNITY_EDITOR
        private const string Library = "__Internal";
#else
        private const string Library = "ChibiStockfish";
#endif
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int chibi_stockfish_move(string history, int skill, int milliseconds,
            StringBuilder output, int capacity);

        public static Move? Choose(IReadOnlyList<Move> history, int skill, int milliseconds)
        {
#if UNITY_IOS && !UNITY_EDITOR && !CHIBI_STOCKFISH_IOS
            return null;
#else
            var uci = new StringBuilder();
            foreach (var move in history)
            {
                uci.Append((char)('a' + move.from.file)).Append((char)('1' + move.from.rank));
                uci.Append((char)('a' + move.to.file)).Append((char)('1' + move.to.rank));
                if (!string.IsNullOrEmpty(move.promotion))
                    uci.Append(move.promotion == "knight" ? 'n' : move.promotion[0]);
                uci.Append(' ');
            }
            try
            {
                var result = new StringBuilder(16);
                if (chibi_stockfish_move(uci.ToString(), skill, milliseconds, result, result.Capacity) == 0)
                    return null;
                string s = result.ToString();
                if (s.Length < 4 || s.Length > 5 || s[0] < 'a' || s[0] > 'h' ||
                    s[2] < 'a' || s[2] > 'h' || s[1] < '1' || s[1] > '8' || s[3] < '1' || s[3] > '8')
                    return null;
                string promotion = s.Length == 5 ? s[4] switch
                {
                    'q' => "queen", 'r' => "rook", 'b' => "bishop", 'n' => "knight", _ => null
                } : null;
                return new Move { from = new Square(s[0]-'a', s[1]-'1'),
                    to = new Square(s[2]-'a', s[3]-'1'), promotion = promotion };
            }
            catch (DllNotFoundException) { return null; }
            catch (EntryPointNotFoundException) { return null; }
            catch (BadImageFormatException) { return null; }
#endif
        }
    }
}
