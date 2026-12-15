using System;
using System.Collections.Generic;
using UnityEngine;

namespace Yahtzee.Core
{
    /// <summary>
    /// Shared throw-trajectory pool (≈5–8 clips per die count). Face multisets map onto
    /// these clips via <see cref="DiceThrowPresets"/>; faces are remapped with BakeLandedFaces.
    /// </summary>
    [CreateAssetMenu(fileName = "DiceThrowPresetBank", menuName = "Yahtzee/Dice Throw Preset Bank")]
    public sealed class DiceThrowPresetBank : ScriptableObject
    {
        public const string ResourceName = "DiceThrowPresetBank";
        public const int VariantsPerKey = 5;
        public const int TracksPerDieCount = 12;

        [SerializeField] private DiceThrowTrack[] tracks = Array.Empty<DiceThrowTrack>();
        [SerializeField] private bool physicsBaked;

        private static DiceThrowPresetBank _current;
        private Dictionary<int, List<DiceThrowTrack>> _byCount;

        /// <summary>True when tracks came from PhysX bake (not the sine/procedural fallback).</summary>
        public bool HasPhysicsClips => physicsBaked;

        public static DiceThrowPresetBank Current
        {
            get
            {
                if (_current != null)
                    return _current;

                _current = Resources.Load<DiceThrowPresetBank>(ResourceName);
                if (_current == null)
                {
                    _current = CreateInstance<DiceThrowPresetBank>();
                    _current.name = ResourceName;
                    _current.EnsureProceduralTracks();
                }
                else
                {
                    _current.EnsureIndex();
                }

                return _current;
            }
        }

        public void ReplaceTracks(DiceThrowTrack[] baked, bool fromPhysics = false)
        {
            tracks = baked ?? Array.Empty<DiceThrowTrack>();
            physicsBaked = fromPhysics;
            _byCount = null;
            _current = this;
            EnsureIndex();
        }

        public static void InvalidateCache()
        {
            _current = null;
        }

        public DiceThrowTrack[] AllTracks => tracks;

        public bool TryPick(int dieCount, int multisetKey, int variant, out DiceThrowTrack track)
        {
            EnsureIndex();
            track = null;
            if (!_byCount.TryGetValue(dieCount, out var list) || list == null || list.Count == 0)
                return false;

            // Spread variants across the pool so the same multiset does not land in the same spot.
            var index = (Hash(multisetKey) + variant * 7 + variant * variant * 3) % list.Count;
            if (index < 0)
                index += list.Count;
            track = list[index];
            return track != null && track.sampleCount > 1;
        }

        public void EnsureProceduralTracks()
        {
            if (tracks != null && tracks.Length > 0)
            {
                EnsureIndex();
                return;
            }

            var list = new List<DiceThrowTrack>(TracksPerDieCount * 5);
            for (var dieCount = 1; dieCount <= 5; dieCount++)
            {
                for (var variant = 0; variant < TracksPerDieCount; variant++)
                    list.Add(DiceThrowTrackGenerator.Build(dieCount, variant));
            }

            tracks = list.ToArray();
            EnsureIndex();
        }

        private void EnsureIndex()
        {
            if (_byCount != null)
                return;

            _byCount = new Dictionary<int, List<DiceThrowTrack>>(5);
            if (tracks == null)
                return;

            for (var i = 0; i < tracks.Length; i++)
            {
                var track = tracks[i];
                if (track == null || track.dieCount < 1 || track.dieCount > 5 || track.sampleCount < 2)
                    continue;
                if (track.positions == null || track.rotations == null)
                    continue;
                if (track.positions.Length < track.dieCount * track.sampleCount)
                    continue;

                if (!_byCount.TryGetValue(track.dieCount, out var list))
                {
                    list = new List<DiceThrowTrack>(TracksPerDieCount);
                    _byCount[track.dieCount] = list;
                }

                list.Add(track);
            }
        }

        private static int Hash(int key)
        {
            unchecked
            {
                var x = (uint)key;
                x ^= x >> 16;
                x *= 0x7feb352du;
                x ^= x >> 15;
                x *= 0x846ca68bu;
                x ^= x >> 16;
                return (int)(x & 0x7fffffff);
            }
        }

        private void OnEnable()
        {
            _byCount = null;
        }
    }

    /// <summary>Legacy alias — prefer <see cref="DiceThrowFromSeed"/>.</summary>
    public static class DiceThrowTrackGenerator
    {
        public static DiceThrowTrack Build(int dieCount, int seed)
        {
            return DiceThrowFromSeed.Build(seed, dieCount);
        }
    }
}
