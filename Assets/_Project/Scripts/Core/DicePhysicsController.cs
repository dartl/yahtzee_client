using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using Yahtzee.Audio;

namespace Yahtzee.Core
{
    public sealed class DicePhysicsController : MonoBehaviour
    {
        private const float FaceOffset = 0.51f;
        public const float DiceWorldScale = 0.19125f; // 0.2125 * 0.9 — 10% smaller so dice drop into the tray
        public const float HeldDiceWorldScale = 0.1512f;
        private const float MaxSimSeconds = 3.2f;
        private const float SimStep = 0.02f;
        private const float PlaybackStepCap = 0.02f;
        private const float RestLinearSqr = 0.008f;
        private const float RestAngularSqr = 0.04f;

        [SerializeField] private GameObject dicePrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Collider tableCollider;

        private static readonly Vector2[][] PipLayouts =
        {
            Array.Empty<Vector2>(),
            new[] { Vector2.zero },
            new[] { new Vector2(-1f, 1f), new Vector2(1f, -1f) },
            new[] { new Vector2(-1f, 1f), Vector2.zero, new Vector2(1f, -1f) },
            new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f) },
            new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-1f, -1f), new Vector2(1f, -1f) },
            new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(-1f, -1f), new Vector2(1f, -1f) }
        };

        private static Material _dieBodyMaterial;
        private static Material _pipMaterial;
        private static DicePhysicsController _active;
        private readonly GameObject[] _slots = new GameObject[5];
        private readonly KeptDie[] _keptOrder = new KeptDie[5];
        private readonly System.Collections.Generic.Queue<GameObject> _pool = new System.Collections.Generic.Queue<GameObject>(8);
        private PhysicsMaterial _surface;
        private PhysicsMaterial _dieSurface;
        private Vector3 _landingPoint;
        private bool _hasLanding;
        private int _generation;
        private int _seenLayout;
        private GameBoardController _board;
        private ProceduralDiceTray _tray;

        public static void EnsurePhysicsRaycaster()
        {
            var camera = Camera.main;
            if (camera == null)
                return;

            var raycaster = camera.GetComponent<PhysicsRaycaster>();
            if (raycaster == null)
                raycaster = camera.gameObject.AddComponent<PhysicsRaycaster>();

            raycaster.eventMask = Physics.DefaultRaycastLayers;
        }

        public int[] GetSelectedDiceIndices()
        {
            var count = 0;
            for (var index = 0; index < _slots.Length; index++)
            {
                if (IsHeld(_slots[index]))
                    count++;
            }

            var selected = new int[count];
            var write = 0;
            for (var index = 0; index < _slots.Length; index++)
            {
                if (!IsHeld(_slots[index]))
                    continue;

                selected[write] = index;
                write++;
            }

            return selected;
        }

        public bool[] HeldMask()
        {
            var mask = new bool[_slots.Length];
            for (var index = 0; index < _slots.Length; index++)
                mask[index] = IsHeld(_slots[index]);

            return mask;
        }

        public void SetKeptDice(int[] keepIndices)
        {
            var keep = new bool[_slots.Length];
            if (keepIndices != null)
            {
                for (var index = 0; index < keepIndices.Length; index++)
                {
                    var slot = keepIndices[index];
                    if (slot >= 0 && slot < keep.Length)
                        keep[slot] = true;
                }
            }

            AssignShelfPoints();
            for (var index = 0; index < _slots.Length; index++)
            {
                var die = _slots[index];
                if (die == null)
                    continue;

                var selectable = die.GetComponent<DieSelectable>();
                if (selectable != null)
                    selectable.SetHeld(keep[index]);
            }
        }

        public void ClearTable()
        {
            _generation++;
            ClearDice();
            DiceThrowPresets.ResetMatchCounters();
        }

        public void ShowSettledDice(int[] values)
        {
            _generation++;
            ClearDice();
            if (values == null || values.Length == 0 || dicePrefab == null)
                return;

            DiceGameEngine.Validate(values);
            var restY = TableRestY();
            var origin = ThrowOrigin(restY);
            var right = spawnPoint != null ? spawnPoint.right : Vector3.right;
            right.y = 0f;
            if (right.sqrMagnitude < 0.0001f)
                right = Vector3.right;
            right.Normalize();
            var spacing = DiceWorldScale * 1.55f;

            for (var index = 0; index < values.Length && index < _slots.Length; index++)
            {
                var lateral = (index - (values.Length - 1) * 0.5f) * spacing;
                var position = origin + right * lateral;
                position.y = restY;
                var die = Instantiate(dicePrefab, position, GetRotationForValue(values[index]));
                die.transform.localScale = Vector3.one * DiceWorldScale;
                ProceduralDiceVisual.EnsureOn(die);
                var body = die.GetComponent<Rigidbody>();
                if (body != null)
                {
                    if (!body.isKinematic)
                    {
                        body.linearVelocity = Vector3.zero;
                        body.angularVelocity = Vector3.zero;
                    }

                    body.useGravity = false;
                    body.interpolation = RigidbodyInterpolation.None;
                    body.isKinematic = true;
                }

                var selectable = die.GetComponent<DieSelectable>();
                if (selectable == null)
                    selectable = die.AddComponent<DieSelectable>();
                selectable.dieIndex = index;
                selectable.isSelected = false;
                selectable.Arm(position);
                ApplyDieSurface(die.GetComponent<BoxCollider>());
                EnsureFaceDigits(die);
                _slots[index] = die;
            }

            AssignShelfPoints();
        }

        public void PlaceThrowAbove(Vector3 tablePoint)
        {
            _landingPoint = tablePoint;
            _hasLanding = true;
            if (spawnPoint == null)
                return;

            spawnPoint.position = tablePoint + new Vector3(0f, 0.95f, -0.22f);
            var look = tablePoint - spawnPoint.position;
            if (look.sqrMagnitude < 0.0001f)
                look = Vector3.down;
            spawnPoint.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
        }

        private void Awake()
        {
            _active = this;
            EnsurePhysicsRaycaster();
            ApplyTableSurface();
            _board = GameBoardController.Ensure(tableCollider);
            DieSelectable.SelectionChanged += ArrangeKeptDice;
            DiceSkinApplier.ApplySaved();
        }

        public static void SetSkinColors(Color body, Color pips)
        {
            var smooth = BoardSkinConfig.Active.diceSmoothness;
            Paint(DieBodyMaterial(), body, smooth, 0.04f);
            Paint(PipMaterial(), pips, 0.35f, 0.02f);
            ProceduralDiceVisual.SetColors(body, pips);
        }

        private static void Paint(Material material, Color color, float smoothness, float metallic)
        {
            if (material == null)
                return;

            material.color = color;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", metallic);
        }

        private void Update()
        {
            if (_board == null)
                return;

            var revision = _board.LayoutRevision;
            if (revision == _seenLayout)
                return;

            _seenLayout = revision;
            AssignShelfPoints();
        }

        public async Task RollDicePhysical(int[] finalValues)
        {
            DiceGameEngine.Validate(finalValues);
#if UNITY_EDITOR
            Debug.Log("Ожидаемые грани: " + string.Join(" ", finalValues));
#endif
            if (dicePrefab == null)
                throw new InvalidOperationException("Назначьте префаб кубика в DicePhysicsController.");
            if (spawnPoint == null)
                throw new InvalidOperationException("Назначьте точку броска в DicePhysicsController.");

            if (dicePrefab.GetComponent<Rigidbody>() == null)
                throw new InvalidOperationException("Префаб кубика должен содержать Rigidbody.");

            var generation = ++_generation;
            ReleaseUnheld();
            ApplyTableSurface();
            CacheTray();
            // Keep held dice on the scoring-correct procedural mesh (FBX axes were wrong).
            RefreshDieMeshes();

            var held = HeldMask();
            // Seed locks throw RNG only — animation itself is real PhysX hand-toss playback.
            var seed = DiceThrowPresets.ResolveSeed(finalValues, held, out _, out _);
            if (seed != 0)
                UnityEngine.Random.InitState(seed);

            var spacing = DiceWorldScale * 1.55f;
            var bodies = new Rigidbody[finalValues.Length];
            var spawns = new Vector3[finalValues.Length];
            var toss = BuildToss();
            var maxLateral = spacing * 2.1f;
            if (toss.HalfWidth > DiceWorldScale)
                maxLateral = Mathf.Min(maxLateral, toss.HalfWidth - DiceWorldScale * 0.65f);

            for (var index = 0; index < finalValues.Length && index < _slots.Length; index++)
            {
                if (IsHeld(_slots[index]))
                    continue;

                if (_slots[index] != null)
                {
                    ReturnDie(_slots[index]);
                    _slots[index] = null;
                }

                var lateral = (index - (finalValues.Length - 1) * 0.5f) * spacing;
                lateral = Mathf.Clamp(lateral, -maxLateral, maxLateral);
                var position = toss.Origin + toss.Across * lateral;
                position.y = toss.Height;
                if (TryGetPlayablePit(out var sMin, out var sMax))
                {
                    var spawnPadX = DiceWorldScale * 0.7f;
                    var spawnPadNorth = DiceWorldScale * 0.55f;
                    var spawnPadSouth = Mathf.Max(DiceWorldScale * 0.65f, (sMax.z - sMin.z) * 0.06f);
                    position.x = Mathf.Clamp(position.x, sMin.x + spawnPadX, sMax.x - spawnPadX);
                    // Keep spawn on the south lip — do not allow clamp to drag dice north.
                    position.z = Mathf.Clamp(position.z, sMin.z + spawnPadSouth, sMin.z + spawnPadSouth + (sMax.z - sMin.z) * 0.08f);
                }

                spawns[index] = position;
                var launchRotation = UnityEngine.Random.rotation;
                var die = RentDie(position, launchRotation);
                die.transform.localScale = Vector3.one * DiceWorldScale;
                ProceduralDiceVisual.EnsureOn(die);

                var selectable = die.GetComponent<DieSelectable>();
                if (selectable == null)
                    selectable = die.AddComponent<DieSelectable>();
                selectable.Disarm();
                selectable.dieIndex = index;

                var rb = die.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.mass = 1f;
                    rb.linearDamping = 0.08f;
                    rb.angularDamping = 0.12f;
                    rb.detectCollisions = true;
                    rb.isKinematic = false;
                    rb.useGravity = true;
                    rb.position = position;
                    rb.rotation = launchRotation;
                    // Continuous avoids tunneling through tall invisible tray rails on lofted throws.
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                    rb.WakeUp();
                    ThrowDie(rb);
                }

                die.transform.SetPositionAndRotation(position, launchRotation);

                ApplyDieSurface(die.GetComponent<BoxCollider>());
                EnsureFaceDigits(die);
                bodies[index] = rb;
                _slots[index] = die;
            }

            Physics.SyncTransforms();

            var thrown = false;
            for (var index = 0; index < bodies.Length; index++)
            {
                if (bodies[index] != null)
                    thrown = true;
            }

            if (!thrown)
                return;

            await CalculateFlatThrowAndPlay(bodies, spawns, finalValues, generation);
        }

        private async Task CalculateFlatThrowAndPlay(
            Rigidbody[] bodies,
            Vector3[] spawns,
            int[] finalValues,
            int generation)
        {
            var done = new TaskCompletionSource<bool>();
            StartCoroutine(CalculateFlatThrowRoutine(bodies, spawns, finalValues, generation, done));
            await done.Task;
        }

        private IEnumerator CalculateFlatThrowRoutine(
            Rigidbody[] bodies,
            Vector3[] spawns,
            int[] finalValues,
            int generation,
            TaskCompletionSource<bool> done)
        {
            // Hide during offline sims so dice never appear to hang mid-air.
            SetDiceRenderers(bodies, false);

            var track = RecordThrow(bodies);
            var best = track;
            var bestPenalty = LandingPenalty(track, bodies);

            // Re-roll until landings are clean (no stacks) or attempts are exhausted.
            for (var attempt = 1; attempt < 10 && bestPenalty > 0; attempt++)
            {
                if (this == null || generation != _generation)
                {
                    done.TrySetResult(false);
                    yield break;
                }

                Relaunch(bodies, spawns);
                track = RecordThrow(bodies);
                var penalty = LandingPenalty(track, bodies);
                if (penalty < bestPenalty)
                {
                    best = track;
                    bestPenalty = penalty;
                }

                // Stop early once there is no overlap / mid-air stack cost.
                if (bestPenalty < 80)
                    break;

                yield return null;
            }

            if (this == null || generation != _generation)
            {
                done.TrySetResult(false);
                yield break;
            }

            BakeLandedFaces(best, bodies, finalValues);

            if (Physics.simulationMode != SimulationMode.FixedUpdate)
                Physics.simulationMode = SimulationMode.FixedUpdate;

            SetDiceRenderers(bodies, true);
            PoseAtSample(bodies, best, 0f);

            var playDone = new TaskCompletionSource<bool>();
            StartCoroutine(PlayThrowRoutine(bodies, best, generation, playDone));
            while (!playDone.Task.IsCompleted)
                yield return null;

            done.TrySetResult(playDone.Task.Status == TaskStatus.RanToCompletion && playDone.Task.Result);
        }

        private static void SetDiceRenderers(Rigidbody[] bodies, bool enabled)
        {
            if (bodies == null)
                return;

            for (var index = 0; index < bodies.Length; index++)
            {
                var body = bodies[index];
                if (body == null)
                    continue;

                var renderers = body.GetComponentsInChildren<Renderer>(true);
                for (var i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                        renderers[i].enabled = enabled;
                }
            }
        }

        private void Relaunch(Rigidbody[] bodies, Vector3[] spawns)
        {
            for (var index = 0; index < bodies.Length; index++)
            {
                var body = bodies[index];
                if (body == null)
                    continue;

                var spin = UnityEngine.Random.rotation;
                body.isKinematic = false;
                body.useGravity = true;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = spawns[index];
                body.rotation = spin;
                body.WakeUp();
                ThrowDie(body);
            }
        }

        private int LandingPenalty(ThrowTrack track, Rigidbody[] bodies)
        {
            if (track.Count <= 1)
                return 1000;

            var last = track.Count - 1;
            var restY = TableRestY();
            var minDistance = DiceWorldScale * 1.08f;
            var penalty = 0;
            CacheTray();
            Vector3 trayMin = default;
            Vector3 trayMax = default;
            var hasTray = TryGetPlayablePit(out trayMin, out trayMax);
            var trayCenter = hasTray ? (trayMin + trayMax) * 0.5f : Vector3.zero;

            for (var index = 0; index < bodies.Length; index++)
            {
                if (bodies[index] == null || track.Positions[index] == null)
                    continue;

                var point = track.Positions[index][last];
                // Must rest on the felt — mid-air / stacked landings are invalid.
                if (point.y > restY + DiceWorldScale * 0.12f)
                    penalty += 500;
                if (point.y > restY + DiceWorldScale * 0.28f)
                    penalty += 700;
                if (point.y < restY - DiceWorldScale)
                    penalty += 400;

                // Must finish flat on a face — never edge / corner / side.
                var upright = UpFaceAlignment(track.Rotations[index][last]);
                if (upright < 0.995f)
                    penalty += 180;
                if (upright < 0.96f)
                    penalty += 320;
                if (upright < 0.85f)
                    penalty += 600;

                if (hasTray)
                {
                    var pad = DiceWorldScale * 0.4f;
                    if (point.x < trayMin.x + pad || point.x > trayMax.x - pad
                        || point.z < trayMin.z + pad || point.z > trayMax.z - pad)
                        penalty += 350;

                    // Prefer extreme south landings; heavily punish anything toward the score sheet.
                    var southTargetZ = trayMin.z + DiceWorldScale * 0.7f;
                    var northDrift = point.z - southTargetZ;
                    if (northDrift > 0f)
                        penalty += Mathf.RoundToInt(northDrift * 220f);
                    var xDrift = Mathf.Abs(point.x - trayCenter.x);
                    penalty += Mathf.RoundToInt(xDrift * 25f);
                }
                else if (_board != null && !_board.KeepsDie(point, DiceWorldScale * 0.45f))
                {
                    penalty += 200;
                }

                for (var other = index + 1; other < bodies.Length; other++)
                {
                    if (bodies[other] == null || track.Positions[other] == null)
                        continue;

                    var otherPoint = track.Positions[other][last];
                    var sep = HorizontalDistance(point, otherPoint);
                    if (sep < minDistance)
                    {
                        // Hard reject stacked / intersecting landings.
                        penalty += 900;
                        if (sep < DiceWorldScale * 0.85f)
                            penalty += 600;
                        if (Mathf.Abs(point.y - otherPoint.y) > DiceWorldScale * 0.2f)
                            penalty += 800;
                    }
                }

                for (var slot = 0; slot < _slots.Length; slot++)
                {
                    if (!IsHeld(_slots[slot]))
                        continue;

                    if (HorizontalDistance(point, _slots[slot].transform.position) < minDistance)
                        penalty += 500;
                }
            }

            return penalty;
        }

        private static float UpFaceAlignment(Quaternion rotation)
        {
            var best = -1f;
            for (var value = 1; value <= 6; value++)
            {
                var dot = Vector3.Dot(rotation * LocalFace(value), Vector3.up);
                if (dot > best)
                    best = dot;
            }

            return best;
        }

        private Vector3 ThrowOrigin(float height)
        {
            var origin = _hasLanding ? _landingPoint : spawnPoint != null ? spawnPoint.position : Vector3.zero;
            CacheTray();
            // Always south pit lip — never tray center (center reads as “from the top” on camera).
            if (TryGetPlayablePit(out var min, out var max))
            {
                var southClear = Mathf.Max(DiceWorldScale * 0.65f, (max.z - min.z) * 0.06f);
                origin.x = (min.x + max.x) * 0.5f;
                origin.z = min.z + southClear;
            }
            else if (_board != null && _board.TryPitArea(out var bMin, out var bMax))
            {
                origin.x = (bMin.x + bMax.x) * 0.5f;
                origin.z = bMin.z + DiceWorldScale * 0.65f;
            }

            origin.y = height;
            return origin;
        }

        private struct KeptDie
        {
            public int Value;
            public int Index;
            public DieSelectable Selectable;
        }

        private void AssignShelfPoints()
        {
            ArrangeKeptDice();
        }

        private void ArrangeKeptDice()
        {
            if (_board == null)
                return;

            var count = 0;
            for (var index = 0; index < _slots.Length; index++)
            {
                var die = _slots[index];
                if (die == null || !IsHeld(die))
                    continue;

                var selectable = die.GetComponent<DieSelectable>();
                if (selectable == null)
                    continue;

                _keptOrder[count] = new KeptDie
                {
                    Value = UpFaceValue(die.transform.rotation),
                    Index = index,
                    Selectable = selectable
                };
                count++;
            }

            for (var index = 1; index < count; index++)
            {
                var current = _keptOrder[index];
                var place = index;
                while (place > 0 && KeptBefore(current, _keptOrder[place - 1]))
                {
                    _keptOrder[place] = _keptOrder[place - 1];
                    place--;
                }

                _keptOrder[place] = current;
            }

            for (var slot = 0; slot < count; slot++)
            {
                if (!_board.TryKeepSlot(slot, out var point))
                    continue;

                // Slot Y is the raised pedestal surface; rest full-size die center on top of it.
                point.y += DiceWorldScale * 0.5f;
                _keptOrder[slot].Selectable.SetShelfPoint(point);
            }
        }

        private static bool KeptBefore(KeptDie left, KeptDie right)
        {
            if (left.Value != right.Value)
                return left.Value < right.Value;

            return left.Index < right.Index;
        }

        private float TableRestY()
        {
            return TableRestYForScale(DiceWorldScale);
        }

        private float TableRestYForScale(float scale)
        {
            CacheTray();
            var feltY = 0f;
            if (_tray != null)
                feltY = _tray.FeltSurfaceY;
            else if (tableCollider != null)
                feltY = tableCollider.bounds.max.y;
            return feltY + scale * 0.5f;
        }

        private static float HorizontalDistance(Vector3 left, Vector3 right)
        {
            var delta = left - right;
            delta.y = 0f;
            return delta.magnitude;
        }

        private ThrowTrack RecordThrow(Rigidbody[] bodies)
        {
            var step = SimStep;
            var maxSteps = Mathf.Clamp(Mathf.CeilToInt(1.2f / step), 24, 80);
            var positions = new Vector3[bodies.Length][];
            var rotations = new Quaternion[bodies.Length][];
            for (var index = 0; index < bodies.Length; index++)
            {
                var body = bodies[index];
                if (body == null)
                    continue;

                positions[index] = new Vector3[maxSteps + 1];
                rotations[index] = new Quaternion[maxSteps + 1];
                positions[index][0] = body.position;
                rotations[index][0] = body.rotation;
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            }

            var previousMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            var count = 1;
            var calmSteps = 0;
            CacheTray();
            var tray = _tray;
            var pad = DiceWorldScale * 0.55f;
            var restY = TableRestY();
            var linRest = Mathf.Sqrt(RestLinearSqr);
            var angRest = Mathf.Sqrt(RestAngularSqr);
            try
            {
                Physics.SyncTransforms();
                for (var stepIndex = 0; stepIndex < maxSteps; stepIndex++)
                {
                    Physics.Simulate(step);
                    var resting = true;
                    for (var index = 0; index < bodies.Length; index++)
                    {
                        var body = bodies[index];
                        if (body == null)
                            continue;

                        if (tray != null)
                            DiceRoller.TryClampInsideTray(body, tray, pad);

                        positions[index][count] = body.position;
                        rotations[index][count] = body.rotation;
                        if (!DiceRoller.IsSettled(body, linRest, angRest))
                            resting = false;
                        if (body.position.y > restY + DiceWorldScale * 0.28f)
                            resting = false;
                    }

                    count++;
                    if (resting)
                    {
                        calmSteps++;
                        if (calmSteps >= 8)
                            break;
                    }
                    else
                    {
                        calmSteps = 0;
                    }
                }
            }
            finally
            {
                Physics.simulationMode = previousMode;
            }

            return new ThrowTrack
            {
                Positions = positions,
                Rotations = rotations,
                Count = count,
                Step = step
            };
        }

        private ThrowTrack ExpandPresetTrack(DiceThrowTrack preset, Rigidbody[] bodies)
        {
            var positions = new Vector3[bodies.Length][];
            var rotations = new Quaternion[bodies.Length][];
            var channel = 0;
            for (var index = 0; index < bodies.Length; index++)
            {
                if (bodies[index] == null)
                    continue;
                if (channel >= preset.dieCount)
                    break;

                positions[index] = new Vector3[preset.sampleCount];
                rotations[index] = new Quaternion[preset.sampleCount];
                for (var sample = 0; sample < preset.sampleCount; sample++)
                {
                    positions[index][sample] = preset.GetPosition(channel, sample);
                    rotations[index][sample] = preset.GetRotation(channel, sample);
                }

                channel++;
            }

            return new ThrowTrack
            {
                Positions = positions,
                Rotations = rotations,
                Count = preset.sampleCount,
                Step = preset.step
            };
        }

        private void OffsetTrackToTray(ThrowTrack track)
        {
            CacheTray();
            var offsetX = 0f;
            var offsetZ = 0f;
            var feltY = 0f;
            var hasFelt = false;
            if (TryGetPlayablePit(out var min, out var max))
            {
                offsetX = (min.x + max.x) * 0.5f;
                offsetZ = (min.z + max.z) * 0.5f;
                feltY = _tray != null ? _tray.FeltSurfaceY : 0f;
                hasFelt = true;
            }

            // Procedural tracks are authored with felt at y=0; lift to the live tray felt.
            if (track.Positions == null)
                return;

            for (var die = 0; die < track.Positions.Length; die++)
            {
                var samples = track.Positions[die];
                if (samples == null)
                    continue;
                for (var sample = 0; sample < track.Count && sample < samples.Length; sample++)
                {
                    var pos = samples[sample];
                    pos.x += offsetX;
                    pos.z += offsetZ;
                    if (hasFelt)
                        pos.y += feltY;
                    samples[sample] = pos;
                }
            }
        }

        private void CacheTray()
        {
            if (_tray == null)
                _tray = UnityEngine.Object.FindAnyObjectByType<ProceduralDiceTray>();
        }

        private void RefreshDieMeshes()
        {
            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] != null)
                    ProceduralDiceVisual.EnsureOn(_slots[index]);
            }
        }

        /// <summary>Felt pit AABB only — excludes the south keep shelf band.</summary>
        private bool TryGetPlayablePit(out Vector3 min, out Vector3 max)
        {
            CacheTray();
            if (_tray != null && _tray.TryGetPitArea(out min, out max))
                return true;

            if (_board != null && _board.TryPitArea(out min, out max))
                return true;

            min = default;
            max = default;
            return false;
        }

        private GameObject RentDie(Vector3 position, Quaternion rotation)
        {
            GameObject die = null;
            while (_pool.Count > 0 && die == null)
                die = _pool.Dequeue();

            if (die == null)
            {
                die = Instantiate(dicePrefab, position, rotation);
            }
            else
            {
                die.transform.SetPositionAndRotation(position, rotation);
                die.SetActive(true);
            }

            die.layer = gameObject.layer;
            return die;
        }

        private void ReturnDie(GameObject die)
        {
            if (die == null)
                return;

            var body = die.GetComponent<Rigidbody>();
            if (body != null)
            {
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }

                body.detectCollisions = false;
                body.isKinematic = true;
                body.useGravity = false;
            }

            var selectable = die.GetComponent<DieSelectable>();
            if (selectable != null)
                selectable.Disarm();

            die.SetActive(false);
            _pool.Enqueue(die);
        }

        private static void BakeLandedFaces(ThrowTrack track, Rigidbody[] bodies, int[] finalValues)
        {
            if (track.Count <= 0)
                return;

            var last = track.Count - 1;
            for (var index = 0; index < bodies.Length; index++)
            {
                if (bodies[index] == null || track.Rotations[index] == null)
                    continue;

                var desired = Mathf.Clamp(finalValues[index], 1, 6);
                var landedRot = track.Rotations[index][last];
                var yaw = DiceThrowPresets.ExtractYawDegrees(landedRot);
                var desiredEnd = DiceThrowPresets.FlatFaceRotation(desired, yaw);
                var delta = Quaternion.Inverse(landedRot) * desiredEnd;
                for (var sample = 0; sample < track.Count; sample++)
                    track.Rotations[index][sample] = track.Rotations[index][sample] * delta;
            }
        }

        private async Task PlayThrow(Rigidbody[] bodies, ThrowTrack track, int generation)
        {
            if (track.Count <= 1)
            {
                SettleSelectable(bodies, track, track.Count - 1);
                AssignShelfPoints();
                return;
            }

            var done = new TaskCompletionSource<bool>();
            StartCoroutine(PlayThrowRoutine(bodies, track, generation, done));
            await done.Task;
        }

        private IEnumerator PlayThrowRoutine(Rigidbody[] bodies, ThrowTrack track, int generation, TaskCompletionSource<bool> done)
        {
            var duration = (track.Count - 1) * track.Step;
            var elapsed = 0f;
            var lastImpactSample = -8;
            while (elapsed < duration)
            {
                if (this == null || generation != _generation)
                {
                    done.TrySetResult(false);
                    yield break;
                }

                var sample = elapsed / track.Step;
                PoseAtSample(bodies, track, sample);
                PlayThrowImpacts(bodies, track, sample, ref lastImpactSample);
                yield return null;
                elapsed += Mathf.Min(Time.deltaTime, PlaybackStepCap);
            }

            if (this != null && generation == _generation)
            {
                SettleSelectable(bodies, track, track.Count - 1);
                AssignShelfPoints();
                done.TrySetResult(true);
            }
            else
            {
                done.TrySetResult(false);
            }
        }

        private static void PlayThrowImpacts(Rigidbody[] bodies, ThrowTrack track, float sample, ref int lastImpactSample)
        {
            var index = Mathf.Clamp(Mathf.FloorToInt(sample), 1, track.Count - 1);
            if (index <= lastImpactSample || index - lastImpactSample < 3)
                return;

            var trayHit = false;
            var diceHit = false;
            var strength = 0f;
            for (var die = 0; die < bodies.Length; die++)
            {
                if (bodies[die] == null || track.Positions[die] == null)
                    continue;

                var previous = track.Positions[die][index - 1];
                var current = track.Positions[die][index];
                var fall = previous.y - current.y;
                if (fall > DiceWorldScale * 0.08f && current.y <= previous.y && current.y < previous.y + DiceWorldScale)
                {
                    var next = index + 1 < track.Count ? track.Positions[die][index + 1] : current;
                    if (next.y >= current.y - DiceWorldScale * 0.01f && fall > strength)
                    {
                        trayHit = true;
                        strength = fall;
                    }
                }
            }

            for (var a = 0; a < bodies.Length; a++)
            {
                if (bodies[a] == null || track.Positions[a] == null)
                    continue;
                for (var b = a + 1; b < bodies.Length; b++)
                {
                    if (bodies[b] == null || track.Positions[b] == null)
                        continue;

                    var previousGap = Vector3.Distance(track.Positions[a][index - 1], track.Positions[b][index - 1]);
                    var currentGap = Vector3.Distance(track.Positions[a][index], track.Positions[b][index]);
                    if (currentGap < DiceWorldScale * 1.15f && currentGap < previousGap - DiceWorldScale * 0.02f)
                        diceHit = true;
                }
            }

            if (!trayHit && !diceHit)
                return;

            lastImpactSample = index;
            if (diceHit)
                GameAudio.PlayDiceClick(Mathf.Clamp01(strength / DiceWorldScale + 0.35f));
            if (trayHit)
                GameAudio.PlayDiceTrayHit(Mathf.Clamp01(strength / (DiceWorldScale * 0.45f)));
        }

        private static void PoseAtSample(Rigidbody[] bodies, ThrowTrack track, float sample)
        {
            var last = track.Count - 1;
            if (last < 0)
                return;

            var clamped = Mathf.Clamp(sample, 0f, last);
            var index0 = Mathf.FloorToInt(clamped);
            var index1 = Mathf.Min(index0 + 1, last);
            var blend = clamped - index0;

            for (var index = 0; index < bodies.Length; index++)
            {
                var body = bodies[index];
                if (body == null || track.Positions[index] == null)
                    continue;

                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    body.useGravity = false;
                    body.interpolation = RigidbodyInterpolation.None;
                    body.isKinematic = true;
                }
                else if (body.interpolation != RigidbodyInterpolation.None)
                {
                    body.interpolation = RigidbodyInterpolation.None;
                }

                var pos = Vector3.Lerp(track.Positions[index][index0], track.Positions[index][index1], blend);
                var rot = Quaternion.Slerp(track.Rotations[index][index0], track.Rotations[index][index1], blend);
                // Drive both transform and rigidbody — Arm()/renderers read the transform.
                body.transform.SetPositionAndRotation(pos, rot);
                body.position = pos;
                body.rotation = rot;
            }
        }

        private static void SettleSelectable(Rigidbody[] bodies, ThrowTrack track, int sample)
        {
            if (track.Count <= 0)
                return;

            var indexSample = Mathf.Clamp(sample, 0, track.Count - 1);
            // Prefer the controller cache; fall back once if the tray was rebuilt mid-match.
            var tray = _active != null ? _active._tray : null;
            if (tray == null)
                tray = UnityEngine.Object.FindAnyObjectByType<ProceduralDiceTray>();
            Vector3 trayMin = default;
            Vector3 trayMax = default;
            var hasTray = false;
            if (_active != null)
                hasTray = _active.TryGetPlayablePit(out trayMin, out trayMax);
            else if (tray != null)
                hasTray = tray.TryGetPitArea(out trayMin, out trayMax);
            var feltY = tray != null ? tray.FeltSurfaceY : 0f;
            var restY = feltY + DiceWorldScale * 0.5f;
            var padX = DiceWorldScale * 0.55f;
            var padNorth = DiceWorldScale * 0.45f;
            // Extra clearance from the keep shelf mouth so dice never nestle into the south lip.
            var padSouth = hasTray
                ? Mathf.Max(DiceWorldScale * 0.95f, (trayMax.z - trayMin.z) * 0.12f)
                : DiceWorldScale * 0.95f;
            var minSep = DiceWorldScale * 1.05f;

            // Keep the natural scatter from physics — only seat on felt and unstick overlaps.
            var rests = new Vector3[bodies.Length];
            var rots = new Quaternion[bodies.Length];
            for (var index = 0; index < bodies.Length; index++)
            {
                if (bodies[index] == null || track.Positions[index] == null)
                    continue;

                var rest = track.Positions[index][indexSample];
                if (hasTray)
                {
                    rest.x = Mathf.Clamp(rest.x, trayMin.x + padX, trayMax.x - padX);
                    rest.z = Mathf.Clamp(rest.z, trayMin.z + padSouth, trayMax.z - padNorth);
                }

                rest.y = restY;
                rests[index] = rest;
                // Tracks are authored/baked flat on a face — keep that pose (no straighten snap).
                rots[index] = track.Rotations[index][indexSample];
            }

            // Only push apart true overlaps — do not fan dice into a neat row.
            for (var pass = 0; pass < 3; pass++)
            {
                for (var i = 0; i < bodies.Length; i++)
                {
                    if (bodies[i] == null || track.Positions[i] == null)
                        continue;
                    for (var j = i + 1; j < bodies.Length; j++)
                    {
                        if (bodies[j] == null || track.Positions[j] == null)
                            continue;

                        var delta = rests[j] - rests[i];
                        delta.y = 0f;
                        var dist = delta.magnitude;
                        if (dist >= minSep)
                            continue;

                        if (dist < 0.0001f)
                            delta = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)).normalized;
                        else
                            delta /= dist;

                        var push = (minSep - dist) * 0.5f;
                        rests[i] -= delta * push;
                        rests[j] += delta * push;
                        if (hasTray)
                        {
                            rests[i].x = Mathf.Clamp(rests[i].x, trayMin.x + padX, trayMax.x - padX);
                            rests[i].z = Mathf.Clamp(rests[i].z, trayMin.z + padSouth, trayMax.z - padNorth);
                            rests[j].x = Mathf.Clamp(rests[j].x, trayMin.x + padX, trayMax.x - padX);
                            rests[j].z = Mathf.Clamp(rests[j].z, trayMin.z + padSouth, trayMax.z - padNorth);
                        }

                        rests[i].y = restY;
                        rests[j].y = restY;
                    }
                }
            }

            for (var index = 0; index < bodies.Length; index++)
            {
                var body = bodies[index];
                if (body == null || track.Positions[index] == null)
                    continue;

                body.transform.SetPositionAndRotation(rests[index], rots[index]);
                body.position = rests[index];
                body.rotation = rots[index];
                var selectable = body.GetComponent<DieSelectable>();
                if (selectable != null)
                    selectable.Arm(rests[index]);
            }
        }

        private static int UpFaceValue(Quaternion rotation)
        {
            return DiceRoller.ReadTopFace(rotation);
        }

        private struct ThrowTrack
        {
            public Vector3[][] Positions;
            public Quaternion[][] Rotations;
            public int Count;
            public float Step;
        }

        private static bool IsHeld(GameObject die)
        {
            if (die == null)
                return false;

            var selectable = die.GetComponent<DieSelectable>();
            return selectable != null && selectable.isSelected;
        }

        private void ReleaseUnheld()
        {
            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] == null || IsHeld(_slots[index]))
                    continue;

                ReturnDie(_slots[index]);
                _slots[index] = null;
            }
        }

        private struct TossLine
        {
            public Vector3 Origin;
            public Vector3 Across;
            public float Height;
            public float HalfWidth;
        }

        private TossLine BuildToss()
        {
            var across = Vector3.right;
            var halfWidth = 0.8f;
            // Low hand dump — just above the pit so dice stay on-camera in the tray.
            var height = TableRestY() + 0.55f;
            var origin = new Vector3(0f, height, 0f);

            CacheTray();
            // PERMANENT: release above the south pit lip (keep shelf side). Never mid/north.
            if (TryGetPlayablePit(out var trayMin, out var trayMax))
            {
                var depth = Mathf.Max(0.2f, trayMax.z - trayMin.z);
                var feltY = _tray != null ? _tray.FeltSurfaceY : TableRestY() - DiceWorldScale * 0.5f;
                height = feltY + Mathf.Clamp(depth * 0.70f, 0.58f, 0.95f);
                var southClear = Mathf.Max(DiceWorldScale * 0.65f, depth * 0.06f);
                var releaseZ = trayMin.z + southClear;
                origin = new Vector3((trayMin.x + trayMax.x) * 0.5f, height, releaseZ);
                halfWidth = (trayMax.x - trayMin.x) * 0.28f;
                across = Vector3.right;
            }
            else if (spawnPoint != null)
            {
                across = spawnPoint.right;
                across.y = 0f;
                if (across.sqrMagnitude < 0.0001f)
                    across = Vector3.right;
                across.Normalize();
                origin = spawnPoint.position;
                origin.y = height;
            }

            return new TossLine
            {
                Origin = origin,
                Across = across,
                Height = height,
                HalfWidth = halfWidth
            };
        }

        private void ThrowDie(Rigidbody rb)
        {
            var config = YahtzeeConfig.Current;
            var target = rb.position;
            CacheTray();
            if (TryGetPlayablePit(out var tMin, out var tMax))
            {
                var depth = Mathf.Max(0.2f, tMax.z - tMin.z);
                var feltY = _tray != null ? _tray.FeltSurfaceY : TableRestY() - DiceWorldScale * 0.5f;
                var southClear = Mathf.Max(DiceWorldScale * 0.65f, depth * 0.06f);
                // PERMANENT: aim as far south (−Z) as the pit allows — above keep, never score-sheet north.
                var aimZ = tMin.z + southClear;
                target = new Vector3(
                    (tMin.x + tMax.x) * 0.5f + UnityEngine.Random.Range(-0.10f, 0.10f),
                    feltY,
                    aimZ + UnityEngine.Random.Range(0f, depth * 0.04f));
            }
            else if (_board != null && _board.TryPitCenter(out var pit))
            {
                target = pit;
            }

            rb.linearDamping = 0.08f;
            rb.angularDamping = 0.12f;
            var speed = Mathf.Clamp(config.ThrowForce * 0.40f, 1.7f, 2.7f) * UnityEngine.Random.Range(0.94f, 1.06f);
            var torque = Mathf.Clamp(config.TorqueForce * 3.0f, 9.5f, 14.5f) * UnityEngine.Random.Range(0.92f, 1.08f);
            DiceRoller.ThrowLikeHand(rb, target, speed, torque);
        }

        private void ApplyTableSurface()
        {
            if (tableCollider == null)
            {
                var table = GameObject.Find("Table");
                if (table != null)
                    tableCollider = table.GetComponent<Collider>();
            }

            ApplyPhysicMaterial(tableCollider);
        }

        private void ApplyPhysicMaterial(Collider collider)
        {
            if (collider == null)
                return;

            if (_surface == null)
            {
                _surface = new PhysicsMaterial("YahtzeeFelt")
                {
                    bounceCombine = PhysicsMaterialCombine.Minimum,
                    frictionCombine = PhysicsMaterialCombine.Maximum
                };
            }

            // Felt/wood: very low bounce so dice don't leap out of the small tray.
            _surface.bounciness = 0.08f;
            _surface.dynamicFriction = 0.62f;
            _surface.staticFriction = 0.7f;
            collider.sharedMaterial = _surface;
        }

        private void ApplyDieSurface(Collider collider)
        {
            if (collider == null)
                return;

            if (_dieSurface == null)
            {
                _dieSurface = new PhysicsMaterial("YahtzeeDie")
                {
                    bounceCombine = PhysicsMaterialCombine.Average,
                    frictionCombine = PhysicsMaterialCombine.Average
                };
            }

            _dieSurface.bounciness = 0.07f;
            _dieSurface.dynamicFriction = 0.4f;
            _dieSurface.staticFriction = 0.45f;
            collider.sharedMaterial = _dieSurface;
        }

        private void EnsureFaceDigits(GameObject die)
        {
            // ProceduralDiceVisual owns closed mesh + neon pips; legacy Face_* overlays break opacity/scale.
            if (die != null && die.GetComponent<ProceduralDiceVisual>() != null)
                return;

            var bodyRenderer = die.GetComponent<Renderer>();
            if (bodyRenderer != null)
                bodyRenderer.sharedMaterial = DieBodyMaterial();

            if (die.transform.Find("Face_1") != null)
                return;

            CreateFace(die.transform, "Face_1", 1, Vector3.up, Vector3.forward);
            CreateFace(die.transform, "Face_6", 6, Vector3.down, Vector3.back);
            CreateFace(die.transform, "Face_2", 2, Vector3.forward, Vector3.up);
            CreateFace(die.transform, "Face_5", 5, Vector3.back, Vector3.up);
            CreateFace(die.transform, "Face_3", 3, Vector3.right, Vector3.up);
            CreateFace(die.transform, "Face_4", 4, Vector3.left, Vector3.up);
        }

        private void CreateFace(Transform die, string name, int value, Vector3 localOutward, Vector3 localUp)
        {
            var face = new GameObject(name);
            face.transform.SetParent(die, false);
            face.transform.localPosition = localOutward * FaceOffset;
            face.transform.localRotation = Quaternion.LookRotation(-localOutward, localUp);

            var layout = PipLayouts[value];
            const float spread = 0.28f;
            const float diameter = 0.15f;
            for (var index = 0; index < layout.Length; index++)
            {
                var pip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pip.name = "Pip";
                var pipCollider = pip.GetComponent<Collider>();
                if (pipCollider != null)
                    DestroyImmediate(pipCollider);

                pip.transform.SetParent(face.transform, false);
                var spot = layout[index];
                pip.transform.localPosition = new Vector3(spot.x * spread, spot.y * spread, -0.004f);
                pip.transform.localScale = new Vector3(diameter, diameter, 0.01f);
                var pipRenderer = pip.GetComponent<Renderer>();
                pipRenderer.sharedMaterial = PipMaterial();
                pipRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pipRenderer.receiveShadows = false;
            }
        }

        private static Material DieBodyMaterial()
        {
            if (_dieBodyMaterial == null)
                _dieBodyMaterial = CreateLitMaterial(new Color(0.97f, 0.96f, 0.93f, 1f), 0.38f);

            return _dieBodyMaterial;
        }

        private static Material PipMaterial()
        {
            if (_pipMaterial == null)
                _pipMaterial = CreateUnlitMaterial(new Color(0.1f, 0.09f, 0.08f, 1f));

            return _pipMaterial;
        }

        private static Material CreateUnlitMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);

            return material;
        }

        private static Material CreateLitMaterial(Color color, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", 0f);

            return material;
        }

        private void OnDestroy()
        {
            DieSelectable.SelectionChanged -= ArrangeKeptDice;
            if (_active == this)
                _active = null;
            _generation++;
            ClearDice();
            while (_pool.Count > 0)
            {
                var pooled = _pool.Dequeue();
                if (pooled != null)
                    Destroy(pooled);
            }
        }

        public static Quaternion Straighten(Quaternion rotation)
        {
            var upFace = UpFaceValue(rotation);
            var upright = Quaternion.FromToRotation(LocalFace(upFace), Vector3.up);
            var towardCamera = Vector3.back;
            var bestAxis = towardCamera;
            var bestDot = -2f;
            var opposite = 7 - upFace;
            for (var value = 1; value <= 6; value++)
            {
                if (value == upFace || value == opposite)
                    continue;

                var world = upright * LocalFace(value);
                world.y = 0f;
                if (world.sqrMagnitude < 0.0001f)
                    continue;

                world.Normalize();
                var dot = Vector3.Dot(world, towardCamera);
                if (dot <= bestDot)
                    continue;

                bestDot = dot;
                bestAxis = world;
            }

            return Quaternion.FromToRotation(bestAxis, towardCamera) * upright;
        }

        public static bool HasBoard => _active != null && _active._board != null;

        public static void LetDieCrossShelf(Collider die)
        {
            if (_active == null || _active._board == null)
                return;

            _active._board.LetDieCrossShelf(die);
        }

        public static void BlockDieAtShelf(Collider die)
        {
            if (_active == null || _active._board == null)
                return;

            _active._board.BlockDieAtShelf(die);
        }

        public static Vector3 OpenPit(DieSelectable self, Vector3 home)
        {
            if (_active == null || self == null)
                return home;

            return _active.ChooseOpenPit(self, home);
        }

        private Vector3 ChooseOpenPit(DieSelectable self, Vector3 home)
        {
            home.y = self.PitRestHeight;
            CacheTray();
            if (!TryGetPlayablePit(out var min, out var max)
                && (_board == null || !_board.TryPitArea(out min, out max)))
                return home;

            var padX = DiceWorldScale * 0.55f;
            var padNorth = DiceWorldScale * 0.45f;
            var padSouth = Mathf.Max(DiceWorldScale * 0.95f, (max.z - min.z) * 0.12f);
            var x0 = min.x + padX;
            var x1 = max.x - padX;
            var z0 = min.z + padSouth;
            var z1 = max.z - padNorth;
            if (x1 < x0 || z1 < z0)
                return ClampToPit(home, x0, x1, z0, z1);

            // Reject stale homes that landed on the keep shelf lip.
            var homeInPit = home.x >= x0 && home.x <= x1 && home.z >= z0 && home.z <= z1;
            if (homeInPit && PitIsClear(self, home))
                return home;

            var searchHome = homeInPit
                ? home
                : new Vector3((x0 + x1) * 0.5f, home.y, (z0 + z1) * 0.5f);
            var step = DiceWorldScale * 1.05f;
            var best = ClampToPit(searchHome, x0, x1, z0, z1);
            var bestScore = float.MaxValue;
            var found = false;
            for (var z = z0; z <= z1 + 0.001f; z += step)
            {
                for (var x = x0; x <= x1 + 0.001f; x += step)
                {
                    var candidate = new Vector3(x, home.y, z);
                    if (!PitIsClear(self, candidate))
                        continue;

                    var score = (candidate - searchHome).sqrMagnitude;
                    if (score >= bestScore)
                        continue;

                    bestScore = score;
                    best = candidate;
                    found = true;
                }
            }

            if (found)
                return best;

            var room = 0f;
            for (var z = z0; z <= z1 + 0.001f; z += step)
            {
                for (var x = x0; x <= x1 + 0.001f; x += step)
                {
                    var candidate = new Vector3(x, home.y, z);
                    var clearance = PitClearance(self, candidate);
                    if (clearance <= room)
                        continue;

                    room = clearance;
                    best = candidate;
                }
            }

            return best;
        }

        private static Vector3 ClampToPit(Vector3 point, float x0, float x1, float z0, float z1)
        {
            point.x = Mathf.Clamp(point.x, x0, x1);
            point.z = Mathf.Clamp(point.z, z0, z1);
            return point;
        }

        private bool PitIsClear(DieSelectable self, Vector3 point)
        {
            var min = DiceWorldScale * 1.12f;
            return PitClearance(self, point) >= min;
        }

        private float PitClearance(DieSelectable self, Vector3 point)
        {
            var nearest = float.MaxValue;
            for (var index = 0; index < _slots.Length; index++)
            {
                var die = _slots[index];
                if (die == null)
                    continue;

                var selectable = die.GetComponent<DieSelectable>();
                if (selectable == null || selectable == self)
                    continue;

                var delta = selectable.ReservedPoint - point;
                delta.y = 0f;
                var distance = delta.magnitude;
                if (distance < nearest)
                    nearest = distance;
            }

            return nearest;
        }

        private static Quaternion GetRotationForValue(int value)
        {
            return Quaternion.FromToRotation(LocalFace(value), Vector3.up);
        }

        private static Vector3 LocalFace(int value)
        {
            if (value < 1 || value > 6)
                throw new ArgumentOutOfRangeException(nameof(value), value, "Грань кубика должна быть от 1 до 6.");
            return DiceRoller.FaceNormal(value);
        }

        private void ClearDice()
        {
            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] == null)
                    continue;

                ReturnDie(_slots[index]);
                _slots[index] = null;
            }
        }

        private void DestroyDie(GameObject die)
        {
            ReturnDie(die);
        }
    }
}
