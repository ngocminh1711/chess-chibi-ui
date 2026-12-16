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
        private readonly char role;
        private readonly LineRenderer ripple;
        private readonly Material glow;
        private readonly bool chess, spell, queen;
        private readonly LineRenderer trail, core, leftCharge, rightCharge;
        private readonly Transform leftHand, rightHand;
        public int Destination { get; }

        public BoardCaptureAnimation(Transform parent, int destination, CaptureMoment moment,
            Vector3 from, Vector3 to, Vector3 victim, CaptureEffectsMode mode, CaptureStyleCatalog catalog, bool flipped,
            Material shadow = null)
        {
            Destination = destination;
            this.from = from;
            this.to = to;
            this.victim = victim;
            reduced = mode == CaptureEffectsMode.Reduced;
            chess = !moment.Eastern;
            role = char.ToUpperInvariant(moment.Attacker);
            queen = role == 'Q';
            spell = chess && (queen || role == 'B');
            attackerHome = BoardSceneRenderer.SideFacing(moment.Attacker, flipped);
            defenderHome = BoardSceneRenderer.SideFacing(moment.Defender, flipped);
            attackStyle = Resolve(catalog, moment.Eastern, moment.Attacker, moment.AttackerCosmeticId);
            defendStyle = Resolve(catalog, moment.Eastern, moment.Defender, moment.DefenderCosmeticId);
            duration = reduced ? .2f : spell ? 1.60f + .035f * Vector3.Distance(from, to) : chess ? Mathf.Clamp(attackStyle.duration, 1.30f, 1.45f)
                : Mathf.Clamp(attackStyle.duration * .65f, .35f, .9f);
            started = Time.unscaledTime;
            root = new GameObject("Board capture");
            root.transform.SetParent(parent, false);
            attacker = ChibiModels.Create(moment.Attacker, moment.Eastern, root.transform);
            defender = ChibiModels.Create(moment.Defender, moment.Eastern, root.transform);
            BoardSceneRenderer.Ground(attacker, shadow);
            BoardSceneRenderer.Ground(defender, shadow);
            attackerRig = attacker.GetComponent<ChessRig>();
            defenderRig = defender.GetComponent<ChessRig>();
            var shader = chess && !reduced ? Shader.Find("Sprites/Default") : null;
            if (shader != null)
            {
                glow = new Material(shader);
                if (spell)
                {
                    if (queen && attackerRig != null)
                    {
                        foreach (var joint in attackerRig.GetComponentsInChildren<Transform>(true))
                        {
                            if (joint.name == "GripL") leftHand = joint;
                            if (joint.name == "GripR") rightHand = joint;
                        }
                        if (leftHand != null && rightHand != null)
                        {
                            leftCharge = Ribbon("Left palm", 10, attackStyle.color, .085f);
                            rightCharge = Ribbon("Right palm", 10, attackStyle.color, .085f);
                        }
                    }
                    trail = Ribbon("Spell trail", 18, attackStyle.color, .18f);
                    core = Ribbon("Spell core", 18, Color.white, .075f);
                }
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
            if (spell) return TickSpell(t);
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
                float launch = role == 'R' ? .31f : role == 'N' ? .15f : .22f;
                travel = Mathf.SmoothStep(0, 1, (t - launch) / (.55f - launch));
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
                if (role == 'R') position -= direction * (.12f * windup);
                if (attackStyle.motion == CaptureMotion.Zigzag) position += side * (.31f*arc);
                if (attackStyle.motion == CaptureMotion.Spin) position -= side * (.23f*arc);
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

        private LineRenderer Ribbon(string label, int count, Color tint, float width)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(root.transform, false);
            line.useWorldSpace = false;
            line.sharedMaterial = glow;
            line.positionCount = count;
            line.startColor = new Color(tint.r, tint.g, tint.b, 0);
            line.endColor = tint;
            line.startWidth = 0;
            line.endWidth = width;
            line.numCapVertices = 4;
            return line;
        }

        private void Charge(LineRenderer line, Transform hand, Vector3 origin, float phase)
        {
            line.enabled = phase < 1;
            if (!line.enabled) return;
            Vector3 start = root.transform.InverseTransformPoint(hand.position);
            float strength = Mathf.SmoothStep(0, 1, phase * 3) * (1 - Mathf.SmoothStep(0, 1, (phase - .8f) * 5));
            line.widthMultiplier = strength;
            for (int i = 0; i < line.positionCount; i++)
            {
                float u = i / (line.positionCount - 1f);
                line.SetPosition(i, Vector3.Lerp(start, origin, u) +
                    Vector3.up * (.12f * Mathf.Sin(u * Mathf.PI)));
            }
        }

        private bool TickSpell(float t)
        {
            const float release = .32f, hit = .54f, gone = .72f, depart = .74f;
            float impact = Mathf.InverseLerp(hit, gone, t);
            float step = Mathf.InverseLerp(depart, 1, t);
            float travel = Mathf.SmoothStep(0, 1, step);
            Vector3 aim = (victim - from).normalized;
            float size = BoardSceneRenderer.PieceScale(false);
            defender.SetActive(t < gone);
            defender.transform.localScale = Vector3.one * (size * (1 - Mathf.SmoothStep(0, 1, (impact - .32f) / .68f)));
            defender.transform.localPosition = victim + Vector3.up * .025f;
            attacker.transform.localScale = Vector3.one * size;
            attacker.transform.localPosition = Vector3.Lerp(from, to, travel) + Vector3.up * .025f;
            if (reduced)
            {
                attacker.transform.localRotation = attackerHome;
                defender.transform.localRotation = defenderHome;
                return true;
            }

            float facing = Mathf.SmoothStep(0, 1, t / .18f) * (1 - Mathf.SmoothStep(0, 1, (step - .6f) / .4f));
            attacker.transform.localRotation = Quaternion.Slerp(attackerHome, Quaternion.LookRotation(-aim), facing);
            defender.transform.localRotation = Quaternion.Slerp(defenderHome, Quaternion.LookRotation(aim),
                Mathf.SmoothStep(0, 1, t / .32f)) * Quaternion.Euler(-impact * 24, impact * 16, 0);
            defender.transform.localPosition += aim * (.23f * Mathf.SmoothStep(0, 1, impact * 2))
                + Vector3.up * (.12f * Mathf.Sin(impact * Mathf.PI));
            if (attackerRig != null)
            {
                if (t < depart) attackerRig.Attack(t < release ? .55f * t / release :
                    .55f + .45f * Mathf.InverseLerp(release, depart, t));
                else attackerRig.Stride(step);
            }
            if (defenderRig != null)
            {
                if (t < hit) defenderRig.Rest(true);
                else if (t < gone) defenderRig.Defeat(impact);
            }
            if (trail == null) return true;
            float flight = Mathf.InverseLerp(release, hit, t);
            trail.enabled = core.enabled = t < hit;
            Vector3 origin = from + aim * .38f + Vector3.up * .84f;
            if (leftCharge != null)
            {
                Charge(leftCharge, leftHand, origin, t / release);
                Charge(rightCharge, rightHand, origin, t / release);
            }
            Vector3 end = victim + Vector3.up * .57f;
            Vector3 side = Vector3.Cross(Vector3.up, aim);
            for (int i = 0; i < trail.positionCount && t < hit; i++)
            {
                float u = i / (trail.positionCount - 1f);
                float progress = Mathf.Max(0, flight - (1 - u) * (queen ? .36f : 1));
                float arc = Mathf.Sin(progress * Mathf.PI);
                Vector3 point = Vector3.Lerp(origin, end, progress) + Vector3.up * (arc * (queen ? .54f : .09f));
                if (queen) point += side * (.19f * arc * Mathf.Sin(progress * Mathf.PI * 2));
                // Coil the wind-up around the casting hand, then unfurl into the shot.
                float angle = u * Mathf.PI * 2 + t * 22;
                point += (side * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle))
                    * (.18f * Mathf.SmoothStep(0, 1, t / release) * (1 - Mathf.Min(1, flight * 4)));
                trail.SetPosition(i, point);
                core.SetPosition(i, point);
            }
            ripple.enabled = impact > 0 && impact < 1;
            ripple.startColor = ripple.endColor = Color.Lerp(Color.white, attackStyle.color, impact * 2);
            ripple.widthMultiplier = .095f * (1 - impact);
            ripple.transform.localScale = Vector3.one * (.15f + .65f * Mathf.Sqrt(impact));
            ripple.transform.localPosition = victim + Vector3.up * (queen ? .12f : .12f + impact * 1.1f);
            return true;
        }

        public void Dispose()
        {
            if (root != null) { root.SetActive(false); Object.Destroy(root); }
            if (glow != null) Object.Destroy(glow);
        }
    }
}
