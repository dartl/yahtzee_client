using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Yahtzee.Core;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Builds DiceThrowSeedBank: 5 seeds per face multiset (order ignored).
    /// Fast baseline: Yahtzee / Generate Dice Throw Seed Bank
    /// Optional light PhysX filter (Play Mode): Yahtzee / Refine Dice Throw Seeds (PhysX)
    /// Runtime already re-rolls overlapping landings — this baker must never hard-lock Unity.
    /// </summary>
    public static class DiceThrowSeedBaker
    {
        private const string AssetPath = "Assets/_Project/Resources/DiceThrowSeedBank.asset";
        private const string DicePrefabPath = "Assets/Prefabs/TestDice.prefab";
        private const float Step = 0.02f;
        private const float MaxSeconds = 0.7f;
        private const float DieScale = DicePhysicsController.DiceWorldScale;
        private const int MaxAttemptsPerSlot = 3;
        private const int AutoAbortAfterSlots = 40;
        private const int SaveEveryEntries = 25;

        private static bool _running;
        private static List<DiceThrowSeedBank.Entry> _work;
        private static int _entryIndex;
        private static int _slotIndex;
        private static int _tryIndex;
        private static int _minDie;
        private static int _maxDie;
        private static int _kept;
        private static int _replaced;
        private static int _failed;
        private static int _attempts;
        private static int _scannedSlots;
        private static GameObject _dicePrefab;
        private static ProceduralDiceTray _tray;
        private static Vector3 _trayMin;
        private static Vector3 _trayMax;
        private static float _feltY;
        private static float _depth;
        private static float _width;
        private static SimulationMode _previousMode;
        private static bool _modeChanged;
        private static bool _slotNeedsReplace;
        private static double _nextTickAt;
        private static PhysicsMaterial _feltMaterial;
        private static PhysicsMaterial _dieMaterial;

        [MenuItem("Yahtzee/Generate Dice Throw Seed Bank")]
        public static void GenerateBaseline()
        {
            StopRefineInternal(save: false, cancelled: true);
            var entries = BuildBaselineEntries();
            SaveBank(entries, refresh: true);
            Debug.Log(
                "DiceThrowSeedBank generated: "
                + entries.Count
                + " multisets × "
                + DiceThrowSeedBank.SeedsPerKey
                + " seeds → "
                + AssetPath);
        }

        [MenuItem("Yahtzee/Refine Dice Throw Seeds (PhysX)")]
        public static void RefinePhysX()
        {
            StartRefine(5, 5);
        }

        [MenuItem("Yahtzee/Refine Dice Throw Seeds — all die counts (PhysX)")]
        public static void RefinePhysXAll()
        {
            StartRefine(1, 5);
        }

        [MenuItem("Yahtzee/Stop Dice Throw Seed Refine")]
        public static void StopRefine()
        {
            if (!_running)
            {
                Debug.Log("DiceThrowSeedBaker: nothing running.");
                return;
            }

            StopRefineInternal(save: true, cancelled: true);
        }

        public static string RefineFromPlayMode(int minDieCount = 5, int maxDieCount = 5)
        {
            return StartRefine(minDieCount, maxDieCount);
        }

        private static string StartRefine(int minDieCount, int maxDieCount)
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning(
                    "Enter Play Mode on the gameplay scene, then run Refine Dice Throw Seeds (PhysX).");
                return "not-playing";
            }

            if (_running)
                return "already-running";

            _tray = Object.FindAnyObjectByType<ProceduralDiceTray>(FindObjectsInactive.Exclude)
                    ?? Object.FindAnyObjectByType<ProceduralDiceTray>(FindObjectsInactive.Include);
            if (_tray == null || !_tray.TryGetPitArea(out _trayMin, out _trayMax))
                return "no-tray";

            _dicePrefab = LoadDicePrefab();
            if (_dicePrefab == null)
                return "no-prefab";

            EnsureSharedMaterials();
            ApplyFeltMaterial(_tray);

            var bank = AssetDatabase.LoadAssetAtPath<DiceThrowSeedBank>(AssetPath);
            _work = bank != null && bank.EntryCount > 0
                ? CloneEntries(bank)
                : BuildBaselineEntries();

            _feltY = _tray.FeltSurfaceY;
            _depth = Mathf.Max(0.2f, _trayMax.z - _trayMin.z);
            _width = Mathf.Max(0.2f, _trayMax.x - _trayMin.x);
            _minDie = minDieCount;
            _maxDie = maxDieCount;
            _entryIndex = 0;
            _slotIndex = 0;
            _tryIndex = 0;
            _kept = 0;
            _replaced = 0;
            _failed = 0;
            _attempts = 0;
            _scannedSlots = 0;
            _slotNeedsReplace = false;
            _previousMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            _modeChanged = true;
            _nextTickAt = EditorApplication.timeSinceStartup;
            _running = true;
            EditorApplication.update += TickRefine;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            Debug.Log(
                "DiceThrowSeedBaker refine started (dieCount "
                + minDieCount + ".." + maxDieCount
                + "). Auto-aborts if validation never accepts a seed. Stop: Yahtzee/Stop Dice Throw Seed Refine.");
            return "started";
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
                StopRefineInternal(save: true, cancelled: true);
        }

        private static void TickRefine()
        {
            if (!_running)
                return;

            if (!Application.isPlaying || _work == null || _tray == null || _dicePrefab == null)
            {
                StopRefineInternal(save: true, cancelled: true);
                return;
            }

            // Throttle: one PhysX validate per editor tick, with a tiny pause so the editor breathes.
            if (EditorApplication.timeSinceStartup < _nextTickAt)
                return;
            _nextTickAt = EditorApplication.timeSinceStartup + 0.02;

            try
            {
                AdvanceOneSim();
            }
            catch (System.Exception ex)
            {
                Debug.LogError("DiceThrowSeedBaker aborted on exception: " + ex.Message);
                StopRefineInternal(save: true, cancelled: true);
            }
        }

        private static void AdvanceOneSim()
        {
            while (_entryIndex < _work.Count)
            {
                var entry = _work[_entryIndex];
                var dieCount = Mathf.Clamp(entry.dieCount, 1, 5);
                if (dieCount < _minDie || dieCount > _maxDie)
                {
                    _entryIndex++;
                    _slotIndex = 0;
                    _tryIndex = 0;
                    _slotNeedsReplace = false;
                    continue;
                }

                if (entry.seeds == null || entry.seeds.Length != DiceThrowSeedBank.SeedsPerKey)
                {
                    entry.seeds = new int[DiceThrowSeedBank.SeedsPerKey];
                    _work[_entryIndex] = entry;
                }

                if (_slotIndex >= DiceThrowSeedBank.SeedsPerKey)
                {
                    _entryIndex++;
                    _slotIndex = 0;
                    _tryIndex = 0;
                    _slotNeedsReplace = false;
                    if (_entryIndex > 0 && _entryIndex % SaveEveryEntries == 0)
                    {
                        SaveBank(_work.ToArray(), refresh: false);
                        Debug.Log(
                            "DiceThrowSeedBaker progress entries=" + _entryIndex + "/" + _work.Count
                            + " kept=" + _kept + " replaced=" + _replaced + " failed=" + _failed);
                        EditorUtility.UnloadUnusedAssetsImmediate();
                    }

                    continue;
                }

                // Validation is mismatched with live tray → abort early instead of thrashing PhysX.
                if (_scannedSlots >= AutoAbortAfterSlots && _kept == 0 && _replaced == 0)
                {
                    Debug.LogWarning(
                        "DiceThrowSeedBaker: every seed failed validation ("
                        + _failed + " failed / " + _scannedSlots
                        + " scanned). Aborting refine — runtime overlap reject already covers stacks.");
                    StopRefineInternal(save: true, cancelled: true);
                    return;
                }

                var seeds = entry.seeds;
                if (!_slotNeedsReplace)
                {
                    _scannedSlots++;
                    var current = seeds[_slotIndex];
                    if (current != 0
                        && TryValidateSeed(current, dieCount))
                    {
                        _kept++;
                        _slotIndex++;
                        _tryIndex = 0;
                        return;
                    }

                    _slotNeedsReplace = true;
                    _tryIndex = 0;
                }

                if (_tryIndex >= MaxAttemptsPerSlot)
                {
                    if (seeds[_slotIndex] == 0)
                        seeds[_slotIndex] = DiceThrowFromSeed.MakeSeed(entry.multisetKey, _slotIndex, dieCount);
                    entry.seeds = seeds;
                    _work[_entryIndex] = entry;
                    _failed++;
                    _slotIndex++;
                    _tryIndex = 0;
                    _slotNeedsReplace = false;
                    return;
                }

                _attempts++;
                var seed = DiceThrowFromSeed.MakeSeed(entry.multisetKey, _slotIndex, dieCount)
                           ^ ((_tryIndex + 1) * unchecked((int)0x9E3779B9));
                if (seed == 0)
                    seed = 1 + _tryIndex + _slotIndex * 19 + dieCount * 97;

                _tryIndex++;
                if (!TryValidateSeed(seed, dieCount))
                    return;

                seeds[_slotIndex] = seed;
                entry.seeds = seeds;
                _work[_entryIndex] = entry;
                _replaced++;
                _slotIndex++;
                _tryIndex = 0;
                _slotNeedsReplace = false;
                return;
            }

            StopRefineInternal(save: true, cancelled: false);
        }

        private static void StopRefineInternal(bool save, bool cancelled)
        {
            if (_running)
            {
                EditorApplication.update -= TickRefine;
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                _running = false;
            }

            if (_modeChanged)
            {
                Physics.simulationMode = _previousMode;
                _modeChanged = false;
            }

            if (save && _work != null)
                SaveBank(_work.ToArray(), refresh: true);

            if (_work != null)
            {
                Debug.Log(
                    "DiceThrowSeedBaker refine "
                    + (cancelled ? "stopped" : "done")
                    + ": entries=" + _entryIndex + "/" + (_work.Count)
                    + " scannedSlots=" + _scannedSlots
                    + " kept=" + _kept
                    + " replaced=" + _replaced
                    + " failed=" + _failed
                    + " attempts=" + _attempts);
            }

            _work = null;
            _dicePrefab = null;
            _tray = null;
        }

        private static List<DiceThrowSeedBank.Entry> BuildBaselineEntries()
        {
            return new List<DiceThrowSeedBank.Entry>(DiceThrowSeedBank.BuildBaselineEntries());
        }

        private static List<DiceThrowSeedBank.Entry> CloneEntries(DiceThrowSeedBank bank)
        {
            var source = bank != null ? bank.ExportEntries() : null;
            if (source == null || source.Length == 0)
                return BuildBaselineEntries();

            var list = new List<DiceThrowSeedBank.Entry>(source.Length);
            for (var i = 0; i < source.Length; i++)
            {
                var entry = source[i];
                var seeds = entry.seeds;
                var copy = seeds != null ? (int[])seeds.Clone() : new int[DiceThrowSeedBank.SeedsPerKey];
                list.Add(new DiceThrowSeedBank.Entry
                {
                    multisetKey = entry.multisetKey,
                    dieCount = entry.dieCount,
                    seeds = copy
                });
            }

            return list;
        }

        private static bool TryValidateSeed(int seed, int dieCount)
        {
            var dies = new GameObject[dieCount];
            var restY = _feltY + DieScale * 0.5f;
            var midX = (_trayMin.x + _trayMax.x) * 0.5f;
            var southClear = Mathf.Max(DieScale * 0.65f, _depth * 0.06f);
            var releaseY = _feltY + Mathf.Clamp(_depth * 0.70f, 0.58f, 0.95f);
            var releaseZ = _trayMin.z + southClear;
            UnityEngine.Random.InitState(seed);

            try
            {
                var spacing = DieScale * 1.55f;
                for (var i = 0; i < dieCount; i++)
                {
                    var lateral = (i - (dieCount - 1) * 0.5f) * spacing;
                    lateral = Mathf.Clamp(lateral, -_width * 0.28f, _width * 0.28f);
                    var start = new Vector3(midX + lateral, releaseY, releaseZ);

                    var die = Object.Instantiate(_dicePrefab, start, UnityEngine.Random.rotation);
                    die.hideFlags = HideFlags.HideAndDontSave;
                    die.transform.localScale = Vector3.one * DieScale;
                    DisableRenderers(die);

                    var body = die.GetComponent<Rigidbody>();
                    if (body == null)
                    {
                        CleanupImmediate(dies);
                        return false;
                    }

                    body.isKinematic = false;
                    body.useGravity = true;
                    body.mass = 1f;
                    body.linearDamping = 0.08f;
                    body.angularDamping = 0.12f;
                    body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                    var col = die.GetComponent<Collider>();
                    if (col != null)
                        col.sharedMaterial = _dieMaterial;

                    var aimZ = _trayMin.z + southClear;
                    var target = new Vector3(
                        midX + UnityEngine.Random.Range(-0.10f, 0.10f),
                        _feltY,
                        aimZ + UnityEngine.Random.Range(0f, _depth * 0.04f));
                    DiceRoller.ThrowLikeHand(
                        body,
                        target,
                        UnityEngine.Random.Range(1.7f, 2.7f),
                        UnityEngine.Random.Range(9.5f, 14.5f));

                    dies[i] = die;
                }

                Physics.SyncTransforms();
                var maxSteps = Mathf.Clamp(Mathf.CeilToInt(MaxSeconds / Step), 16, 40);
                var lastPos = new Vector3[dieCount];
                var lastRot = new Quaternion[dieCount];
                var calm = 0;
                var pad = DieScale * 0.55f;

                for (var stepIndex = 0; stepIndex < maxSteps; stepIndex++)
                {
                    Physics.Simulate(Step);
                    var resting = true;
                    for (var i = 0; i < dieCount; i++)
                    {
                        var body = dies[i] != null ? dies[i].GetComponent<Rigidbody>() : null;
                        if (body == null)
                            continue;
                        DiceRoller.TryClampInsideTray(body, _tray, pad);
                        lastPos[i] = body.position;
                        lastRot[i] = body.rotation;
                        if (!DiceRoller.IsSettled(body, 0.12f, 0.28f))
                            resting = false;
                        if (body.position.y > restY + DieScale * 0.35f)
                            resting = false;
                    }

                    if (resting)
                    {
                        calm++;
                        if (calm >= 3)
                            break;
                    }
                    else
                        calm = 0;
                }

                var ok = IsGoodLanding(lastPos, lastRot, dieCount, restY);
                CleanupImmediate(dies);
                return ok;
            }
            catch
            {
                CleanupImmediate(dies);
                throw;
            }
        }

        private static bool IsGoodLanding(
            Vector3[] positions,
            Quaternion[] rotations,
            int dieCount,
            float restY)
        {
            // Baker uses a slightly softer bar than runtime — only reject clear stacks / escapes.
            var minSep = DieScale * 0.95f;
            var pad = DieScale * 0.35f;
            for (var i = 0; i < dieCount; i++)
            {
                var p = positions[i];
                if (p.y > restY + DieScale * 0.22f || p.y < restY - DieScale * 0.45f)
                    return false;
                if (p.x < _trayMin.x + pad || p.x > _trayMax.x - pad
                    || p.z < _trayMin.z + pad || p.z > _trayMax.z - pad)
                    return false;
                if (UpAlignment(rotations[i]) < 0.92f)
                    return false;
                for (var j = i + 1; j < dieCount; j++)
                {
                    var a = p;
                    var b = positions[j];
                    a.y = 0f;
                    b.y = 0f;
                    if (Vector3.Distance(a, b) < minSep)
                        return false;
                    if (Mathf.Abs(positions[i].y - positions[j].y) > DieScale * 0.25f
                        && Vector3.Distance(a, b) < DieScale * 1.15f)
                        return false;
                }
            }

            return true;
        }

        private static float UpAlignment(Quaternion rotation)
        {
            var best = -1f;
            for (var value = 1; value <= 6; value++)
            {
                var dot = Vector3.Dot(rotation * DiceRoller.FaceNormal(value), Vector3.up);
                if (dot > best)
                    best = dot;
            }

            return best;
        }

        private static void SaveBank(DiceThrowSeedBank.Entry[] entries, bool refresh)
        {
            var bank = AssetDatabase.LoadAssetAtPath<DiceThrowSeedBank>(AssetPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<DiceThrowSeedBank>();
                var folder = "Assets/_Project/Resources";
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    if (!AssetDatabase.IsValidFolder("Assets/_Project"))
                        AssetDatabase.CreateFolder("Assets", "_Project");
                    AssetDatabase.CreateFolder("Assets/_Project", "Resources");
                }

                AssetDatabase.CreateAsset(bank, AssetPath);
            }

            DiceThrowSeedBank.InvalidateCache();
            bank.ReplaceEntries(entries);
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            if (refresh)
                AssetDatabase.Refresh();
        }

        private static void SaveBank(List<DiceThrowSeedBank.Entry> entries, bool refresh)
        {
            SaveBank(entries.ToArray(), refresh);
        }

        private static GameObject LoadDicePrefab()
        {
            var controller = Object.FindAnyObjectByType<DicePhysicsController>(FindObjectsInactive.Include);
            if (controller != null)
            {
                var so = new SerializedObject(controller);
                var prefabProp = so.FindProperty("dicePrefab");
                if (prefabProp != null && prefabProp.objectReferenceValue is GameObject fromController)
                    return fromController;
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(DicePrefabPath);
        }

        private static void EnsureSharedMaterials()
        {
            if (_feltMaterial == null)
            {
                _feltMaterial = new PhysicsMaterial("SeedBakeFeltShared")
                {
                    bounciness = 0.12f,
                    dynamicFriction = 0.58f,
                    staticFriction = 0.65f,
                    bounceCombine = PhysicsMaterialCombine.Minimum,
                    frictionCombine = PhysicsMaterialCombine.Maximum
                };
            }

            if (_dieMaterial == null)
            {
                _dieMaterial = new PhysicsMaterial("SeedBakeDieShared")
                {
                    bounciness = 0.1f,
                    dynamicFriction = 0.38f,
                    staticFriction = 0.42f,
                    bounceCombine = PhysicsMaterialCombine.Average,
                    frictionCombine = PhysicsMaterialCombine.Average
                };
            }
        }

        private static void ApplyFeltMaterial(ProceduralDiceTray tray)
        {
            var colliders = tray.GetComponentsInChildren<Collider>(true);
            for (var i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                    colliders[i].sharedMaterial = _feltMaterial;
            }
        }

        private static void DisableRenderers(GameObject die)
        {
            var renderers = die.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].enabled = false;
            }
        }

        private static void CleanupImmediate(GameObject[] dies)
        {
            if (dies == null)
                return;
            for (var i = 0; i < dies.Length; i++)
            {
                if (dies[i] == null)
                    continue;
                Object.DestroyImmediate(dies[i]);
                dies[i] = null;
            }
        }
    }
}
