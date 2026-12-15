using System;
using UnityEngine;

namespace ChibiRealms.Presentation.Combat
{
    public enum CaptureMotion { Leap, Rush, Spin, Arc, Pulse, Zigzag, Blink }
    public enum BurstPattern { Ring, Fan, Column, Cross, Spiral }

    [Serializable]
    public sealed class CaptureStyle
    {
        public CaptureMotion motion;
        public BurstPattern burst;
        public Color color = new Color(1f, .72f, .25f);
        [Range(.5f, 1.5f)] public float duration = 1.15f;
        [Range(.1f, 1f)] public float lift = .4f;
        // Optional authored stage with its own Animator, positioned at the stage origin.
        public GameObject cinematicPrefab;
        public GameObject defeatEffectPrefab;
    }

    [CreateAssetMenu(menuName = "Chibi Realms/Capture style catalog")]
    public sealed class CaptureStyleCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string cosmeticId;
            public bool eastern;
            public string pieceCode;
            public CaptureStyle style = new CaptureStyle();
        }

        public Entry[] entries = Array.Empty<Entry>();

        public CaptureStyle Find(bool eastern, char piece, string cosmeticId)
        {
            foreach (var entry in entries)
                if (entry != null && entry.eastern == eastern && entry.pieceCode == char.ToUpperInvariant(piece).ToString()
                    && (entry.cosmeticId ?? "") == (cosmeticId ?? "") && entry.style != null)
                    return entry.style;
            return null;
        }

        public static CaptureStyle Default(bool eastern, char piece)
        {
            char role = char.ToUpperInvariant(piece);
            if (eastern)
            {
                switch (role)
                {
                    case 'K': return Make(CaptureMotion.Pulse, BurstPattern.Ring, 1f, .76f, .25f, .25f);
                    case 'R': return Make(CaptureMotion.Rush, BurstPattern.Fan, 1f, .35f, .16f, .15f);
                    case 'H': return Make(CaptureMotion.Zigzag, BurstPattern.Spiral, .25f, .85f, 1f, .6f);
                    case 'E': return Make(CaptureMotion.Arc, BurstPattern.Column, .28f, .85f, .54f, .7f);
                    case 'A': return Make(CaptureMotion.Spin, BurstPattern.Cross, 1f, .8f, .38f, .3f);
                    case 'C': return Make(CaptureMotion.Blink, BurstPattern.Ring, 1f, .55f, .2f, .2f);
                    default: return Make(CaptureMotion.Leap, BurstPattern.Fan, .4f, .8f, .9f, .35f);
                }
            }
            switch (role)
            {
                case 'K': return Make(CaptureMotion.Pulse, BurstPattern.Ring, 1f, .78f, .28f, .25f);
                case 'Q': return Make(CaptureMotion.Spin, BurstPattern.Spiral, .8f, .38f, 1f, .55f);
                case 'R': return Make(CaptureMotion.Rush, BurstPattern.Cross, 1f, .4f, .2f, .12f);
                case 'B': return Make(CaptureMotion.Arc, BurstPattern.Column, .3f, .85f, 1f, .85f);
                case 'N': return Make(CaptureMotion.Zigzag, BurstPattern.Fan, .3f, 1f, .6f, .75f);
                default: return Make(CaptureMotion.Leap, BurstPattern.Fan, .95f, .85f, .48f, .4f);
            }
        }

        private static CaptureStyle Make(CaptureMotion motion, BurstPattern burst, float r, float g, float b, float lift)
            => new CaptureStyle { motion = motion, burst = burst, color = new Color(r, g, b), lift = lift };
    }
}
