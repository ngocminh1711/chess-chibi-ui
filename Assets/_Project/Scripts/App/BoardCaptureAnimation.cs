using ChibiRealms.Presentation.Combat;
using UnityEngine;

namespace ChibiRealms.App
{
    // Local presentation of a committed capture. All positions use board-local coordinates.
    internal sealed class BoardCaptureAnimation : System.IDisposable
    {
        private readonly GameObject root, attacker, defender;
        private readonly ChessRig attackerRig, defenderRig;
        private readonly CaptureStyle attackStyle, defendStyle;
        private readonly Vector3 from, to, victim;
        private readonly Quaternion attackerHome, defenderHome;
        private readonly float started, duration;
        private readonly bool reduced;
        private readonly LineRenderer ripple;
        private readonly Material glow;
        private readonly bool chess;
        public int Destination { get; }
        public float CameraWeight { get; private set; }
        public Vector3 CameraTarget { get; private set; }

        public BoardCaptureAnimation(Transform parent, int destination, CaptureMoment moment,
            Vector3 from, Vector3 to, Vector3 victim, CaptureEffectsMode mode, CaptureStyleCatalog catalog, bool flipped)
        {
            Destination = destination;
            this.from = from;
            this.to = to;
            this.victim = victim;
            reduced = mode == CaptureEffectsMode.Reduced;
            chess = !moment.Eastern;
            attackerHome = BoardSceneRenderer.SideFacing(moment.Attacker, flipped);
            defenderHome = BoardSceneRenderer.SideFacing(moment.Defender, flipped);
            attackStyle = Resolve(catalog, moment.Eastern, moment.Attacker, moment.AttackerCosmeticId);
            defendStyle = Resolve(catalog, moment.Eastern, moment.Defender, moment.DefenderCosmeticId);
            duration = reduced ? .2f : chess ? Mathf.Clamp(attackStyle.duration, .95f, 1.35f)
                : Mathf.Clamp(attackStyle.duration * .65f, .35f, .9f);
            started = Time.unscaledTime;
            root = new GameObject("Board capture");
            root.transform.SetParent(parent, false);
            attacker = ChibiModels.Create(moment.Attacker, moment.Eastern, root.transform);
            defender = ChibiModels.Create(moment.Defender, moment.Eastern, root.transform);
            attackerRig = attacker.GetComponent<ChessRig>();
            defenderRig = defender.GetComponent<ChessRig>();
            var shader = chess && !reduced ? Shader.Find("Sprites/Default") : null;
            if (shader != null)
            {
                glow = new Material(shader);
                ripple = new GameObject("Impact").AddComponent<LineRenderer>();
                ripple.transform.SetParent(root.transform,false);
                ripple.transform.localPosition = victim + Vector3.up * .09f;
                ripple.sharedMaterial = glow;
                ripple.useWorldSpace = false;
                ripple.loop = true;
                ripple.positionCount = 32;
                for (int i=0; i<32; i++)
                {
                    float angle = i * Mathf.PI / 16;
                    float radius = attackStyle.burst == BurstPattern.Cross && i%8 == 0 ? 1.45f : 1;
                    ripple.SetPosition(i,new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius);
                }
            }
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
            if (chess && !reduced)
            {
                // Anticipation, approach, contact, then occupy the vacated square.
                float windup = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t/.32f)*Mathf.PI),2);
                travel = Mathf.SmoothStep(0,1,(t-.18f)/.37f);
                float settle = Mathf.SmoothStep(0,1,(t-.72f)/.28f);
                direction = (victim-from).normalized;
                // Stage vertical approaches slightly to one side so large heads do not
                // hide the other actor. Board coordinates stay untouched.
                float flank = Mathf.Abs(direction.z) * (direction.x < 0 ? -1 : 1);
                direction = (direction + Vector3.right * (flank * .55f)).normalized;
                side = Vector3.Cross(Vector3.up,direction);
                float gap = attackStyle.motion switch
                {
                    CaptureMotion.Rush => .56f,
                    CaptureMotion.Arc or CaptureMotion.Spin => .84f,
                    CaptureMotion.Pulse => .76f,
                    _ => .68f
                };
                Vector3 contact = victim - direction * gap;
                position = Vector3.Lerp(Vector3.Lerp(from,contact,travel) - direction * (.16f*windup),to,settle);
                arc = Mathf.Sin(travel*Mathf.PI);
                if (attackStyle.motion == CaptureMotion.Zigzag) position += side * (.31f*arc);
                if (attackStyle.motion == CaptureMotion.Spin) position -= side * (.23f*arc);
                CameraWeight = Mathf.SmoothStep(0,1,(t-.08f)/.44f) * (1-Mathf.SmoothStep(0,1,(t-.70f)/.30f));
                CameraTarget = root.transform.TransformPoint((contact + victim)*.5f + Vector3.up*.51f);
                impact = Mathf.Clamp01((t-.55f)/.40f);
                if (attackerRig != null) attackerRig.Attack(t);
                if (defenderRig != null) defenderRig.Defeat(impact);
            }
            if (ripple != null)
            {
                ripple.enabled = impact > 0 && impact < 1;
                ripple.transform.localScale = Vector3.one * (.12f + impact*.55f);
                ripple.widthMultiplier = .065f * (1-impact);
                ripple.startColor = ripple.endColor = attackStyle.color;
            }
            float spin = 0;
            if (!reduced)
            {
                switch (attackStyle.motion)
                {
                    case CaptureMotion.Rush: arc *= .15f; break;
                    case CaptureMotion.Spin: spin = attackerRig != null ? arc * 36 : travel * 360; break;
                    case CaptureMotion.Zigzag:
                        if (chess) arc *= 2;
                        else position += side * Mathf.Sin(travel * Mathf.PI * 4) * arc * .18f;
                        break;
                    case CaptureMotion.Blink: arc *= .1f; break;
                    case CaptureMotion.Pulse: arc *= .3f; break;
                    case CaptureMotion.Arc: arc *= 1.4f; break;
                }
            }
            else arc = 0;
            attacker.transform.localPosition = position + Vector3.up * (.025f + arc * attackStyle.lift * .55f);
            Quaternion facing = Quaternion.LookRotation(-direction, Vector3.up);
            float faceWeight = reduced ? 0 : Mathf.Sin(travel * Mathf.PI);
            if (chess && !reduced)
                faceWeight = Mathf.SmoothStep(0,1,t/.24f) * (1-Mathf.SmoothStep(0,1,(t-.7f)/.3f));
            attacker.transform.localRotation = Quaternion.Slerp(attackerHome, facing, faceWeight) *
                Quaternion.Euler(0, spin, 0);
            float pulse = !reduced && attackStyle.motion == CaptureMotion.Pulse
                ? Mathf.Sin(impact * Mathf.PI) * .12f : 0;
            float scale = BoardSceneRenderer.PieceScale(!chess);
            attacker.transform.localScale = Vector3.one * (scale * (1 + pulse));

            float recoil = reduced ? 0 : Mathf.Sin(impact * Mathf.PI) * .18f;
            float turn = reduced ? 0 : defenderRig != null ? impact * 22 :
                defendStyle.motion == CaptureMotion.Spin ? impact * 240 : impact * 65;
            float lift = defendStyle.motion == CaptureMotion.Arc ? recoil * 1.8f : recoil;
            Vector3 sway = !reduced && defendStyle.motion == CaptureMotion.Zigzag
                ? side * Mathf.Sin(impact * Mathf.PI * 3) * .08f : Vector3.zero;
            float push = chess && !reduced ? .31f * Mathf.SmoothStep(0,1,impact/.52f) : impact * .14f;
            defender.transform.localPosition = victim + Vector3.up * (.025f + lift) + direction * push + sway;
            var brace = reduced ? defenderHome : Quaternion.Slerp(defenderHome,
                Quaternion.LookRotation(direction),Mathf.SmoothStep(0,1,t/.34f));
            defender.transform.localRotation = brace * Quaternion.Euler(0, turn, reduced ? 0 : impact * 20);
            float vanish = defenderRig != null && !reduced ? Mathf.InverseLerp(.48f, 1, impact) : impact;
            defender.transform.localScale = Vector3.one * (scale * (1 - Mathf.SmoothStep(0, 1, vanish)));
            return true;
        }

        public void Dispose()
        {
            if (root != null) { root.SetActive(false); Object.Destroy(root); }
            if (glow != null) Object.Destroy(glow);
        }
    }
}
