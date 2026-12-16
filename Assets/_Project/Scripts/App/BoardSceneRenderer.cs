using System.Collections.Generic;
using ChibiRealms.Domain;
using ChibiRealms.Presentation.Combat;
using UnityEngine;

namespace ChibiRealms.App
{
    // The scene is rendered into the match panel. Input uses projected board coordinates.
    public sealed class BoardSceneRenderer : System.IDisposable
    {
        private const int Layer = 30;
        internal static float PieceScale(bool eastern) => eastern ? .74f : .98f;
        // Model fronts point down the local -Z axis. Side ownership never changes with rank.
        internal static Quaternion SideFacing(char piece, bool flipped) =>
            char.IsUpper(piece) != flipped ? Quaternion.Euler(0,180,0) : Quaternion.identity;
        private readonly GameObject root;
        private readonly Camera camera;
        private readonly RenderTexture target;
        private readonly List<Material> ownedMaterials = new List<Material>();
        private GameObject[] pieces, markers;
        private ChessRig[] rigs;
        private char[] shown;
        private Rect[] hitRects;
        private bool eastern, flipped, initialized;
        private int width, height;
        private Material selectedMaterial, targetMaterial, contactMaterial, captureMaterial;
        private int selectedSquare = -1;
        private BoardCaptureAnimation capture;
        private int moving = -1, castleRook = -1;
        private Vector3 moveStart, rookStart;
        private float moveTime, moveDuration;
        private char mover;
        private readonly CaptureStyleCatalog captureStyles = Resources.Load<CaptureStyleCatalog>("Combat/CaptureStyles");
        public bool IsCapturePlaying => capture != null;
        public bool IsMovePlaying => moving >= 0 || IsCapturePlaying;
        private Vector3 home, focus;
        private Quaternion boardRotation;
        private float baseSize, zoom = 1, pinchDistance;
        private int pinchFrame = -1;
        private Camera portraitCamera;
        private RenderTexture portrait;
        private GameObject portraitActor;
        private char portraitCode;
        public float Zoom => zoom;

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
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << Layer;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 50;
            // Preserve 1.28 aspect and cap the mobile render target at 1.28 megapixels.
            int widthPixels = Screen.width >= 1280 ? 1280 : 1024;
            target = new RenderTexture(widthPixels, widthPixels * 25 / 32, 24, RenderTextureFormat.ARGB32)
                { name = "Match 3D", filterMode = FilterMode.Bilinear };
            target.Create();
            camera.targetTexture = target;
            camera.aspect = 424f / 458f;
            var lightObject = new GameObject("Board light");
            lightObject.transform.SetParent(root.transform, false);
            SetLayer(lightObject);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, .91f, .78f);
            light.intensity = .66f;
            light.cullingMask = 1 << Layer;
            lightObject.transform.rotation = Quaternion.Euler(50, -35, 0);
            var fill = new GameObject("Cool fill").AddComponent<Light>();
            fill.transform.SetParent(root.transform,false);
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(20,55,0);
            fill.cullingMask = 1 << Layer;
            fill.color = new Color(.72f,.83f,1);
            fill.intensity = .28f;
            selectedMaterial = MaterialFor(new Color(1f, .70f, .10f));
            targetMaterial = MaterialFor(new Color(.15f, .85f, .47f));
            captureMaterial = MaterialFor(new Color(1, .26f, .12f));
            var contact = Resources.Load<Shader>("Combat/Contact");
            if (contact != null && contact.isSupported)
            {
                contactMaterial = new Material(contact);
                ownedMaterials.Add(contactMaterial);
            }
        }

        public RenderTexture Texture => target;
        public void ShowBoard(bool visible)
        {
            if (camera.enabled != visible) camera.enabled = visible;
        }

        internal static void SetLayer(GameObject go)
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
        internal static void Ground(GameObject actor, Material material)
        {
            if (material == null) return;
            var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "Foot shadow";
            shadow.transform.SetParent(actor.transform, false);
            shadow.transform.localRotation = Quaternion.Euler(90, 0, 0);
            shadow.transform.localScale = new Vector3(1.05f, .87f, 1);
            Object.Destroy(shadow.GetComponent<Collider>());
            var renderer = shadow.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
        private void BuildBattlefield()
        {
            var stone = MaterialFor(eastern ? new Color(.28f,.13f,.10f) : new Color(.19f,.16f,.25f));
            var gold = MaterialFor(new Color(.83f,.59f,.25f));
            var roof = MaterialFor(eastern ? new Color(.10f,.42f,.36f) : new Color(.19f,.32f,.57f));
            var banner = MaterialFor(eastern ? new Color(.72f,.19f,.12f) : new Color(.55f,.23f,.57f));
            Shape(PrimitiveType.Cube, new Vector3(0,-.30f,0),
                new Vector3(width+1.65f,.38f,height+1.65f), stone, Quaternion.identity);
            Shape(PrimitiveType.Cube, new Vector3(0,-.12f,0),
                new Vector3(width+1.5f,.10f,height+1.5f), gold, Quaternion.identity);
            foreach (float x in new[] { -(width*.5f+.43f), width*.5f+.43f })
            foreach (float z in new[] { -(height*.5f+.43f), height*.5f+.43f })
            {
                Shape(PrimitiveType.Cylinder, new Vector3(x,.10f,z), new Vector3(.65f,.16f,.65f), stone, Quaternion.identity);
                Shape(PrimitiveType.Cylinder, new Vector3(x,.29f,z), new Vector3(.57f,.035f,.57f), gold, Quaternion.identity);
                Shape(PrimitiveType.Cylinder, new Vector3(x,.53f,z), new Vector3(.43f,.23f,.43f), stone, Quaternion.identity);
                Shape(PrimitiveType.Cube, new Vector3(x,.79f,z), new Vector3(.68f,.13f,.68f), gold, Quaternion.identity);
                Shape(PrimitiveType.Cube, new Vector3(x,.94f,z), new Vector3(.46f,.25f,.46f), roof, Quaternion.Euler(0,45,0));
                Shape(PrimitiveType.Sphere, new Vector3(x,1.10f,z), Vector3.one*.16f, gold, Quaternion.identity);
            }
            foreach (float x in new[] { -(width*.5f+.50f), width*.5f+.50f })
            for (int i = 0; i < 3; i++)
            {
                float z = (i-1)*height*.26f;
                Shape(PrimitiveType.Cube, new Vector3(x,.04f,z), new Vector3(.30f,.22f,.65f), stone, Quaternion.identity);
                Shape(PrimitiveType.Cube, new Vector3(x,.17f,z), new Vector3(.31f,.05f,.66f), gold, Quaternion.identity);
                Shape(PrimitiveType.Cube, new Vector3(x,.30f,z), new Vector3(.20f,.20f,.40f), banner, Quaternion.identity);
            }
        }
        private void ClearBoard()
        {
            CancelCapture();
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
            if (!eastern)
            {
                // Image bounds of the playable grid are x=102..1152, y=87..1163
                // in the 1254px artwork. Map those bounds to the 8x8 board.
                var texture = Resources.Load<Texture2D>("Art/battlefield-chess");
                var surface = MaterialFor(Color.white, texture);
                Shape(PrimitiveType.Quad, new Vector3(0,-.035f,-.015f),
                    new Vector3(8f*1254/1050, 8f*1254/1076, 1), surface, Quaternion.Euler(90,0,0));
            }
            else
            {
            BuildBattlefield();
            var surface = MaterialFor(new Color(.72f,.52f,.29f));
            // A quad's front faces local -Z, rotated to face upward.
            var plane = Shape(PrimitiveType.Quad, new Vector3(0, -.035f, 0),
                new Vector3(width + .5f, height + .5f, 1), surface, Quaternion.Euler(90, 0, 0));
            plane.transform.SetParent(boardRoot.transform, false);
            plane.transform.localPosition = new Vector3(0, -.035f, 0);
            plane.transform.localRotation = Quaternion.Euler(90, 0, 0);
            plane.transform.localScale = new Vector3(width + .5f, height + .5f, 1);
            }
            var dark = MaterialFor(new Color(.22f, .28f, .42f));
            var light = MaterialFor(new Color(.88f, .77f, .55f));
            if (eastern)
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
            camera.transform.position = center + (eastern ? new Vector3(0,11,-9) : new Vector3(0,10.6f,-10));
            camera.transform.LookAt(center);
            boardRotation = camera.transform.rotation;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (float x in new[] { -width*.5f-.9f, width*.5f+.9f })
            foreach (float z in new[] { -height*.5f-.9f, height*.5f+.9f })
            foreach (float y in new[] { -.5f, 1.4f })
            {
                float v = Vector3.Dot(root.transform.position + new Vector3(x,y,z) - center, camera.transform.up);
                minY = Mathf.Min(minY,v); maxY = Mathf.Max(maxY,v);
            }
            var shift = camera.transform.up * ((minY + maxY) * .5f);
            camera.transform.position += shift;
            camera.orthographicSize = Mathf.Max((maxY-minY)*.5f, (width*.5f+.9f)/camera.aspect) * 1.03f;
            if (!eastern)
            {
                camera.aspect = 1.28f;
                camera.orthographicSize = 3.74f;
                camera.transform.position -= camera.transform.up * .08f;
            }
            else camera.aspect = 424f/458f;
            home = camera.transform.position;
            baseSize = camera.orthographicSize;
            zoom = 1;
            focus = Vector3.zero;
            int count = width * height;
            pieces = new GameObject[count];
            rigs = new ChessRig[count];
            markers = new GameObject[count];
            shown = new char[count];
            hitRects = new Rect[count];
            for (int r=0;r<height;r++) for (int f=0;f<width;f++)
            {
                int i = r*width+f;
                markers[i] = Shape(PrimitiveType.Cylinder, Position(f,r)+Vector3.up*.015f,
                    new Vector3(.95f,.012f,.95f), targetMaterial, Quaternion.identity);
                markers[i].SetActive(false);
            }
            initialized = true;
            ProjectBoard();
        }
        private void ProjectBoard()
        {
            camera.orthographicSize = baseSize / zoom;
            camera.transform.position = home + focus * (1 - 1/zoom);
            camera.transform.rotation = boardRotation;
            for (int i=0;i<hitRects.Length;i++)
            {
                var p = root.transform.position + Position(i%width,i/width);
                var a = camera.WorldToViewportPoint(p + new Vector3(-.5f,0,.5f));
                var b = camera.WorldToViewportPoint(p + new Vector3(.5f,0,-.5f));
                hitRects[i] = Rect.MinMaxRect(8+a.x*424,101+(1-a.y)*458,8+b.x*424,101+(1-b.y)*458);
            }
        }

        public void ZoomAt(float value, Vector2 uv)
        {
            if (!initialized || eastern) return;
            float next = Mathf.Clamp(value,1,2.2f);
            var delta = new Vector3((uv.x-.5f)*2*baseSize*camera.aspect,0,0) +
                camera.transform.up * ((.5f-uv.y)*2*baseSize);
            if (next > zoom)
                focus = (focus*(1-1/zoom)+delta*(1/zoom-1/next))/(1-1/next);
            zoom = next;
            ProjectBoard();
        }

        public bool ZoomInput(Rect area)
        {
            var e = Event.current;
            Vector2 Uv(Vector2 p) => Rect.PointToNormalized(area,p);
            if (e.type == EventType.ScrollWheel && area.Contains(e.mousePosition))
            {
                ZoomAt(zoom * Mathf.Exp(-e.delta.y*.06f),Uv(e.mousePosition));
                e.Use();
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0).position;
                var b = Input.GetTouch(1).position;
                var mid = (a+b)*.5f;
                mid.y = Screen.height-mid.y;
                mid = GUI.matrix.inverse.MultiplyPoint3x4(mid);
                float distance = Vector2.Distance(a,b);
                if (area.Contains(mid) && pinchDistance > 1) ZoomAt(zoom*distance/pinchDistance,Uv(mid));
                pinchDistance = distance;
                pinchFrame = Time.frameCount;
                return true;
            }
            pinchDistance = 0;
            if (pinchFrame >= 0 && (Input.touchCount > 0 || Time.frameCount == pinchFrame)) return true;
            pinchFrame = -1;
#endif
            return false;
        }

        public Texture Portrait(char code)
        {
            if (portraitCode == code && portrait != null && portrait.IsCreated()) return portrait;
            if (portraitCamera == null)
            {
                portraitCamera = new GameObject("Piece portrait").AddComponent<Camera>();
                portraitCamera.enabled = false;
                portraitCamera.transform.SetParent(root.transform,false);
                portraitCamera.CopyFrom(camera);
                portrait = new RenderTexture(384,320,24);
                portraitCamera.targetTexture = portrait;
                portraitCamera.aspect = 1.2f;
            }
            if (portraitActor != null) { portraitActor.SetActive(false); Object.Destroy(portraitActor); }
            portraitActor = ChibiModels.Create(code,false,root.transform);
            if (portraitActor == null) return null;
            portraitCode = code;
            SetLayer(portraitActor);
            portraitActor.transform.localPosition = new Vector3(30,0,0);
            var parts = portraitActor.GetComponentsInChildren<Renderer>();
            if (parts.Length == 0) return null;
            var bounds = parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            portraitCamera.transform.position = bounds.center + new Vector3(.4f,.52f,-4);
            portraitCamera.transform.LookAt(bounds.center);
            portraitCamera.orthographicSize = Mathf.Max(bounds.size.y*.58f,bounds.size.x*.52f);
            portraitCamera.Render();
            return portrait;
        }
        public void Sync(Board board, bool reverse, int selected, HashSet<int> targets)
        {
            if (!initialized || eastern != board.Eastern || flipped != reverse) Build(board, reverse);
            selectedSquare = selected;
            for (int r=0;r<height;r++) for (int f=0;f<width;f++)
            {
                int i = r*width+f;
                char piece = board.At(f,r);
                if (shown[i] != piece)
                {
                    if (pieces[i] != null) Object.Destroy(pieces[i]);
                    pieces[i] = null;
                    rigs[i] = null;
                    shown[i] = piece;
                    var prefab = ChibiModels.Load(piece, eastern);
                    if (prefab != null)
                    {
                        pieces[i] = ChibiModels.Create(piece, eastern, boardRoot.transform);
                        rigs[i] = pieces[i].GetComponent<ChessRig>();
                        pieces[i].transform.localRotation = SideFacing(piece, flipped);
                        pieces[i].transform.localPosition = Position(f,r) + Vector3.up*.025f;
                        pieces[i].transform.localScale = Vector3.one * PieceScale(eastern);
                        if (!eastern) Ground(pieces[i], contactMaterial);
                        SetLayer(pieces[i]);
                        if (moving == i) Travel(i,moveStart,mover,0);
                        if (castleRook == i) Travel(i,rookStart,'R',0);
                    }
                }
                if (pieces[i] != null)
                {
                    bool visible = capture == null || capture.Destination != i;
                    if (pieces[i].activeSelf != visible) pieces[i].SetActive(visible);
                }
                bool mark = selected == i || (selected >= 0 && targets.Contains(i));
                if (markers[i].activeSelf != mark) markers[i].SetActive(mark);
                if (mark)
                {
                    bool enemy = !eastern && selected != i && piece != '.';
                    markers[i].GetComponent<Renderer>().sharedMaterial = selected == i ? selectedMaterial :
                        enemy ? captureMaterial : targetMaterial;
                    float diameter = eastern || selected == i || enemy ? .95f : .29f;
                    markers[i].transform.localScale = new Vector3(diameter, .012f, diameter);
                }
            }
        }
        public void PlayMove(Move move, CaptureEffectsMode mode)
        {
            if (!initialized || eastern || mode == CaptureEffectsMode.Off) return;
            mover = char.ToUpperInvariant(shown[move.from.rank * width + move.from.file]);
            moving = move.to.rank * width + move.to.file;
            moveStart = Position(move.from.file, move.from.rank);
            moveTime = Time.unscaledTime;
            moveDuration = mode == CaptureEffectsMode.Reduced ? .12f : mover == 'N' ? .48f : .39f;
            if (mover == 'K' && Mathf.Abs(move.to.file - move.from.file) == 2)
            {
                bool right = move.to.file > move.from.file;
                castleRook = move.to.rank * width + (right ? 5 : 3);
                rookStart = Position(right ? 7 : 0, move.to.rank);
            }
        }

        private void Travel(int index, Vector3 start, char role, float t)
        {
            if (index < 0 || pieces[index] == null) return;
            var end = Position(index % width, index / width);
            float phase = Mathf.SmoothStep(0,1,t);
            float wave = t >= 1 || moveDuration < .2f ? 0 : Mathf.Sin(phase * Mathf.PI);
            float lift = role == 'N' ? .62f : role == 'Q' ? .07f : .015f;
            Vector3 direction = (end - start).normalized;
            Quaternion facing = SideFacing(shown[index], flipped);
            if (rigs[index] != null && moveDuration >= .2f)
            {
                bool backstep = Vector3.Dot(facing * Vector3.back, direction) < -.5f;
                rigs[index].Stride(backstep ? 1 - t : t);
                float turn = Mathf.SmoothStep(0, 1, Mathf.Min(t, 1-t) / .32f);
                if (direction.sqrMagnitude > .001f)
                    facing = Quaternion.Slerp(facing,
                        Quaternion.LookRotation(backstep ? direction : -direction), turn);
            }
            var actor = pieces[index].transform;
            actor.localPosition = Vector3.Lerp(start,end,phase) + Vector3.up * (.025f + wave * lift);
            actor.localRotation = Quaternion.AngleAxis(wave * (role == 'N' ? 10 : 3),
                Vector3.Cross(Vector3.up, direction)) * facing;
        }

        public void PlayCapture(Move move, CaptureMoment moment, CaptureEffectsMode mode)
        {
            CancelCapture();
            if (!initialized || boardRoot == null || mode == CaptureEffectsMode.Off || eastern != moment.Eastern)
                return;
            bool Inside(Square s) => s.file >= 0 && s.file < width && s.rank >= 0 && s.rank < height;
            if (!Inside(move.from) || !Inside(move.to) || !Inside(moment.DefenderSquare) ||
                ChibiModels.Load(moment.Attacker, eastern) == null || ChibiModels.Load(moment.Defender, eastern) == null)
                return;
            int destination = move.to.rank * width + move.to.file;
            capture = new BoardCaptureAnimation(boardRoot.transform, destination, moment,
                Position(move.from.file, move.from.rank), Position(move.to.file, move.to.rank),
                Position(moment.DefenderSquare.file, moment.DefenderSquare.rank), mode, captureStyles, flipped, eastern ? null : contactMaterial);
            int source = move.from.rank * width + move.from.file;
            int victim = moment.DefenderSquare.rank * width + moment.DefenderSquare.file;
            if (pieces[source] != null) pieces[source].SetActive(false);
            if (pieces[victim] != null) pieces[victim].SetActive(false);
        }

        public void TickCapture(CaptureEffectsMode mode = CaptureEffectsMode.Full)
        {
            if (initialized && !eastern && camera.enabled)
                for (int i = 0; i < rigs.Length; i++)
                    if (i != moving && i != castleRook && rigs[i] != null && pieces[i].activeSelf)
                    {
                        float look = 0;
                        if (selectedSquare >= 0 && selectedSquare != i)
                        {
                            int dx = selectedSquare % width - i % width;
                            int dz = selectedSquare / width - i / width;
                            int sign = char.IsUpper(shown[i]) ? 1 : -1;
                            if (dz * sign >= 0 && dx * dx + dz * dz <= 10)
                                look = Mathf.Clamp(dx * sign * 7, -12, 12);
                        }
                        rigs[i].Rest(mode == CaptureEffectsMode.Full, look, selectedSquare == i);
                    }
            if (moving >= 0)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - moveTime) / moveDuration);
                Travel(moving,moveStart,mover,t);
                Travel(castleRook,rookStart,'R',t);
                if (t >= 1) moving = castleRook = -1;
            }
            if (capture != null && !capture.Tick()) CancelCapture();
        }

        public void CancelCapture()
        {
            if (moving >= 0)
            {
                Travel(moving,moveStart,mover,1);
                Travel(castleRook,rookStart,'R',1);
                moving = castleRook = -1;
            }
            if (capture == null) return;
            int destination = capture.Destination;
            capture.Dispose();
            capture = null;
            if (pieces != null && destination < pieces.Length && pieces[destination] != null)
                pieces[destination].SetActive(true);
        }
        public Rect HitRect(int index) => hitRects[index];
        public void Dispose()
        {
            CancelCapture();
            if (camera != null) camera.targetTexture = null;
            if (portraitCamera != null) portraitCamera.targetTexture = null;
            if (portrait != null) { portrait.Release(); Object.Destroy(portrait); }
            if (target != null) { target.Release(); Object.Destroy(target); }
            if (root != null) Object.Destroy(root);
            foreach (var material in ownedMaterials) Object.Destroy(material);
        }
    }
}
