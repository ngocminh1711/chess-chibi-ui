using System.Collections.Generic;
using UnityEngine;

namespace ChibiRealms.Presentation.Combat
{
    public static class ChibiModels
    {
        private static readonly Dictionary<char, string> Chess = Names("KQRBNP",
            new[] { "king", "queen", "rook", "bishop", "knight", "pawn" }, "chess-", "white-");
        private static readonly Dictionary<char, string> Xiangqi = Names("KRHEACS",
            new[] { "general", "chariot", "horse", "elephant", "advisor", "cannon", "soldier" }, "xiangqi-", "red-");
        private static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();

        private static Dictionary<char, string> Names(string codes, string[] roles, string prefix, string first)
        {
            var names = new Dictionary<char, string>();
            for (int i = 0; i < codes.Length; i++)
            {
                names[codes[i]] = prefix + first + roles[i];
                names[char.ToLowerInvariant(codes[i])] = prefix + "black-" + roles[i];
            }
            return names;
        }

        public static GameObject Load(char piece, bool eastern)
        {
            if (!(eastern ? Xiangqi : Chess).TryGetValue(piece, out var name)) return null;
            if (!Cache.TryGetValue(name, out var prefab))
            {
                prefab = Resources.Load<GameObject>("Models/" + name);
                Cache[name] = prefab;
            }
            return prefab;
        }
    }
}
