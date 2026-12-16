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
        private const string WhiteKingPath = "Models/TripoSR/chess-white-king/";
        private static Material whiteKingMaterial;
        private static GameObject whiteKingModel;
        private const string TripoKingPath = "Models/Tripo/chess-white-king/";
        private static Material tripoKingMaterial;
        private const string BlackCannonPath = "Models/Tripo/xiangqi-black-cannon/";
        private static Material blackCannonMaterial;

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
                prefab = null;
                if (eastern && piece == 'c')
                    prefab = Resources.Load<GameObject>(BlackCannonPath + "cannon");
                if (!eastern && piece == 'K')
                {
                    prefab = Resources.Load<GameObject>(TripoKingPath + "king");
                    if (prefab == null)
                    {
                        whiteKingMaterial = Resources.Load<Material>(WhiteKingPath + "king-white");
                        if (whiteKingMaterial != null)
                            prefab = whiteKingModel = Resources.Load<GameObject>(WhiteKingPath + "mesh");
                    }
                }
                if (prefab == null) prefab = Resources.Load<GameObject>("Models/" + name);
                Cache[name] = prefab;
            }
            return prefab;
        }

        public static GameObject Create(char piece, bool eastern, Transform parent)
        {
            var prefab = Load(piece, eastern);
            if (prefab == null) return null;
            if (eastern && piece == 'c' && prefab.name == "cannon")
                return CreateBlackCannon(prefab, parent);
            if (!eastern && piece == 'K' && prefab.name == "king")
            {
                if (tripoKingMaterial == null)
                {
                    tripoKingMaterial = new Material(Shader.Find("Standard"));
                    tripoKingMaterial.mainTexture = Resources.Load<Texture2D>(
                        TripoKingPath + "king_character_3d_model_basecolor");
                }
                return CreateNormalized(prefab, parent, "chess-white-king", tripoKingMaterial);
            }
            var instance = Object.Instantiate(prefab, parent);
            if (!eastern && piece == 'K' && whiteKingMaterial != null && prefab == whiteKingModel)
            {
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                    renderer.sharedMaterial = whiteKingMaterial;
            }
            return instance;
        }

        private static GameObject CreateBlackCannon(GameObject model, Transform parent)
        {
            if (blackCannonMaterial == null)
            {
                blackCannonMaterial = new Material(Shader.Find("Standard"));
                blackCannonMaterial.mainTexture = Resources.Load<Texture2D>(
                    BlackCannonPath + "priest_character_3d_model_basecolor");
            }
            return CreateNormalized(model, parent, "xiangqi-black-cannon", blackCannonMaterial);
        }

        private static GameObject CreateNormalized(GameObject model, Transform parent, string name, Material material)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var mesh = Object.Instantiate(model, root.transform, false);
            var renderers = mesh.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return root;
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                renderer.sharedMaterial = material;
            }
            float span = Mathf.Max(bounds.size.x, bounds.size.z);
            if (span > 0.0001f)
            {
                float scale = Mathf.Min(.82f / span, 1.5f / Mathf.Max(bounds.size.y, .0001f));
                mesh.transform.localScale *= scale;
                var scaled = renderers[0].bounds;
                foreach (var renderer in renderers) scaled.Encapsulate(renderer.bounds);
                var offset = new Vector3(scaled.center.x, scaled.min.y, scaled.center.z) - root.transform.position;
                mesh.transform.position -= offset;
            }
            if (name == "chess-white-king") root.transform.localRotation = Quaternion.Euler(0, 180, 0);
            return root;
        }
    }
}
