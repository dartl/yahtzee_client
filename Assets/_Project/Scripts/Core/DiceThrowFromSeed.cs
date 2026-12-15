using System;
using UnityEngine;

namespace Yahtzee.Core
{
    /// <summary>
    /// Deterministic throw animation from a seed.
    /// Same seed + dieCount → identical clip. Different seed → different throw.
    /// No bank storage: the seed <i>is</i> the variant id.
    /// </summary>
    public static class DiceThrowFromSeed
    {
        private const float Step = 0.02f;
        private const float RestY = 0.095625f; // DiceWorldScale * 0.5
        private const float DieSize = 0.19125f;
        private const float TrayHalfW = 0.40f;
        private const float TrayHalfD = 0.32f;
        private const float MinSeparation = DieSize * 1.25f;

        /// <summary>
        /// Builds a tray-local throw clip (felt at y=0). Runtime offsets it onto the live tray.
        /// </summary>
        public static DiceThrowTrack Build(int seed, int dieCount)
        {
            dieCount = Mathf.Clamp(dieCount, 1, 5);
            var rng = new System.Random(seed);

            var duration = Rand(rng, 0.92f, 1.08f);
            var samples = Mathf.Max(28, Mathf.RoundToInt(duration / Step));
            var track = DiceThrowTrack.Allocate(dieCount, samples, Step);
            var landings = BuildLandings(dieCount, rng);

            for (var die = 0; die < dieCount; die++)
            {
                var end = landings[die];
                end.y = RestY;

                // Hand dump from above the near rim into the pit.
                var start = new Vector3(
                    end.x * Rand(rng, 0.15f, 0.4f) + Rand(rng, -0.12f, 0.12f),
                    RestY + Rand(rng, 1.2f, 1.7f),
                    -TrayHalfD * Rand(rng, 0.4f, 0.9f) + Rand(rng, -0.05f, 0.05f));

                var face = 1 + rng.Next(0, 6);
                var endRot = DiceThrowPresets.FlatFaceRotation(face, Rand(rng, 0f, 360f));
                var spinAxis = new Vector3(Rand(rng, -1f, 1f), Rand(rng, -0.45f, 0.45f), Rand(rng, -1f, 1f));
                if (spinAxis.sqrMagnitude < 0.0001f)
                    spinAxis = Vector3.right;
                spinAxis.Normalize();
                var turns = Rand(rng, 2.0f, 3.6f);
                var startRot = endRot * Quaternion.AngleAxis(-turns * 360f, spinAxis);

                // First contact + tiny felt settle (critically damped — not a trampoline).
                var hitT = Rand(rng, 0.40f, 0.52f);
                var settleAmp = Rand(rng, 0.02f, 0.055f);

                for (var sample = 0; sample < samples; sample++)
                {
                    var t = sample / (float)(samples - 1);
                    var pos = SamplePosition(start, end, t, hitT, settleAmp);
                    var rot = SampleRotation(startRot, endRot, t, hitT);
                    track.SetPose(die, sample, pos, rot);
                }

                for (var sample = samples - 4; sample < samples; sample++)
                {
                    if (sample < 0)
                        continue;
                    track.SetPose(die, sample, end, endRot);
                }
            }

            return track;
        }

        /// <summary>Stable seed from throw identity (faces multiset + variant + die count).</summary>
        public static int MakeSeed(int multisetKey, int variant, int dieCount)
        {
            unchecked
            {
                var x = (uint)multisetKey;
                x ^= (uint)(variant * 0x9E3779B9);
                x ^= (uint)(dieCount * 0x85EBCA6B);
                x ^= x >> 16;
                x *= 0x7feb352du;
                x ^= x >> 15;
                x *= 0x846ca68bu;
                x ^= x >> 16;
                return (int)(x & 0x7fffffff);
            }
        }

        private static Vector3 SamplePosition(Vector3 start, Vector3 end, float t, float hitT, float settleAmp)
        {
            float horiz;
            if (t <= hitT)
            {
                var u = t / hitT;
                horiz = Mathf.SmoothStep(0f, 0.78f, u * u);
            }
            else
            {
                horiz = Mathf.SmoothStep(0.78f, 1f, (t - hitT) / Mathf.Max(0.001f, 1f - hitT));
            }

            var pos = Vector3.Lerp(start, end, horiz);
            if (t <= hitT)
            {
                var u = t / hitT;
                // Gravity-like dive into the box.
                pos.y = Mathf.Lerp(start.y, RestY, u * u * u);
            }
            else
            {
                var u = (t - hitT) / Mathf.Max(0.001f, 1f - hitT);
                // Soft felt settle — decays fast, no oscillating trampoline.
                pos.y = RestY + settleAmp * (1f - u) * (1f - u) * (1f - u);
            }

            pos.y = Mathf.Max(RestY, pos.y);
            return pos;
        }

        private static Quaternion SampleRotation(Quaternion startRot, Quaternion endRot, float t, float hitT)
        {
            if (t <= hitT)
            {
                var u = t / hitT;
                return Quaternion.Slerp(startRot, endRot, u * 0.18f);
            }

            var from = Quaternion.Slerp(startRot, endRot, 0.18f);
            var u2 = (t - hitT) / Mathf.Max(0.001f, 1f - hitT);
            return Quaternion.Slerp(from, endRot, Mathf.SmoothStep(0f, 1f, u2 * u2));
        }

        private static Vector3[] BuildLandings(int dieCount, System.Random rng)
        {
            var landings = new Vector3[dieCount];
            var pad = DieSize * 0.7f;
            for (var die = 0; die < dieCount; die++)
            {
                landings[die] = new Vector3(
                    Rand(rng, -TrayHalfW + pad, TrayHalfW - pad),
                    RestY,
                    Rand(rng, -TrayHalfD * 0.55f, TrayHalfD * 0.4f));
            }

            for (var pass = 0; pass < 14; pass++)
            {
                for (var i = 0; i < dieCount; i++)
                {
                    for (var j = i + 1; j < dieCount; j++)
                    {
                        var delta = landings[j] - landings[i];
                        delta.y = 0f;
                        var dist = delta.magnitude;
                        if (dist >= MinSeparation)
                            continue;
                        if (dist < 0.0001f)
                            delta = new Vector3(Rand(rng, -1f, 1f), 0f, Rand(rng, -1f, 1f)).normalized;
                        else
                            delta /= dist;
                        var push = (MinSeparation - dist) * 0.6f;
                        landings[i] -= delta * push;
                        landings[j] += delta * push;
                    }

                    landings[i].x = Mathf.Clamp(landings[i].x, -TrayHalfW + pad, TrayHalfW - pad);
                    landings[i].z = Mathf.Clamp(landings[i].z, -TrayHalfD + pad, TrayHalfD - pad);
                    landings[i].y = RestY;
                }
            }

            return landings;
        }

        private static float Rand(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }
    }
}
