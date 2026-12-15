using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Yahtzee.Core;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Bakes real Physics.Simulate hand-tosses into DiceThrowPresetBank.
    /// Run from an open gameplay scene (ProceduralDiceTray present).
    /// Menu: Yahtzee / Bake Dice Throw Presets
    /// Best results: enter Play Mode first, then run the menu (or call BakeFromPlayMode).
    /// </summary>
    public static class DiceThrowPresetBaker
    {
        private const string AssetPath = "Assets/_Project/Resources/DiceThrowPresetBank.asset";
        private const string DicePrefabPath = "Assets/Prefabs/TestDice.prefab";
        private const float Step = 0.02f;
        private const float MaxSeconds = 1.4f;
        private const float DieScale = DicePhysicsController.DiceWorldScale;

        [MenuItem("Yahtzee/Bake Dice Throw Presets")]
        public static void Bake()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning(
                    "DiceThrowPresetBaker: enter Play Mode on the gameplay scene, then run "
                    + "'Yahtzee / Bake Dice Throw Presets' again for real PhysX clips.");
            }

            var list = RecordAllTracks(out var accepted, out var attempts);
            if (list == null || list.Count == 0)
            {
                Debug.LogError("DiceThrowPresetBaker: no tracks recorded.");
                return;
            }

            var physicsOk = accepted >= Mathf.CeilToInt(list.Count * 0.75f);
            SaveBank(list.ToArray(), physicsOk);
            var bytes = EstimateBytes(list);
            Debug.Log(
                "DiceThrowPresetBank baked: "
                + list.Count
                + " tracks ("
                + accepted
                + " phys / "
                + attempts
                + " attempts, physicsEnabled="
                + physicsOk
                + ", ~"
                + (bytes / (1024f * 1024f)).ToString("0.00")
                + " MB) → "
                + AssetPath
                + (Application.isPlaying ? " [Play Mode]" : " [Edit Mode]"));
        }

        /// <summary>Callable from MCP / play-mode tools.</summary>
        public static string BakeFromPlayMode()
        {
            if (!Application.isPlaying)
                return "not-playing";

            var list = RecordAllTracks(out var accepted, out var attempts);
            if (list == null || list.Count == 0)
                return "empty";

            var physicsOk = accepted >= Mathf.CeilToInt(list.Count * 0.75f);
            SaveBank(list.ToArray(), physicsOk);
            return "ok tracks=" + list.Count + " phys=" + accepted + "/" + attempts + " enabled=" + physicsOk;
        }

        private static List<DiceThrowTrack> RecordAllTracks(out int accepted, out int attempts)
        {
            accepted = 0;
            attempts = 0;

            var tray = Object.FindAnyObjectByType<ProceduralDiceTray>(FindObjectsInactive.Exclude);
            if (tray == null)
                tray = Object.FindAnyObjectByType<ProceduralDiceTray>(FindObjectsInactive.Include);
            if (tray == null || !tray.TryGetInnerArea(out var trayMin, out var trayMax))
            {
                Debug.LogError("DiceThrowPresetBaker: ProceduralDiceTray with inner area required.");
                return null;
            }

            var dicePrefab = LoadDicePrefab();
            if (dicePrefab == null)
            {
                Debug.LogError("DiceThrowPresetBaker: dice prefab not found.");
                return null;
            }

            var feltY = tray.FeltSurfaceY;
            var originX = (trayMin.x + trayMax.x) * 0.5f;
            var originZ = (trayMin.z + trayMax.z) * 0.5f;
            var depth = Mathf.Max(0.2f, trayMax.z - trayMin.z);
            var width = Mathf.Max(0.2f, trayMax.x - trayMin.x);

            EnsureTrayMaterial(tray);
            var previousMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;

            var list = new List<DiceThrowTrack>(DiceThrowPresetBank.TracksPerDieCount * 5);
            try
            {
                for (var dieCount = 1; dieCount <= 5; dieCount++)
                {
                    var got = 0;
                    var guard = 0;
                    while (got < DiceThrowPresetBank.TracksPerDieCount && guard < DiceThrowPresetBank.TracksPerDieCount * 16)
                    {
                        guard++;
                        attempts++;
                        if (!TryRecordTrack(
                                dicePrefab, tray, trayMin, trayMax, feltY, originX, originZ, depth, width,
                                dieCount, got + dieCount * 17 + guard * 3, out var track))
                            continue;

                        list.Add(track);
                        got++;
                        accepted++;
                        if (!Application.isPlaying)
                        {
                            EditorUtility.DisplayProgressBar(
                                "Baking dice throw presets",
                                "dieCount " + dieCount + " / " + got,
                                (dieCount - 1 + got / (float)DiceThrowPresetBank.TracksPerDieCount) / 5f);
                        }
                    }

                    while (got < DiceThrowPresetBank.TracksPerDieCount)
                    {
                        attempts++;
                        if (TryRecordTrack(
                                dicePrefab, tray, trayMin, trayMax, feltY, originX, originZ, depth, width,
                                dieCount, 2000 + got * 97 + dieCount * 11, out var track))
                        {
                            list.Add(track);
                            accepted++;
                        }
                        else
                        {
                            list.Add(DiceThrowTrackGenerator.Build(dieCount, got + 50));
                        }

                        got++;
                    }
                }
            }
            finally
            {
                Physics.simulationMode = previousMode;
                if (!Application.isPlaying)
                    EditorUtility.ClearProgressBar();
            }

            return list;
        }

        private static void SaveBank(DiceThrowTrack[] tracks, bool fromPhysics)
        {
            var bank = AssetDatabase.LoadAssetAtPath<DiceThrowPresetBank>(AssetPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<DiceThrowPresetBank>();
                var folder = "Assets/_Project/Resources";
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    if (!AssetDatabase.IsValidFolder("Assets/_Project"))
                        AssetDatabase.CreateFolder("Assets", "_Project");
                    AssetDatabase.CreateFolder("Assets/_Project", "Resources");
                }

                AssetDatabase.CreateAsset(bank, AssetPath);
            }

            DiceThrowPresetBank.InvalidateCache();
            bank.ReplaceTracks(tracks, fromPhysics);
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static int EstimateBytes(List<DiceThrowTrack> list)
        {
            var bytes = 0;
            for (var i = 0; i < list.Count; i++)
            {
                var track = list[i];
                if (track?.positions == null || track.rotations == null)
                    continue;
                bytes += track.positions.Length * (12 + 16);
            }

            return bytes;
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

        private static bool TryRecordTrack(
            GameObject dicePrefab,
            ProceduralDiceTray tray,
            Vector3 trayMin,
            Vector3 trayMax,
            float feltY,
            float originX,
            float originZ,
            float depth,
            float width,
            int dieCount,
            int seed,
            out DiceThrowTrack track)
        {
            track = null;
            var rng = new System.Random(seed * 7919 + dieCount * 104729);
            var bodies = new Rigidbody[dieCount];
            var dies = new GameObject[dieCount];
            var restY = feltY + DieScale * 0.5f;
            var releaseY = feltY + Mathf.Clamp(depth * 1.25f, 1.15f, 1.75f);

            try
            {
                for (var i = 0; i < dieCount; i++)
                {
                    var lateral = (i - (dieCount - 1) * 0.5f) * (DieScale * 1.2f);
                    lateral += Rand(rng, -0.1f, 0.1f);
                    var start = new Vector3(
                        originX + Mathf.Clamp(lateral, -width * 0.3f, width * 0.3f),
                        releaseY + Rand(rng, -0.1f, 0.15f),
                        originZ - depth * Rand(rng, 0.1f, 0.32f));

                    var die = Object.Instantiate(dicePrefab, start, RandomRotation(rng));
                    die.name = "BakeDie_" + i;
                    die.hideFlags = HideFlags.HideAndDontSave;
                    die.transform.localScale = Vector3.one * DieScale;
                    ProceduralDiceVisual.EnsureOn(die);

                    var body = die.GetComponent<Rigidbody>();
                    if (body == null)
                    {
                        Cleanup(dies);
                        return false;
                    }

                    body.isKinematic = false;
                    body.useGravity = true;
                    body.mass = 1f;
                    body.linearDamping = 0.08f;
                    body.angularDamping = 0.12f;
                    body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                    body.interpolation = RigidbodyInterpolation.None;
                    body.detectCollisions = true;
                    ApplyDieMaterial(die.GetComponent<Collider>());

                    var target = new Vector3(
                        originX + Rand(rng, -width * 0.22f, width * 0.22f),
                        feltY,
                        originZ + Rand(rng, -depth * 0.15f, depth * 0.2f));
                    DiceRoller.ThrowLikeHand(body, target, Rand(rng, 1.9f, 2.7f), Rand(rng, 12f, 17f));

                    dies[i] = die;
                    bodies[i] = body;
                }

                Physics.SyncTransforms();

                var maxSteps = Mathf.Clamp(Mathf.CeilToInt(MaxSeconds / Step), 24, 90);
                var positions = new Vector3[dieCount][];
                var rotations = new Quaternion[dieCount][];
                for (var i = 0; i < dieCount; i++)
                {
                    positions[i] = new Vector3[maxSteps + 1];
                    rotations[i] = new Quaternion[maxSteps + 1];
                    positions[i][0] = bodies[i].position;
                    rotations[i][0] = bodies[i].rotation;
                }

                var count = 1;
                var calm = 0;
                var pad = DieScale * 0.55f;
                for (var stepIndex = 0; stepIndex < maxSteps; stepIndex++)
                {
                    Physics.Simulate(Step);
                    var resting = true;
                    for (var i = 0; i < dieCount; i++)
                    {
                        var body = bodies[i];
                        DiceRoller.TryClampInsideTray(body, tray, pad);
                        positions[i][count] = body.position;
                        rotations[i][count] = body.rotation;
                        if (!DiceRoller.IsSettled(body, 0.1f, 0.22f))
                            resting = false;
                        if (body.position.y > restY + DieScale * 0.3f)
                            resting = false;
                    }

                    count++;
                    if (resting)
                    {
                        calm++;
                        if (calm >= 6)
                            break;
                    }
                    else
                        calm = 0;
                }

                if (!IsAcceptableLanding(positions, rotations, count, dieCount, trayMin, trayMax, restY))
                {
                    Cleanup(dies);
                    return false;
                }

                track = DiceThrowTrack.Allocate(dieCount, count, Step);
                for (var die = 0; die < dieCount; die++)
                {
                    for (var sample = 0; sample < count; sample++)
                    {
                        var p = positions[die][sample];
                        p.x -= originX;
                        p.z -= originZ;
                        p.y -= feltY;
                        track.SetPose(die, sample, p, rotations[die][sample]);
                    }
                }

                Cleanup(dies);
                return true;
            }
            catch
            {
                Cleanup(dies);
                throw;
            }
        }

        private static bool IsAcceptableLanding(
            Vector3[][] positions,
            Quaternion[][] rotations,
            int count,
            int dieCount,
            Vector3 trayMin,
            Vector3 trayMax,
            float restY)
        {
            if (count < 16)
                return false;

            var last = count - 1;
            var minSep = DieScale * 1.02f;
            var pad = DieScale * 0.45f;

            for (var i = 0; i < dieCount; i++)
            {
                var p = positions[i][last];
                if (p.y > restY + DieScale * 0.16f || p.y < restY - DieScale * 0.4f)
                    return false;

                if (p.x < trayMin.x + pad || p.x > trayMax.x - pad
                    || p.z < trayMin.z + pad || p.z > trayMax.z - pad)
                    return false;

                if (UpAlignment(rotations[i][last]) < 0.97f)
                    return false;

                for (var j = i + 1; j < dieCount; j++)
                {
                    var a = p;
                    var b = positions[j][last];
                    a.y = 0f;
                    b.y = 0f;
                    if (Vector3.Distance(a, b) < minSep)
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

        private static void EnsureTrayMaterial(ProceduralDiceTray tray)
        {
            var colliders = tray.GetComponentsInChildren<Collider>(true);
            var felt = new PhysicsMaterial("BakeFelt")
            {
                bounciness = 0.12f,
                dynamicFriction = 0.6f,
                staticFriction = 0.68f,
                bounceCombine = PhysicsMaterialCombine.Minimum,
                frictionCombine = PhysicsMaterialCombine.Maximum
            };
            for (var i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                    colliders[i].sharedMaterial = felt;
            }
        }

        private static void ApplyDieMaterial(Collider collider)
        {
            if (collider == null)
                return;

            collider.sharedMaterial = new PhysicsMaterial("BakeDie")
            {
                bounciness = 0.1f,
                dynamicFriction = 0.4f,
                staticFriction = 0.45f,
                bounceCombine = PhysicsMaterialCombine.Average,
                frictionCombine = PhysicsMaterialCombine.Average
            };
        }

        private static Quaternion RandomRotation(System.Random rng)
        {
            return Quaternion.Euler(Rand(rng, 0f, 360f), Rand(rng, 0f, 360f), Rand(rng, 0f, 360f));
        }

        private static float Rand(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private static void Cleanup(GameObject[] dies)
        {
            if (dies == null)
                return;
            for (var i = 0; i < dies.Length; i++)
            {
                if (dies[i] == null)
                    continue;
                if (Application.isPlaying)
                    Object.Destroy(dies[i]);
                else
                    Object.DestroyImmediate(dies[i]);
            }
        }
    }
}
