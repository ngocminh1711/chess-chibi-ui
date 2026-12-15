using System.Collections.Generic;
using UnityEngine;

namespace ChibiRealms.Presentation.Combat
{
    // Local, disposable presentation. It never mutates a board or waits for gameplay.
    public sealed class CaptureCinematic : System.IDisposable
    {
        private const int StageLayer = 29;
        private const float ReducedDuration = .20f;
        private GameObject stage, attacker, defender, authoredScene, defeatEffect;
        private Camera camera;
        private RenderTexture texture;
        private readonly List<Material> materials = new List<Material>();
        private readonly List<GameObject> sparks = new List<GameObject>();
        private float started, duration;
        private bool full, active;
        private CaptureStyle attackStyle, defendStyle;
        private CaptureStyleCatalog catalog;
        private Material sparkMaterial;
        public bool IsPlaying => active;
        public bool IsFull => full;

        private static void SetLayer(GameObject go)
        {
            go.layer = StageLayer;
            foreach (Transform child in go.transform) SetLayer(child.gameObject);
        }
        private Material MaterialFor(Color color, Texture image = null)
        {
            var material = new Material(Shader.Find("Standard")) { color = color };
            if (image != null) material.mainTexture = image;
            materials.Add(material);
            return material;
        }
        private GameObject Shape(PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(stage.transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(go.GetComponent<Collider>());
            SetLayer(go);
            return go;
        }
        private void BuildStage(bool eastern)
        {
            stage = new GameObject("Capture stage");
            stage.transform.position = new Vector3(400, 0, 400);
            SetLayer(stage);
            var cameraObject = new GameObject("Capture camera");
            cameraObject.transform.SetParent(stage.transform, false);
            SetLayer(cameraObject);
            camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 1.35f;
            camera.aspect = 408f / 214f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = eastern ? new Color(.12f,.24f,.22f) : new Color(.14f,.17f,.29f);
            camera.cullingMask = 1 << StageLayer;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 30;
            camera.transform.localPosition = new Vector3(0, 2.4f, -6);
            camera.transform.LookAt(stage.transform.position + new Vector3(0,.88f,0));
            texture = new RenderTexture(612, 321, 24, RenderTextureFormat.ARGB32) { name = "Capture cinematic" };
            texture.Create();
            camera.targetTexture = texture;
            camera.enabled = false;

            var lightObject = new GameObject("Capture light");
            lightObject.transform.SetParent(stage.transform, false);
            SetLayer(lightObject);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f,.90f,.75f);
            light.intensity = 1.35f;
            light.cullingMask = 1 << StageLayer;
            lightObject.transform.rotation = Quaternion.Euler(45,-30,0);
            var trim = MaterialFor(new Color(.86f,.58f,.21f));
            var floor = MaterialFor(Color.white, Resources.Load<Texture2D>("Art/board-" + (eastern ? "xiangqi" : "chess")));
            Shape(PrimitiveType.Cube, new Vector3(0,-.13f,0), new Vector3(5.6f,.15f,3.3f), trim);
            Shape(PrimitiveType.Cube, new Vector3(0,-.045f,0), new Vector3(5.45f,.07f,3.15f), floor);
            sparkMaterial = MaterialFor(Color.white);
            for (int i=0;i<12;i++)
            {
                var spark = Shape(PrimitiveType.Cube, Vector3.zero, Vector3.one, sparkMaterial);
                sparks.Add(spark);
                spark.SetActive(false);
            }
        }

        public void Play(CaptureMoment moment, CaptureEffectsMode mode)
        {
            Stop();
            if (mode == CaptureEffectsMode.Off) return;
            full = mode == CaptureEffectsMode.Full;
            if (catalog == null) catalog = Resources.Load<CaptureStyleCatalog>("Combat/CaptureStyles");
            attackStyle = Resolve(moment.Eastern, moment.Attacker, moment.AttackerCosmeticId);
            defendStyle = Resolve(moment.Eastern, moment.Defender, moment.DefenderCosmeticId);
            if (full)
            {
                var a = ChibiModels.Load(moment.Attacker, moment.Eastern);
                var d = ChibiModels.Load(moment.Defender, moment.Eastern);
                if (a == null || d == null) full = false;
                else
                {
                    // Rebuild only when the board theme changes.
                    if (stage != null && stageEastern != moment.Eastern) DestroyStage();
                    if (stage == null) { BuildStage(moment.Eastern); stageEastern = moment.Eastern; }
                    stage.SetActive(true);
                    camera.enabled = true;
                    if (attackStyle.cinematicPrefab != null)
                    {
                        authoredScene = Object.Instantiate(attackStyle.cinematicPrefab, stage.transform);
                        SetLayer(authoredScene);
                    }
                    else
                    {
                        attacker = ChibiModels.Create(moment.Attacker, moment.Eastern, stage.transform);
                        defender = ChibiModels.Create(moment.Defender, moment.Eastern, stage.transform);
                        SetLayer(attacker);
                        SetLayer(defender);
                    }
                    if (authoredScene == null && defendStyle.defeatEffectPrefab != null)
                    {
                        defeatEffect = Object.Instantiate(defendStyle.defeatEffectPrefab, stage.transform);
                        SetLayer(defeatEffect);
                        defeatEffect.SetActive(false);
                    }
                }
            }
            duration = full ? Mathf.Clamp(attackStyle.duration, .5f, 1.5f) : ReducedDuration;
            started = Time.unscaledTime;
            active = true;
            Tick();
        }
        private bool stageEastern;

        private CaptureStyle Resolve(bool eastern, char piece, string cosmeticId)
        {
            return (catalog != null ? catalog.Find(eastern, piece, cosmeticId) ??
                catalog.Find(eastern, piece, null) : null) ?? CaptureStyleCatalog.Default(eastern, piece);
        }

