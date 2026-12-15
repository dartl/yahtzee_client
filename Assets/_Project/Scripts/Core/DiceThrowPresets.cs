using System;
using System.Collections.Generic;
using UnityEngine;

namespace Yahtzee.Core
{
    /// <summary>
    /// Multiset key + per-match variant cycling for throw presets.
    /// Order of faces does not matter: 5,4,3,5,6 ≡ 4,5,3,5,6.
    /// </summary>
    public static class DiceThrowPresets
    {
        private static readonly Dictionary<int, int> Counters = new Dictionary<int, int>(64);
        private static readonly int[] SortScratch = new int[5];
        private static int _matchStartVariant;

        public static void ResetMatchCounters()
        {
            Counters.Clear();
            // New match starts on a different slot of the 5-seed cycle.
            _matchStartVariant = UnityEngine.Random.Range(0, VariantsPerKey);
        }

        /// <summary>
        /// Builds a key from the face values of dice that will be thrown (null slots skipped).
        /// Order is ignored (multiset).
        /// </summary>
        public static int BuildMultisetKey(int[] finalValues, bool[] heldMask, out int thrownCount)
        {
            thrownCount = 0;
            if (finalValues == null)
                return 0;

            var count = Mathf.Min(finalValues.Length, 5);
            for (var i = 0; i < count; i++)
            {
                if (heldMask != null && i < heldMask.Length && heldMask[i])
                    continue;
                if (finalValues[i] < 1 || finalValues[i] > 6)
                    continue;
                SortScratch[thrownCount++] = finalValues[i];
            }

            if (thrownCount == 0)
                return 0;

            Array.Sort(SortScratch, 0, thrownCount);
            return KeyFromSortedFaces(SortScratch, thrownCount);
        }

        /// <summary>Multiset key from already-sorted face values (length = dieCount).</summary>
        public static int KeyFromSortedFaces(int[] sortedFaces, int dieCount)
        {
            if (sortedFaces == null || dieCount < 1)
                return 0;

            var key = dieCount;
            for (var i = 0; i < dieCount; i++)
                key = key * 7 + sortedFaces[i];
            return key;
        }

        public const int VariantsPerKey = DiceThrowSeedBank.SeedsPerKey;

        public static int NextVariant(int multisetKey)
        {
            if (multisetKey == 0)
                return 0;

            Counters.TryGetValue(multisetKey, out var used);
            Counters[multisetKey] = used + 1;
            return (used + _matchStartVariant) % VariantsPerKey;
        }

        /// <summary>
        /// Resolves throw RNG seed for this face multiset (order ignored) + per-match cycle slot.
        /// Prefers pre-baked seeds from <see cref="DiceThrowSeedBank"/>; falls back to MakeSeed.
        /// </summary>
        public static int ResolveSeed(int[] finalValues, bool[] heldMask, out int thrownCount, out int variant)
        {
            var key = BuildMultisetKey(finalValues, heldMask, out thrownCount);
            variant = 0;
            if (thrownCount < 1 || key == 0)
                return 0;

            variant = NextVariant(key);
            if (DiceThrowSeedBank.Current.TryGetSeed(key, variant, out var baked) && baked != 0)
                return baked;

            return DiceThrowFromSeed.MakeSeed(key, variant, thrownCount);
        }

        /// <summary>
        /// Builds a throw clip from seed (no bank lookup). Same inputs → same animation.
        /// </summary>
        public static bool TryGetTrackForThrow(
            int[] finalValues,
            bool[] heldMask,
            out DiceThrowTrack track,
            out int thrownCount)
        {
            track = null;
            var seed = ResolveSeed(finalValues, heldMask, out thrownCount, out _);
            if (thrownCount < 1 || seed == 0)
                return false;

            track = DiceThrowFromSeed.Build(seed, thrownCount);
            return track != null && track.sampleCount > 1;
        }

        /// <summary>Play helper: build clip for an explicit seed (tests / tooling).</summary>
        public static DiceThrowTrack BuildTrackForSeed(int seed, int dieCount)
        {
            return DiceThrowFromSeed.Build(seed, dieCount);
        }

        /// <summary>
        /// Remap track channel rotations so each thrown die ends flat on finalValues[slot].
        /// Uses a single right-multiply delta so the whole tumble stays continuous — no end snap.
        /// Channel order matches thrown slot order (skipping held).
        /// </summary>
        public static void BakeFacesOntoThrownChannels(
            DiceThrowTrack track,
            int[] finalValues,
            bool[] heldMask)
        {
            if (track == null || finalValues == null || track.sampleCount < 1)
                return;

            var channel = 0;
            var last = track.sampleCount - 1;
            for (var slot = 0; slot < finalValues.Length && channel < track.dieCount; slot++)
            {
                if (heldMask != null && slot < heldMask.Length && heldMask[slot])
                    continue;

                var desired = finalValues[slot];
                if (desired < 1 || desired > 6)
                {
                    channel++;
                    continue;
                }

                var landedRot = track.GetRotation(channel, last);
                var yaw = ExtractYawDegrees(landedRot);
                var desiredEnd = FlatFaceRotation(desired, yaw);
                // Constant delta: lastRot * delta == desiredEnd (flat on the wanted face).
                var delta = Quaternion.Inverse(landedRot) * desiredEnd;

                for (var sample = 0; sample < track.sampleCount; sample++)
                {
                    var rot = track.GetRotation(channel, sample) * delta;
                    var pos = track.GetPosition(channel, sample);
                    track.SetPose(channel, sample, pos, rot);
                }

                channel++;
            }
        }

        public static Quaternion FlatFaceRotation(int face, float yawDegrees)
        {
            face = Mathf.Clamp(face, 1, 6);
            var align = Quaternion.FromToRotation(DiceRoller.FaceNormal(face), Vector3.up);
            return Quaternion.AngleAxis(yawDegrees, Vector3.up) * align;
        }

        public static float ExtractYawDegrees(Quaternion rotation)
        {
            var forward = rotation * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = rotation * Vector3.right;
                forward.y = 0f;
            }

            if (forward.sqrMagnitude < 0.0001f)
                return 0f;

            forward.Normalize();
            return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }
    }
}
