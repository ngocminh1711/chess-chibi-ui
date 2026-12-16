using ChibiRealms.Presentation.Combat;
using UnityEngine;

namespace ChibiRealms.App
{
    // Local presentation of a committed capture. All positions use board-local coordinates.
    internal sealed class BoardCaptureAnimation : System.IDisposable
    {
        private readonly GameObject root, attacker, defender;
        private readonly CaptureStyle attackStyle, defendStyle;
        private readonly Vector3 from, to, victim;
        private readonly float started, duration;
        private readonly bool reduced;
        public int Destination { get; }

        public BoardCaptureAnimation(Transform parent, int destination, CaptureMoment moment,
            Vector3 from, Vector3 to, Vector3 victim, CaptureEffectsMode mode, CaptureStyleCatalog catalog)
        {
            Destination = destination;
            this.from = from;
            this.to = to;
            this.victim = victim;
            reduced = mode == CaptureEffectsMode.Reduced;
            attackStyle = Resolve(catalog, moment.Eastern, moment.Attacker, moment.AttackerCosmeticId);
            defendStyle = Resolve(catalog, moment.Eastern, moment.Defender, moment.DefenderCosmeticId);
            duration = reduced ? .2f : Mathf.Clamp(attackStyle.duration * .65f, .35f, .9f);
            started = Time.unscaledTime;
            root = new GameObject("Board capture");
            root.transform.SetParent(parent, false);
            attacker = ChibiModels.Create(moment.Attacker, moment.Eastern, root.transform);
            defender = ChibiModels.Create(moment.Defender, moment.Eastern, root.transform);
            BoardSceneRenderer.SetLayer(root);
            Tick();
        }

        private static CaptureStyle Resolve(CaptureStyleCatalog catalog, bool eastern, char piece, string id)
            => (catalog != null ? catalog.Find(eastern, piece, id) ?? catalog.Find(eastern, piece, null) : null)
                ?? CaptureStyleCatalog.Default(eastern, piece);

        public bool Tick()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - started) / duration);
            if (t >= 1 || attacker == null || defender == null) return false;
            float travel = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .68f));
            float impact = Mathf.Clamp01((t - .62f) / .38f);
            float arc = Mathf.Sin(travel * Mathf.PI);
            Vector3 direction = (to - from).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            Vector3 position = Vector3.Lerp(from, to, travel);
            float spin = 0;
            if (!reduced)
            {
                switch (attackStyle.motion)
                {
                    case CaptureMotion.Rush: arc *= .15f; break;
                    case CaptureMotion.Spin: spin = travel * 360; break;
                    case CaptureMotion.Zigzag: position += side * Mathf.Sin(travel * Mathf.PI * 4) * arc * .18f; break;
                    case CaptureMotion.Blink: arc *= .1f; break;
                    case CaptureMotion.Pulse: arc *= .3f; break;
                    case CaptureMotion.Arc: arc *= 1.4f; break;
                }
            }
            else arc = 0;
            attacker.transform.localPosition = position + Vector3.up * (.025f + arc * attackStyle.lift * .55f);
            Quaternion facing = Quaternion.LookRotation(-direction, Vector3.up);
            float faceWeight = reduced ? 0 : Mathf.Sin(travel * Mathf.PI);
            attacker.transform.localRotation = Quaternion.Slerp(Quaternion.identity, facing, faceWeight) *
                Quaternion.Euler(0, spin, 0);
            float pulse = !reduced && attackStyle.motion == CaptureMotion.Pulse
                ? Mathf.Sin(impact * Mathf.PI) * .12f : 0;
            attacker.transform.localScale = Vector3.one * (.74f * (1 + pulse));

            float recoil = reduced ? 0 : Mathf.Sin(impact * Mathf.PI) * .18f;
            float turn = reduced ? 0 : defendStyle.motion == CaptureMotion.Spin ? impact * 240 : impact * 65;
            float lift = defendStyle.motion == CaptureMotion.Arc ? recoil * 1.8f : recoil;
            Vector3 sway = !reduced && defendStyle.motion == CaptureMotion.Zigzag
                ? side * Mathf.Sin(impact * Mathf.PI * 3) * .08f : Vector3.zero;
            defender.transform.localPosition = victim + Vector3.up * (.025f + lift) + direction * (impact * .14f) + sway;
            defender.transform.localRotation = Quaternion.Euler(0, turn, reduced ? 0 : impact * 20);
            defender.transform.localScale = Vector3.one * (.74f * (1 - Mathf.SmoothStep(0, 1, impact)));
            return true;
        }

        public void Dispose()
        {
            if (root != null) { root.SetActive(false); Object.Destroy(root); }
        }
    }
}
