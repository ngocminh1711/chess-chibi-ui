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
        private const string BlackCannonPath = "Models/Tripo/xiangqi-black-cannon/";
        private static Material blackCannonMaterial;
        private static readonly Dictionary<char, Material> ChessMaterials = new Dictionary<char, Material>();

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
                if (!eastern)
                {
                    string role = name.Substring(name.LastIndexOf('-') + 1);
                    string path = role == "king" ? TripoKingPath + role : "Models/Tripo/" + role;
                    string prefix = role == "king" ? TripoKingPath + "king_character_3d_model_" : path + "-";
                    var color = Resources.Load<Texture2D>(prefix + (role == "king" ? "basecolor" : "color"));
                    if (color != null)
                    {
                        prefab = Resources.Load<GameObject>("Models/Tripo/Rigged/" + role);
                        if (prefab == null || prefab.GetComponent<Animation>() == null ||
                            prefab.GetComponentInChildren<SkinnedMeshRenderer>() == null)
                            prefab = Resources.Load<GameObject>(path);
                        if (prefab != null)
                            ChessMaterials[piece] = RoyalMaterial(prefix, color, char.IsUpper(piece));
                    }
                }
                if (eastern && piece == 'c')
                    prefab = Resources.Load<GameObject>(BlackCannonPath + "cannon");
                if (!eastern && piece == 'K' && prefab == null)
                {
                    whiteKingMaterial = Resources.Load<Material>(WhiteKingPath + "king-white");
                    if (whiteKingMaterial != null)
                        prefab = whiteKingModel = Resources.Load<GameObject>(WhiteKingPath + "mesh");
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
            if (!eastern && ChessMaterials.TryGetValue(piece, out var material))
                return CreateNormalized(prefab, parent, Chess[piece], material);
            if (eastern && piece == 'c' && prefab.name == "cannon")
                return CreateBlackCannon(prefab, parent);
            var instance = Object.Instantiate(prefab, parent);
            if (!eastern && piece == 'K' && whiteKingMaterial != null && prefab == whiteKingModel)
            {
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                    renderer.sharedMaterial = whiteKingMaterial;
            }
            return instance;
        }

        private static Material RoyalMaterial(string prefix, Texture2D color, bool white)
        {
            var shader = Resources.Load<Shader>("Models/Tripo/Royal");
            var mat = new Material(shader != null && shader.isSupported ? shader : Shader.Find("Standard")) {
                mainTexture = color, color = white ? Color.white : new Color(.52f,.64f,.91f)
            };
            if (mat.HasProperty("_DetailNormal"))
            {
                mat.SetTexture("_DetailNormal", Resources.Load<Texture2D>(prefix+"normal"));
                mat.SetTexture("_Metal", Resources.Load<Texture2D>(prefix+"metallic"));
                mat.SetTexture("_Rough", Resources.Load<Texture2D>(prefix+"roughness"));
            }
            return mat;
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
            var skin = mesh.GetComponentInChildren<SkinnedMeshRenderer>();
            if (name.StartsWith("chess-") && skin != null && mesh.GetComponent<Animation>() != null)
            {
                // The bake centers the feet at zero, height 1, including the knight.
                // Animated bounds include all poses and must not determine the scale.
                skin.sharedMaterial = material;
                mesh.transform.localRotation = Quaternion.Euler(0,180,0) * mesh.transform.localRotation;
                mesh.transform.localScale *= name.EndsWith("-pawn") ? 1.16f :
                    name.EndsWith("-king") || name.EndsWith("-rook") || name.EndsWith("-bishop") ? 1.18f : 1.29f;
                root.AddComponent<ChessRig>().Bind(mesh);
                return root;
            }
            // Keep the facing correction on the child so combat can turn the parent.
            if (name.StartsWith("chess-"))
                mesh.transform.localRotation = Quaternion.Euler(0,name.EndsWith("-knight") ? 120 : 180,0) *
                    mesh.transform.localRotation;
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
                bool pawn = name.EndsWith("-pawn");
                float scale = Mathf.Min((pawn ? .91f : name.StartsWith("chess-") ? 1.06f : .82f) / span,
                    (pawn ? 1.23f : 1.5f) / Mathf.Max(bounds.size.y, .0001f));
                mesh.transform.localScale *= scale;
                var scaled = renderers[0].bounds;
                foreach (var renderer in renderers) scaled.Encapsulate(renderer.bounds);
                var offset = new Vector3(scaled.center.x, scaled.min.y, scaled.center.z) - root.transform.position;
                mesh.transform.position -= offset;
            }
            return root;
        }
    }
}
