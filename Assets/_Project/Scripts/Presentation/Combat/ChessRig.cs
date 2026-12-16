using UnityEngine;

namespace ChibiRealms.Presentation.Combat
{
    // Sample the original bone curves at board time. No retargeting or root motion.
    public sealed class ChessRig : MonoBehaviour
    {
        private GameObject model;
        private AnimationClip idle, stride, attack, defeat;
        private float idleOffset, idleSpeed, nextIdle;
        private bool resting;
        private Transform head, chest;
        private float gaze, ready, lastSample;

        internal void Bind(GameObject instance)
        {
            model = instance;
            var animation = instance.GetComponent<Animation>();
            if (animation == null) return;
            foreach (var joint in instance.GetComponentsInChildren<Transform>(true))
            {
                if (joint.name == "Head") head = joint;
                if (joint.name == "Chest") chest = joint;
            }
            animation.playAutomatically = false;
            animation.Stop();
            animation.enabled = false;
            foreach (AnimationState state in animation)
            {
                var clip = state.clip;
                if (clip == null) continue;
                switch (clip.name.Substring(clip.name.LastIndexOf('|') + 1))
                {
                    case "Idle": idle = clip; break;
                    case "Stride": stride = clip; break;
                    case "Attack": attack = clip; break;
                    case "Defeat": defeat = clip; break;
                }
            }
            int seed = GetInstanceID() & 0xffff;
            idleOffset = Mathf.Repeat(seed * .618034f, 1);
            idleSpeed = Mathf.Lerp(.91f, 1.09f, Mathf.Repeat(seed * .414214f, 1));
        }

        public void Rest(bool animate, float look = 0, bool selected = false)
        {
            if (idle == null) return;
            if (!animate)
            {
                if (!resting) idle.SampleAnimation(model, 0);
                gaze = ready = 0;
                resting = true;
                return;
            }
            float now = Time.unscaledTime;
            if (!resting && now < nextIdle) return;
            resting = false;
            float elapsed = Mathf.Clamp(now - lastSample, 0, .07f);
            lastSample = now;
            nextIdle = now + (selected || look != 0 ? 0 : 1f / 30 - .001f);
            float blend = 1 - Mathf.Exp(-10 * elapsed);
            gaze = Mathf.Lerp(gaze, look, blend);
            ready = Mathf.Lerp(ready, selected ? 1 : 0, blend);
            idle.SampleAnimation(model, Mathf.Repeat(now * idleSpeed + idleOffset * idle.length, idle.length));
            // Layer attention over the freshly sampled pose, never over the prior frame.
            if (chest != null) chest.Rotate(transform.right, -4f * ready, Space.World);
            if (head != null) head.Rotate(Vector3.up, gaze, Space.World);
        }

        private void Sample(AnimationClip clip, float phase)
        {
            if (clip == null) return;
            resting = false;
            nextIdle = 0;
            // Resume breathing at the neutral pose when a stride finishes.
            if (idle != null && idle.length > 0)
                idleOffset = Mathf.Repeat(-Time.unscaledTime * idleSpeed / idle.length, 1);
            clip.SampleAnimation(model, Mathf.Clamp01(phase) * clip.length);
        }

        public void Stride(float phase) => Sample(stride, phase);
        public void Attack(float phase) => Sample(attack, phase);
        public void Defeat(float phase) => Sample(defeat, phase);
    }
}