        public void Tick()
        {
            if (!active) return;
            float t = Mathf.Clamp01((Time.unscaledTime - started) / duration);
            if (t >= 1) { Stop(); return; }
            if (!full) return;
            if (authoredScene != null) return;
            float first = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t-.12f)/.40f));
            float second = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t-.48f)/.40f));
            float finish = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t-.72f)/.26f));
            float reach = Mathf.Max(first, second);
            float hop = (first*.7f + second) * attackStyle.lift;
            float bob = Mathf.Sin(t * Mathf.PI * 4) * .035f * (1-t);
            float lateral = 0, twist = 0;
            switch (attackStyle.motion)
            {
                case CaptureMotion.Rush: hop *= .12f; twist = -18 * reach; break;
                case CaptureMotion.Spin: twist = 360 * Mathf.SmoothStep(0, 1, t); break;
                case CaptureMotion.Arc: hop *= 1.5f; twist = 22 * reach; break;
                case CaptureMotion.Zigzag: lateral = Mathf.Sin(t * Mathf.PI * 8) * reach * .32f; break;
                case CaptureMotion.Blink: hop *= .2f; reach = finish > 0 ? 1 : 0; break;
                case CaptureMotion.Pulse: hop *= .3f; twist = 8 * reach; break;
            }
            attacker.transform.localPosition = new Vector3(
                -1.35f + reach*1.07f + finish*.35f, hop + Mathf.Abs(bob), lateral);
            attacker.transform.localRotation = Quaternion.Euler(0,-30 + twist, -20*hop + 8*finish);
            attacker.transform.localScale = Vector3.one * 1.55f;
            defender.transform.localPosition = new Vector3(
                1.35f - reach*1.07f + finish*.48f, first*.08f + finish*.16f, 0);
            float recoil = first * 12 - finish * 20;
            float vanish = finish;
            switch (defendStyle.motion)
            {
                case CaptureMotion.Spin: recoil += finish * 180; break;
                case CaptureMotion.Rush: recoil -= finish * 35; break;
                case CaptureMotion.Arc:
                    defender.transform.localPosition += Vector3.up * finish * .35f; break;
                case CaptureMotion.Zigzag:
                    defender.transform.localPosition += Vector3.forward * Mathf.Sin(finish * Mathf.PI * 3) * .2f; break;
                case CaptureMotion.Blink: vanish = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .8f) / .12f)); break;
                case CaptureMotion.Pulse: recoil *= .5f; break;
            }
            defender.transform.localRotation = Quaternion.Euler(0,30, recoil);
            defender.transform.localScale = Vector3.one * (1.55f * (1-vanish*.82f));
            camera.orthographicSize = 1.35f - reach*.06f;
            if (defeatEffect != null)
            {
                if (!defeatEffect.activeSelf && finish > 0)
                {
                    defeatEffect.transform.localPosition = defender.transform.localPosition + Vector3.up * .7f;
                    defeatEffect.SetActive(true);
                }
            }
            float burst = t < .49f ? Mathf.Clamp01((t-.31f)/.18f) : Mathf.Clamp01((t-.67f)/.32f);
            sparkMaterial.color = t > .72f ? defendStyle.color : attackStyle.color;
            for (int i=0;i<sparks.Count;i++)
            {
                var spark = sparks[i];
                bool visible = burst > 0 && burst < 1;
                if (spark.activeSelf != visible) spark.SetActive(visible);
                if (!visible) continue;
                float angle = i * Mathf.PI * 2 / sparks.Count;
                float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                switch (t > .72f ? defendStyle.burst : attackStyle.burst)
                {
                    case BurstPattern.Fan: y *= .55f; x = Mathf.Abs(x); break;
                    case BurstPattern.Column: x *= .22f; break;
                    case BurstPattern.Cross: x = Mathf.Round(x * 2) * .5f; y = Mathf.Round(y * 2) * .5f; break;
                    case BurstPattern.Spiral:
                        x = Mathf.Cos(angle + burst * 4); y = Mathf.Sin(angle + burst * 4); break;
                }
                spark.transform.localPosition = new Vector3(
                    x*burst*.82f, .95f + y*burst*.67f, -.32f);
                spark.transform.localRotation = Quaternion.Euler(0,0, i*30 + 45);
                spark.transform.localScale = Vector3.one * (.12f * (1-burst));
            }
        }

        public void Draw(Rect rect)
        {
            if (!active) return;
            if (full && texture != null) GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill);
            else GUI.Box(new Rect(rect.x + rect.width * .3f, rect.y, rect.width * .4f, 32), "Capture");
        }
        public void Stop()
        {
            active = false;
            foreach (var spark in sparks) if (spark != null) spark.SetActive(false);
            if (attacker != null) { attacker.SetActive(false); Object.Destroy(attacker); attacker = null; }
            if (defender != null) { defender.SetActive(false); Object.Destroy(defender); defender = null; }
            if (authoredScene != null) { authoredScene.SetActive(false); Object.Destroy(authoredScene); authoredScene = null; }
            if (defeatEffect != null) { defeatEffect.SetActive(false); Object.Destroy(defeatEffect); defeatEffect = null; }
            if (camera != null) camera.enabled = false;
            if (stage != null) stage.SetActive(false);
        }
        private void DestroyStage()
        {
            if (camera != null) camera.targetTexture = null;
            if (texture != null) { texture.Release(); Object.Destroy(texture); texture = null; }
            if (stage != null) Object.Destroy(stage);
            stage = null;
            camera = null;
            sparks.Clear();
            foreach (var material in materials) Object.Destroy(material);
            materials.Clear();
        }
        public void Dispose() { Stop(); DestroyStage(); }
    }
}
