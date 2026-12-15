using System.Collections.Generic;
using ChibiRealms.Domain;
using UnityEngine;

namespace ChibiRealms.App
{
    // The scene is rendered into the match panel. Input uses projected board coordinates.
    public sealed class BoardSceneRenderer : System.IDisposable
    {
        private const int Layer = 30;
        private readonly GameObject root;
        private readonly Camera camera;
        private readonly RenderTexture target;
        private readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        private readonly List<Material> ownedMaterials = new List<Material>();
        private GameObject[] pieces, markers;
        private char[] shown;
        private Rect[] hitRects;
        private bool eastern, flipped, initialized;
        private int width, height;
        private Material selectedMaterial, targetMaterial;
        private static readonly Dictionary<char, string> Chess = Names("KQRBNP",
            new[] { "king", "queen", "rook", "bishop", "knight", "pawn" }, "chess-", "white-");
        private static readonly Dictionary<char, string> Xiangqi = Names("KRHEACS",
            new[] { "general", "chariot", "horse", "elephant", "advisor", "cannon", "soldier" }, "xiangqi-", "red-");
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

        public BoardSceneRenderer()
        {
            root = new GameObject("Match 3D scene");
            root.transform.position = new Vector3(200, 0, 200);
            SetLayer(root);
            var cameraObject = new GameObject("Board camera");
            cameraObject.transform.SetParent(root.transform, false);
            SetLayer(cameraObject);
            camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.12f, .09f, .07f, 1);
            camera.cullingMask = 1 << Layer;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 50;
            target = new RenderTexture(636, 687, 24, RenderTextureFormat.ARGB32) { name = "Match 3D" };
            target.Create();
            camera.targetTexture = target;
            camera.aspect = 424f / 458f;
            var lightObject = new GameObject("Board light");
            lightObject.transform.SetParent(root.transform, false);
            SetLayer(lightObject);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, .91f, .78f);
            light.intensity = 1.25f;
            light.cullingMask = 1 << Layer;
            lightObject.transform.rotation = Quaternion.Euler(50, -35, 0);
            selectedMaterial = MaterialFor(new Color(1f, .70f, .10f));
            targetMaterial = MaterialFor(new Color(.15f, .85f, .47f));
        }

        public RenderTexture Texture => target;

        private static void SetLayer(GameObject go)
        {
            go.layer = Layer;
            foreach (Transform child in go.transform) SetLayer(child.gameObject);
        }
        private Material MaterialFor(Color color, Texture texture = null)
        {
            var material = new Material(Shader.Find("Standard")) { color = color };
            if (texture != null) material.mainTexture = texture;
            ownedMaterials.Add(material);
            return material;
        }
        private GameObject Shape(PrimitiveType type, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(boardRoot.transform, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(go.GetComponent<Collider>());
            SetLayer(go);
            return go;
        }
        private Vector3 Position(int file, int rank)
        {
            int x = flipped ? width - 1 - file : file;
            int z = flipped ? height - 1 - rank : rank;
            return new Vector3(x - (width - 1) * .5f, 0, z - (height - 1) * .5f);
        }
        private void Line(Vector3 a, Vector3 b, Material material)
        {
            Vector3 delta = b - a;
            Shape(PrimitiveType.Cube, (a+b)*.5f, new Vector3(.025f, .018f, delta.magnitude),
                material, Quaternion.LookRotation(delta));
        }
        private void ClearBoard()
        {
            // Keep camera and light alive across matches. Board objects live under this child.
            if (boardRoot != null) Object.Destroy(boardRoot);
            pieces = null;
        }
        private GameObject boardRoot;
        private void Build(Board board, bool reverse)
        {
            ClearBoard();
            eastern = board.Eastern;
            flipped = reverse;
            width = board.Width;
            height = board.Height;
            boardRoot = new GameObject("Board");
            boardRoot.transform.SetParent(root.transform, false);
            SetLayer(boardRoot);
            var surface = MaterialFor(Color.white, Resources.Load<Texture2D>("Art/board-" + (eastern ? "xiangqi" : "chess")));
            // A quad's front faces local -Z, rotated to face upward.
            var plane = Shape(PrimitiveType.Quad, new Vector3(0, -.035f, 0),
                new Vector3(width + .5f, height + .5f, 1), surface, Quaternion.Euler(90, 0, 0));
            plane.transform.SetParent(boardRoot.transform, false);
            plane.transform.localPosition = new Vector3(0, -.035f, 0);
            plane.transform.localRotation = Quaternion.Euler(90, 0, 0);
            plane.transform.localScale = new Vector3(width + .5f, height + .5f, 1);
            var dark = MaterialFor(new Color(.38f, .22f, .12f));
            var light = MaterialFor(new Color(.88f, .72f, .47f));
            if (!eastern)
            {
                for (int r=0;r<height;r++) for (int f=0;f<width;f++)
                {
                    var p = Position(f,r);
                    var tile = Shape(PrimitiveType.Cube, p + Vector3.down * .025f,
                        new Vector3(.998f,.035f,.998f), (r+f)%2 == 0 ? dark : light, Quaternion.identity);
                    tile.transform.SetParent(boardRoot.transform, false);
                }
            }
            else
            {
                var ink = MaterialFor(new Color(.28f,.16f,.08f));
                Vector3 P(float x, float z) => new Vector3(x - 4, 0, z - 4.5f);
                for (int r=0;r<10;r++) Line(P(0,r), P(8,r), ink);
                for (int f=0;f<9;f++)
                {
                    Line(P(f,0),P(f,4),ink);
                    Line(P(f,5),P(f,9),ink);
                }
                Line(P(0,4),P(0,5),ink); Line(P(8,4),P(8,5),ink);
                for (int r=0;r<=7;r+=7) { Line(P(3,r),P(5,r+2),ink); Line(P(5,r),P(3,r+2),ink); }
            }
            // Fit both the board and the tops of the pieces in the camera.
            var center = root.transform.position + Vector3.up * .45f;
            camera.transform.position = center + new Vector3(0, 11, -9);
            camera.transform.LookAt(center);
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (float x in new[] { -width*.5f-.3f, width*.5f+.3f })
            foreach (float z in new[] { -height*.5f-.3f, height*.5f+.3f })
            foreach (float y in new[] { -.1f, 1.35f })
            {
                float v = Vector3.Dot(root.transform.position + new Vector3(x,y,z) - center, camera.transform.up);
                minY = Mathf.Min(minY,v); maxY = Mathf.Max(maxY,v);
            }
            var shift = camera.transform.up * ((minY + maxY) * .5f);
            camera.transform.position += shift;
            camera.orthographicSize = Mathf.Max((maxY-minY)*.5f, (width*.5f+.3f)/camera.aspect) * 1.03f;
            int count = width * height;
            pieces = new GameObject[count];
            markers = new GameObject[count];
            shown = new char[count];
            hitRects = new Rect[count];
            for (int r=0;r<height;r++) for (int f=0;f<width;f++)
            {
                int i = r*width+f;
                Vector3 p = root.transform.position + Position(f,r);
                Vector3 a = camera.WorldToViewportPoint(p + new Vector3(-.5f,0,.5f));
                Vector3 b = camera.WorldToViewportPoint(p + new Vector3(.5f,0,-.5f));
                hitRects[i] = Rect.MinMaxRect(8+a.x*424, 101+(1-a.y)*458, 8+b.x*424, 101+(1-b.y)*458);
                markers[i] = Shape(PrimitiveType.Cylinder, Position(f,r)+Vector3.up*.015f,
                    new Vector3(.95f,.012f,.95f), targetMaterial, Quaternion.identity);
                markers[i].SetActive(false);
            }
            initialized = true;
        }
        public void Sync(Board board, bool reverse, int selected, HashSet<int> targets)
        {
            if (!initialized || eastern != board.Eastern || flipped != reverse) Build(board, reverse);
            for (int r=0;r<height;r++) for (int f=0;f<width;f++)
            {
                int i = r*width+f;
                char piece = board.At(f,r);
                if (shown[i] != piece)
                {
                    if (pieces[i] != null) Object.Destroy(pieces[i]);
                    pieces[i] = null;
                    shown[i] = piece;
                    var names = eastern ? Xiangqi : Chess;
                    if (names.TryGetValue(piece, out var name))
                    {
                        if (!prefabs.TryGetValue(name, out var prefab))
                        {
                            prefab = Resources.Load<GameObject>("Models/" + name);
                            prefabs[name] = prefab;
                        }
                        if (prefab != null)
                        {
                            pieces[i] = Object.Instantiate(prefab, boardRoot.transform);
                            pieces[i].transform.localPosition = Position(f,r) + Vector3.up*.025f;
                            SetLayer(pieces[i]);
                        }
                    }
                }
                bool mark = selected == i || (selected >= 0 && targets.Contains(i));
                if (markers[i].activeSelf != mark) markers[i].SetActive(mark);
                if (mark) markers[i].GetComponent<Renderer>().sharedMaterial = selected == i ? selectedMaterial : targetMaterial;
            }
        }
        public Rect HitRect(int index) => hitRects[index];
        public void Dispose()
        {
            camera.targetTexture = null;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(root);
            foreach (var material in ownedMaterials) Object.Destroy(material);
        }
    }
}
