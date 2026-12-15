using System;
using System.Collections.Generic;
using UnityEngine;

namespace Yahtzee.Core
{
    /// <summary>
    /// Pre-picked throw RNG seeds: 5 per face multiset (order ignored).
    /// Runtime cycles them within a match; each new match starts at a random offset.
    /// </summary>
    [CreateAssetMenu(fileName = "DiceThrowSeedBank", menuName = "Yahtzee/Dice Throw Seed Bank")]
    public sealed class DiceThrowSeedBank : ScriptableObject
    {
        public const string ResourceName = "DiceThrowSeedBank";
        public const int SeedsPerKey = 5;

        [Serializable]
        public struct Entry
        {
            public int multisetKey;
            public int dieCount;
            public int[] seeds;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        private static DiceThrowSeedBank _current;
        private Dictionary<int, int[]> _map;

        public static DiceThrowSeedBank Current
        {
            get
            {
                if (_current != null)
                {
                    _current.EnsureIndex();
                    if (_current._map != null && _current._map.Count > 0)
                        return _current;
                }

                _current = Resources.Load<DiceThrowSeedBank>(ResourceName);
                if (_current == null)
                {
                    _current = CreateInstance<DiceThrowSeedBank>();
                    _current.name = ResourceName;
                }

                _current.EnsureIndex();
                if (_current._map == null || _current._map.Count == 0)
                    _current.ReplaceEntries(BuildBaselineEntries());

                return _current;
            }
        }

        /// <summary>All face multisets (order ignored) × 5 deterministic seeds.</summary>
        public static Entry[] BuildBaselineEntries()
        {
            var list = new List<Entry>(512);
            var faces = new int[5];
            for (var dieCount = 1; dieCount <= 5; dieCount++)
            {
                var combos = EnumerateMultisets(dieCount);
                for (var c = 0; c < combos.Count; c++)
                {
                    var combo = combos[c];
                    for (var i = 0; i < dieCount; i++)
                        faces[i] = combo[i];
                    var key = DiceThrowPresets.KeyFromSortedFaces(faces, dieCount);
                    var seeds = new int[SeedsPerKey];
                    for (var slot = 0; slot < SeedsPerKey; slot++)
                        seeds[slot] = DiceThrowFromSeed.MakeSeed(key, slot, dieCount);
                    list.Add(new Entry
                    {
                        multisetKey = key,
                        dieCount = dieCount,
                        seeds = seeds
                    });
                }
            }

            return list.ToArray();
        }

        private static List<int[]> EnumerateMultisets(int dieCount)
        {
            var list = new List<int[]>(64);
            var current = new int[dieCount];
            void Recurse(int index, int minFace)
            {
                if (index == dieCount)
                {
                    var copy = new int[dieCount];
                    Array.Copy(current, copy, dieCount);
                    list.Add(copy);
                    return;
                }

                for (var face = minFace; face <= 6; face++)
                {
                    current[index] = face;
                    Recurse(index + 1, face);
                }
            }

            Recurse(0, 1);
            return list;
        }

        public static void InvalidateCache()
        {
            _current = null;
        }

        public int EntryCount => entries != null ? entries.Length : 0;

        public Entry[] ExportEntries()
        {
            if (entries == null || entries.Length == 0)
                return Array.Empty<Entry>();
            return (Entry[])entries.Clone();
        }

        public void ReplaceEntries(Entry[] next)
        {
            entries = next ?? Array.Empty<Entry>();
            _map = null;
            _current = this;
            EnsureIndex();
        }

        public bool TryGetSeed(int multisetKey, int variant, out int seed)
        {
            EnsureIndex();
            seed = 0;
            if (_map == null || !_map.TryGetValue(multisetKey, out var list) || list == null || list.Length == 0)
                return false;

            var index = variant % list.Length;
            if (index < 0)
                index += list.Length;
            seed = list[index];
            return seed != 0;
        }

        private void EnsureIndex()
        {
            if (_map != null)
                return;

            _map = new Dictionary<int, int[]>(entries != null ? entries.Length : 0);
            if (entries == null)
                return;

            for (var i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                if (entry.seeds == null || entry.seeds.Length == 0 || entry.multisetKey == 0)
                    continue;
                _map[entry.multisetKey] = entry.seeds;
            }
        }

        private void OnEnable()
        {
            _map = null;
        }
    }
}
