using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Yahtzee.Core
{
    /// <summary>
    /// Procedural adaptive dice tray: matte felt floor + solid rails (Classic Clean), colliders, viewport fit.
    /// Works in Play Mode and Edit Mode ([ExecuteAlways]).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class ProceduralDiceTray : MonoBehaviour
    {
        [System.Serializable]
        public struct ViewportMargin
        {
            [Range(0f, 0.9f)] public float left;
            [Range(0f, 0.9f)] public float right;
            [Range(0f, 0.9f)] public float top;
            [Range(0f, 0.9f)] public float bottom;

            public static ViewportMargin PortraitMobile => new ViewportMargin
            {
                left = 0f,
                right = 0f,
                top = 0.60f,
                bottom = 0.10f
            };

            public static ViewportMargin LandscapeDesktop => new ViewportMargin
            {
                left = 0.012f,
                right = 0.38f,
                top = 0.12f,
                bottom = 0.18f
            };
        }

        [Header("Viewport Fit")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private ViewportMargin portraitMargins = ViewportMargin.PortraitMobile;
        [SerializeField] private ViewportMargin landscapeMargins = ViewportMargin.LandscapeDesktop;
        [SerializeField] private bool autoSwitchMarginsByOrientation = true;
        [SerializeField] private ViewportMargin customMargins = ViewportMargin.PortraitMobile;
        [SerializeField] private bool useCustomMargins;

        [Header("Tray Dimensions")]
        [SerializeField] private float floorY = 0f;
        [Tooltip("Visible wood rail height above the felt pit.")]
        [SerializeField] private float wallHeight = 0.15f;
        [SerializeField] private float wallThickness = 0.08f;
        [Tooltip("Invisible collider height so dice cannot hop out. Must be > wallHeight.")]
        [SerializeField] private float containmentHeight = 2.4f;
        [SerializeField] [Range(0f, 0.2f)] private float bevelWidth;
        [SerializeField] [Range(0f, 1f)] private float neonHeightFactor = 0.55f;
        [SerializeField] private float neonThickness = 0.012f;
        [SerializeField] private bool showRimBand;
        [SerializeField] private float lidHeight = 3.5f;

        [Header("Physics")]
        // Soft wood rim bounce + felt grip — dice tumble off each other instead of wedging.
        [SerializeField] private float bounciness = 0.35f;
        [SerializeField] private float dynamicFriction = 0.48f;
        [SerializeField] private float staticFriction = 0.52f;
        [SerializeField] private string dieTag = "Dice";
        [SerializeField] private bool pushDiceOnRebuild = true;

        [Header("Authored Model")]
        [SerializeField] private bool useAuthoredModel = true;
        [SerializeField] private GameObject authoredTrayPrefab;
        [Tooltip("Fallback Resources path without extension.")]
        [SerializeField] private string authoredTrayResourcePath = "DiceTray/DiceTray_Model";

        [Header("Debug")]
        [SerializeField] private bool drawGizmos = true;

        private MeshFilter _floorFilter;
        private MeshRenderer _floorRenderer;
        private MeshFilter _wallsFilter;
        private MeshRenderer _wallsRenderer;
        private MeshFilter _neonFilter;
        private MeshRenderer _neonRenderer;

        private Mesh _floorMesh;
        private Mesh _wallsMesh;
        private Mesh _neonMesh;

        private BoxCollider _floorCollider;
        private readonly BoxCollider[] _wallColliders = new BoxCollider[4];
        private BoxCollider _lidCollider;
        private PhysicsMaterial _physicsMaterial;

        private Material _floorMat;
        private Material _wallMat;
        private Material _neonMat;

        private Transform _authoredRoot;
        private Renderer[] _authoredRenderers;
        private readonly Transform[] _authoredKeepSlots = new Transform[5];
        private bool _authoredReady;
        private float _fittedWallHeight = 0.18f;

        private int _lastWidth = -1;
        private int _lastHeight = -1;
        private bool _lastLandscape;
        private Bounds _innerBounds;
        private Bounds _outerBounds;
        private bool _hasBounds;
        private FloorQuad _lastFloor;
        private FloorQuad _lastPit;
        private bool _hasFloor;
        private float _keepBandFraction = 0.17f;

        public Bounds InnerBounds => _innerBounds;
        public Bounds OuterBounds => _outerBounds;
        public bool HasBounds => _hasBounds;
        public float FloorY => floorY;
        /// <summary>World Y of the playable felt top (dice rest on this plane).</summary>
        public float FeltSurfaceY
        {
            get
            {
                if (_floorCollider != null && _floorCollider.enabled)
                    return _floorCollider.bounds.max.y;
                // Authored trays recess the pit above the mesh bottom.
                if (_authoredReady)
                    return floorY + Mathf.Max(0.04f, WallHeight * 0.30f);
                return floorY + 0.004f;
            }
        }
        public float WallHeight => _authoredReady
            ? Mathf.Max(0.08f, _fittedWallHeight)
            : Mathf.Max(0.12f, wallHeight);
        public float WallThickness => Mathf.Max(0.08f, wallThickness);
        public float KeepBandFraction => _keepBandFraction;
        public bool HasAuthoredModel => _authoredReady;

        /// <summary>South fraction of the crate reserved for the keep shelf (0.08–0.35).</summary>
        public void SetKeepBandFraction(float fraction)
        {
            _keepBandFraction = Mathf.Clamp(fraction, 0.08f, 0.35f);
        }

        /// <summary>World-space keep nest positions from the authored Blender empties (or false).</summary>
        public bool TryGetAuthoredKeepSlots(Vector3[] worldSlots)
        {
            if (!_authoredReady || worldSlots == null || worldSlots.Length < 5)
                return false;

            for (var i = 0; i < 5; i++)
            {
                if (_authoredKeepSlots[i] == null)
                    return false;
                worldSlots[i] = _authoredKeepSlots[i].position;
            }

            return true;
        }

        private void OnEnable()
        {
            // Prefab/inspector can keep stale landscape margins from older right-side layouts.
            landscapeMargins = ViewportMargin.LandscapeDesktop;
            portraitMargins = ViewportMargin.PortraitMobile;
            bevelWidth = 0f;
            showRimBand = false;
            wallHeight = 0.18f;
            wallThickness = 0.13f;
            containmentHeight = 2.4f;
            neonThickness = 0.02f;
            neonHeightFactor = 1f;
            EnsureHierarchy();
            Rebuild();
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                return;
#endif
        }

        private void OnDestroy()
        {
            ReleaseMeshes();
            ReleaseMaterials();
        }

        private void Update()
        {
            if (Screen.width == _lastWidth && Screen.height == _lastHeight)
            {
                var landscape = Screen.width > Screen.height;
                if (landscape == _lastLandscape)
                    return;
            }

            // Menus: don't rebuild the tray mesh on every editor/Game-view drag.
            if (!GameplayPresentation.Active)
            {
                _lastWidth = Screen.width;
                _lastHeight = Screen.height;
                _lastLandscape = Screen.width > Screen.height;
                return;
            }

            Rebuild();
        }

        /// <summary>
        /// Drive tray from a normalized screen rect (x/y 0..1, y=0 at bottom).
        /// Used by gameplay UI so the tray matches score-sheet / button layout.
        /// </summary>
        public void ApplyNormalizedVisibleRect(Rect visibleNorm)
        {
            useCustomMargins = true;
            autoSwitchMarginsByOrientation = false;
            customMargins = new ViewportMargin
            {
                left = Mathf.Clamp01(visibleNorm.xMin),
                right = Mathf.Clamp01(1f - visibleNorm.xMax),
                bottom = Mathf.Clamp01(visibleNorm.yMin),
                top = Mathf.Clamp01(1f - visibleNorm.yMax)
            };
            Rebuild();
        }

        /// <summary>
        /// Drop UI-driven margins so orientation defaults apply (main menu / no gameplay).
        /// </summary>
        public void ClearCustomMargins()
        {
            if (!useCustomMargins && autoSwitchMarginsByOrientation)
                return;

            useCustomMargins = false;
            autoSwitchMarginsByOrientation = true;
            Rebuild();
        }

        /// <summary>Re-apply the active board skin and rebuild geometry (all game modes).</summary>
        public void ApplyActiveSkin()
        {
            BoardSkinConfig.ResolveFromResources();
            var skin = BoardSkinConfig.Active;
            if (skin != null && skin.skinId == "classic-clean")
                skin.ApplyClassicCleanDefaults();

            // Recreate materials so Lit Classic Clean (with soft shadows) wins over stale mats.
            ReleaseMaterials();
            _lastWidth = -1;
            Rebuild();
        }

        [ContextMenu("Rebuild Dice Tray")]
        public void Rebuild()
        {
            EnsureHierarchy();
            EnsureMaterials();
            EnsurePhysicsMaterial();

            if (!TryComputeFloorQuad(out var quad))
            {
                _lastWidth = Screen.width;
                _lastHeight = Screen.height;
                _lastLandscape = Screen.width > Screen.height;
                return;
            }

            _lastFloor = quad;
            _hasFloor = true;
            FloorQuad keepBand;
            SplitKeepBand(quad, out _lastPit, out keepBand);
            BuildGeometry(quad);
            // Outer crate walls — not pit-only — so dice cannot hop the visual rim.
            BuildColliders(quad);
            CacheBounds(quad);

            if (Application.isPlaying && pushDiceOnRebuild)
                PushDiceInside();

            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            _lastLandscape = Screen.width > Screen.height;
        }

        private struct FloorQuad
        {
            public Vector3 Bl;
            public Vector3 Br;
            public Vector3 Tr;
            public Vector3 Tl;

            public Vector3 Center
            {
                get
                {
                    var c = (Bl + Br + Tr + Tl) * 0.25f;
                    c.y = Bl.y;
                    return c;
                }
            }
        }

        public bool TryGetInnerArea(out Vector3 min, out Vector3 max)
        {
            min = default;
            max = default;
            if (!_hasBounds)
                return false;

            min = _innerBounds.min;
            max = _innerBounds.max;
            return true;
        }

        /// <summary>
        /// Throw/rest playable AABB of the felt pit only (excludes the south keep shelf).
        /// Prefer this over <see cref="TryGetInnerArea"/> for dice spawn, clamp, and settle.
        /// </summary>
        public bool TryGetPitArea(out Vector3 min, out Vector3 max)
        {
            min = default;
            max = default;
            if (!_hasFloor)
                return TryGetInnerArea(out min, out max);

            min = _lastPit.Bl;
            max = _lastPit.Bl;
            Encapsulate(ref min, ref max, _lastPit.Br);
            Encapsulate(ref min, ref max, _lastPit.Tr);
            Encapsulate(ref min, ref max, _lastPit.Tl);
            min.y = floorY;
            max.y = floorY;
            return max.x > min.x + 0.05f && max.z > min.z + 0.05f;
        }

        public bool TryGetCenter(out Vector3 center)
        {
            center = default;
            if (TryGetPitArea(out var min, out var max))
            {
                center = (min + max) * 0.5f;
                center.y = floorY;
                return true;
            }

            if (!_hasBounds)
                return false;

            center = _innerBounds.center;
            center.y = floorY;
            return true;
        }

        /// <summary>Felt pit corners in order BL, BR, TR, TL (y = floor). Keep bay sits south of BL/BR.</summary>
        public bool TryGetFloorCorners(Vector3[] corners)
        {
            if (!_hasFloor || corners == null || corners.Length < 4)
                return false;

            corners[0] = _lastPit.Bl;
            corners[1] = _lastPit.Br;
            corners[2] = _lastPit.Tr;
            corners[3] = _lastPit.Tl;
            return true;
        }

        private static void Encapsulate(ref Vector3 min, ref Vector3 max, Vector3 point)
        {
            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
        }

        /// <summary>Full crate footprint including the keep band (BL, BR, TR, TL).</summary>
        public bool TryGetOuterCorners(Vector3[] corners)
        {
            if (!_hasFloor || corners == null || corners.Length < 4)
                return false;

            corners[0] = _lastFloor.Bl;
            corners[1] = _lastFloor.Br;
            corners[2] = _lastFloor.Tr;
            corners[3] = _lastFloor.Tl;
            return true;
        }

        private ViewportMargin ActiveMargins()
        {
            if (useCustomMargins)
                return customMargins;

            if (!autoSwitchMarginsByOrientation)
                return portraitMargins;

            return Screen.width > Screen.height ? landscapeMargins : portraitMargins;
        }

        private bool TryComputeFloorQuad(out FloorQuad quad)
        {
            quad = default;

            // Prefab Stage / no gameplay camera: fixed local crate so rails stay solid boxes,
            // not paper strips stretched across a huge Scene-view projection.
            if (ShouldUsePrefabPreviewQuad())
            {
                quad = BuildLocalPreviewQuad(1.55f, 0.95f);
                return true;
            }

            var camera = targetCamera != null ? targetCamera : Camera.main;
            if (camera == null)
            {
                quad = BuildLocalPreviewQuad(1.55f, 0.95f);
                return true;
            }

            var margin = ActiveMargins();
            var x0 = Mathf.Clamp01(margin.left);
            var x1 = Mathf.Clamp01(1f - margin.right);
            var y0 = Mathf.Clamp01(margin.bottom);
            var y1 = Mathf.Clamp01(1f - margin.top);
            if (x1 - x0 < 0.08f || y1 - y0 < 0.08f)
            {
                quad = BuildLocalPreviewQuad(1.55f, 0.95f);
                return true;
            }

            // Project viewport corners, then take the INSCRIBED AABB so perspective does not
            // push the crate past the left/top of the Game view (outer AABB overshoots).
            var raw = new FloorQuad
            {
                Bl = ViewportToFloor(camera, x0, y0),
                Br = ViewportToFloor(camera, x1, y0),
                Tr = ViewportToFloor(camera, x1, y1),
                Tl = ViewportToFloor(camera, x0, y1)
            };
            raw.Bl.y = floorY;
            raw.Br.y = floorY;
            raw.Tr.y = floorY;
            raw.Tl.y = floorY;
            quad = ToInscribedAxisAlignedBox(raw);
            // Light side inset only — heavy inset ate height and opened white gutters.
            quad = InsetAxisAligned(quad, Mathf.Max(0.01f, wallThickness * 0.22f));

            var width = Mathf.Abs(quad.Br.x - quad.Bl.x);
            var depth = Mathf.Abs(quad.Tl.z - quad.Bl.z);
            if (width <= 0.25f || depth <= 0.25f)
            {
                quad = BuildLocalPreviewQuad(1.55f, 0.95f);
                return true;
            }

            return true;
        }

        private FloorQuad BuildLocalPreviewQuad(float width, float depth)
        {
            var origin = transform.position;
            var halfW = width * 0.5f;
            var halfD = depth * 0.5f;
            return new FloorQuad
            {
                Bl = new Vector3(origin.x - halfW, floorY, origin.z - halfD),
                Br = new Vector3(origin.x + halfW, floorY, origin.z - halfD),
                Tr = new Vector3(origin.x + halfW, floorY, origin.z + halfD),
                Tl = new Vector3(origin.x - halfW, floorY, origin.z + halfD)
            };
        }

        private static bool ShouldUsePrefabPreviewQuad()
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
                return false;
            var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            return stage != null;
#else
            return false;
#endif
        }

        private FloorQuad ToAxisAlignedBox(FloorQuad q)
        {
            return ToInscribedAxisAlignedBox(q);
        }

        /// <summary>
        /// Axis-aligned crate from the projected trapezoid. X uses the near/far intersection
        /// (no side overshoot); Z keeps the full near→far span so the tray actually fills
        /// the UI band under the scorecard (inscribed-min far edge left a white gap).
        /// </summary>
        private FloorQuad ToInscribedAxisAlignedBox(FloorQuad q)
        {
            var botMinX = Mathf.Min(q.Bl.x, q.Br.x);
            var botMaxX = Mathf.Max(q.Bl.x, q.Br.x);
            var topMinX = Mathf.Min(q.Tl.x, q.Tr.x);
            var topMaxX = Mathf.Max(q.Tl.x, q.Tr.x);

            var minX = Mathf.Max(botMinX, topMinX);
            var maxX = Mathf.Min(botMaxX, topMaxX);
            if (maxX - minX < 0.2f)
            {
                minX = botMinX;
                maxX = botMaxX;
            }

            var minZ = Mathf.Min(q.Bl.z, q.Br.z);
            var maxZ = Mathf.Max(q.Tl.z, q.Tr.z);
            if (maxZ <= minZ + 0.15f)
                maxZ = minZ + 0.15f;

            return new FloorQuad
            {
                Bl = new Vector3(minX, floorY, minZ),
                Br = new Vector3(maxX, floorY, minZ),
                Tr = new Vector3(maxX, floorY, maxZ),
                Tl = new Vector3(minX, floorY, maxZ)
            };
        }

        private FloorQuad InsetAxisAligned(FloorQuad q, float inset)
        {
            var minX = Mathf.Min(q.Bl.x, q.Br.x) + inset;
            var maxX = Mathf.Max(q.Bl.x, q.Br.x) - inset;
            var minZ = Mathf.Min(q.Bl.z, q.Tl.z) + inset;
            var maxZ = Mathf.Max(q.Bl.z, q.Tl.z) - inset;
            if (maxX <= minX + 0.1f || maxZ <= minZ + 0.1f)
                return q;

            return new FloorQuad
            {
                Bl = new Vector3(minX, floorY, minZ),
                Br = new Vector3(maxX, floorY, minZ),
                Tr = new Vector3(maxX, floorY, maxZ),
                Tl = new Vector3(minX, floorY, maxZ)
            };
        }

        /// <summary>
        /// Felt under N/W/E rails. South edge stays at the keep mouth (tiny tuck under the
        /// shelf lip only) — never past the storage bay.
        /// </summary>
        private FloorQuad ExpandPitFelt(FloorQuad pit, float thickness)
        {
            var expand = Mathf.Max(0.06f, thickness * 1.15f);
            var minX = Mathf.Min(pit.Bl.x, pit.Br.x) - expand;
            var maxX = Mathf.Max(pit.Bl.x, pit.Br.x) + expand;
            // Flush with keep north face — no blue south of the storage shelf.
            var minZ = Mathf.Min(pit.Bl.z, pit.Br.z);
            var maxZ = Mathf.Max(pit.Tl.z, pit.Tr.z) + expand;
            return new FloorQuad
            {
                Bl = new Vector3(minX, floorY, minZ),
                Br = new Vector3(maxX, floorY, minZ),
                Tr = new Vector3(maxX, floorY, maxZ),
                Tl = new Vector3(minX, floorY, maxZ)
            };
        }

        private Vector3 ViewportToFloor(Camera camera, float vx, float vy)
        {
            var ray = camera.ViewportPointToRay(new Vector3(vx, vy, 0f));
            var plane = new Plane(Vector3.up, new Vector3(0f, floorY, 0f));
            if (plane.Raycast(ray, out var enter))
                return ray.GetPoint(enter);

            var fallback = camera.ViewportToWorldPoint(new Vector3(vx, vy, Mathf.Abs(camera.transform.position.y - floorY)));
            fallback.y = floorY;
            return fallback;
        }

        private void CacheBounds(FloorQuad quad)
        {
            if (_authoredReady && TryGetAuthoredWorldBounds(out var authoredBounds))
            {
                var rim = Mathf.Max(0.08f, wallThickness * 0.9f);
                var outerMin = new Vector3(authoredBounds.min.x, floorY, authoredBounds.min.z);
                var outerMax = new Vector3(
                    authoredBounds.max.x,
                    floorY + Mathf.Max(wallHeight, authoredBounds.size.y),
                    authoredBounds.max.z);
                var innerMin = new Vector3(outerMin.x + rim, floorY, outerMin.z + rim);
                var innerMax = new Vector3(outerMax.x - rim, outerMax.y, outerMax.z - rim);
                _outerBounds = new Bounds((outerMin + outerMax) * 0.5f, outerMax - outerMin);
                _innerBounds = new Bounds((innerMin + innerMax) * 0.5f, innerMax - innerMin);
                _hasBounds = true;
                return;
            }

            var inset = Mathf.Max(0.04f, wallThickness);
            var inner = InsetQuad(quad, inset);
            var outerMinQ = new Vector3(
                Mathf.Min(Mathf.Min(quad.Bl.x, quad.Br.x), Mathf.Min(quad.Tr.x, quad.Tl.x)),
                floorY,
                Mathf.Min(Mathf.Min(quad.Bl.z, quad.Br.z), Mathf.Min(quad.Tr.z, quad.Tl.z)));
            var outerMaxQ = new Vector3(
                Mathf.Max(Mathf.Max(quad.Bl.x, quad.Br.x), Mathf.Max(quad.Tr.x, quad.Tl.x)),
                floorY + wallHeight,
                Mathf.Max(Mathf.Max(quad.Bl.z, quad.Br.z), Mathf.Max(quad.Tr.z, quad.Tl.z)));
            var innerMinQ = new Vector3(
                Mathf.Min(Mathf.Min(inner.Bl.x, inner.Br.x), Mathf.Min(inner.Tr.x, inner.Tl.x)),
                floorY,
                Mathf.Min(Mathf.Min(inner.Bl.z, inner.Br.z), Mathf.Min(inner.Tr.z, inner.Tl.z)));
            var innerMaxQ = new Vector3(
                Mathf.Max(Mathf.Max(inner.Bl.x, inner.Br.x), Mathf.Max(inner.Tr.x, inner.Tl.x)),
                floorY + wallHeight,
                Mathf.Max(Mathf.Max(inner.Bl.z, inner.Br.z), Mathf.Max(inner.Tr.z, inner.Tl.z)));

            _outerBounds = new Bounds((outerMinQ + outerMaxQ) * 0.5f, outerMaxQ - outerMinQ);
            _innerBounds = new Bounds((innerMinQ + innerMaxQ) * 0.5f, innerMaxQ - innerMinQ);
            _hasBounds = true;
        }

        private void BuildGeometry(FloorQuad crate)
        {
            var center = crate.Center;
            var t = Mathf.Max(0.08f, wallThickness);
            var h = Mathf.Max(0.12f, wallHeight);
            FloorQuad keepBand;
            SplitKeepBand(crate, out var pit, out keepBand);
            _lastPit = pit;

            if (useAuthoredModel && TryEnsureAuthoredModel())
            {
                // Authored must be active before fit — Renderer.bounds are stale while disabled.
                SetProceduralVisualsActive(false);
                FitAuthoredModelToCrate(crate);
                PaintAuthoredMaterials();
                if (_neonFilter != null)
                    _neonFilter.gameObject.SetActive(false);
                if (_neonRenderer != null)
                    _neonRenderer.enabled = false;
                return;
            }

            _authoredReady = false;
            SetProceduralVisualsActive(true);

            // Felt = throw pit only. Tucks under N/W/E; south stops at the keep mouth
            // so blue never sticks out past the storage shelf.
            var floor = ExpandPitFelt(pit, t);
            floor.Bl.y = floorY + 0.004f;
            floor.Br.y = floorY + 0.004f;
            floor.Tr.y = floorY + 0.004f;
            floor.Tl.y = floorY + 0.004f;

            ReplaceMesh(ref _floorMesh, BuildFloorMesh(floor, center), _floorFilter);
            // N/W/E only around the felt pit. KeepPlatform is the entire south board —
            // side rails must NOT continue past the shelf (looked like sticks past the crate).
            ReplaceMesh(ref _wallsMesh, BuildSolidWoodRails(pit, center, h, t), _wallsFilter);

            _floorFilter.transform.SetPositionAndRotation(center, Quaternion.identity);
            _wallsFilter.transform.SetPositionAndRotation(center, Quaternion.identity);
            _floorRenderer.sharedMaterial = _floorMat;
            _wallsRenderer.sharedMaterial = _wallMat;
            _floorRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _floorRenderer.receiveShadows = true;
            _wallsRenderer.shadowCastingMode = ShadowCastingMode.On;
            _wallsRenderer.receiveShadows = true;

            if (_neonFilter != null)
                _neonFilter.gameObject.SetActive(false);
            if (_neonRenderer != null)
                _neonRenderer.enabled = false;
        }

        private void SetProceduralVisualsActive(bool active)
        {
            if (_floorRenderer != null)
                _floorRenderer.enabled = active;
            if (_wallsRenderer != null)
                _wallsRenderer.enabled = active;
            if (_authoredRoot != null)
                _authoredRoot.gameObject.SetActive(useAuthoredModel && _authoredReady && !active);
        }

        private bool TryEnsureAuthoredModel()
        {
            // Destroyed instances compare as null via Unity's overload.
            if (_authoredRoot != null)
            {
                _authoredReady = true;
                return true;
            }

            _authoredReady = false;
            var prefab = authoredTrayPrefab;
            if (prefab == null && !string.IsNullOrEmpty(authoredTrayResourcePath))
                prefab = Resources.Load<GameObject>(authoredTrayResourcePath);

#if UNITY_EDITOR
            if (prefab == null)
            {
                prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Prefabs/UI/World/DiceTray_Model.prefab");
                if (prefab == null)
                    prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                        "Assets/_Project/Art/DiceTray/DiceTray.glb");
                if (prefab == null)
                    prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                        "Assets/_Project/Art/DiceTray/DiceTray.obj");
            }
#endif

            if (prefab == null)
            {
                _authoredReady = false;
                return false;
            }

            authoredTrayPrefab = prefab;

            // Drop scene leftovers from a prior play-mode bake (often huge CoverTable scale).
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child == null || child.name != "DiceTray_Authored")
                    continue;
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }

            var instance = Instantiate(prefab, transform);
            instance.name = "DiceTray_Authored";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            _authoredRoot = instance.transform;
            _authoredRenderers = instance.GetComponentsInChildren<Renderer>(true);

            for (var i = 0; i < _authoredKeepSlots.Length; i++)
                _authoredKeepSlots[i] = null;

            var slots = instance.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < slots.Length; i++)
            {
                var t = slots[i];
                if (t == null || !t.name.StartsWith("KeepSlot_", System.StringComparison.Ordinal))
                    continue;
                if (!int.TryParse(t.name.Substring("KeepSlot_".Length), out var index))
                    continue;
                if (index >= 0 && index < _authoredKeepSlots.Length)
                    _authoredKeepSlots[index] = t;
            }

            _authoredReady = true;
            return true;
        }

        private void FitAuthoredModelToCrate(FloorQuad crate)
        {
            if (_authoredRoot == null)
                return;

            // Reset before measuring (parent may already carry a non-uniform lossy scale).
            _authoredRoot.localPosition = Vector3.zero;
            // New GLB parks KeepSlots on +Z; gameplay keep band is south (−Z / bottom of screen).
            _authoredRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _authoredRoot.localScale = Vector3.one;

            var localBounds = CalculateAuthoredLocalBounds();
            var localSize = localBounds.size;
            if (localSize.x < 0.01f || localSize.z < 0.01f)
                return;

            var targetMinX = Mathf.Min(crate.Bl.x, crate.Br.x);
            var targetMaxX = Mathf.Max(crate.Bl.x, crate.Br.x);
            var targetMinZ = Mathf.Min(crate.Bl.z, crate.Br.z);
            var targetMaxZ = Mathf.Max(crate.Tl.z, crate.Tr.z);
            var targetW = Mathf.Max(0.2f, targetMaxX - targetMinX);
            var targetD = Mathf.Max(0.2f, targetMaxZ - targetMinZ);

            // Rough floor fit first (parent lossy compensated).
            var parentLossy = transform.lossyScale;
            var sx = targetW / Mathf.Max(0.0001f, localSize.x * Mathf.Abs(parentLossy.x));
            var sz = targetD / Mathf.Max(0.0001f, localSize.z * Mathf.Abs(parentLossy.z));
            var sy = (sx + sz) * 0.5f;
            _authoredRoot.localScale = new Vector3(sx, sy, sz);

            if (!TryGetAuthoredWorldBounds(out var worldBounds))
                return;

            var targetCenter = new Vector3(
                (targetMinX + targetMaxX) * 0.5f,
                floorY,
                (targetMinZ + targetMaxZ) * 0.5f);
            var delta = targetCenter - worldBounds.center;
            delta.y = floorY - worldBounds.min.y;
            _authoredRoot.position += delta;

            // Perspective polish: match the model's on-screen AABB to the UI free rect
            // so walls don't tuck under YADZY / leave a white strip above Home/Roll.
            RefineAuthoredFitToViewport();

            if (TryGetAuthoredWorldBounds(out worldBounds))
                _fittedWallHeight = Mathf.Max(0.08f, worldBounds.size.y);
            else
                _fittedWallHeight = Mathf.Max(0.08f, localSize.y * sy * Mathf.Abs(parentLossy.y));
            wallHeight = _fittedWallHeight;
        }

        private void RefineAuthoredFitToViewport()
        {
            var camera = Camera.main;
            if (camera == null || _authoredRoot == null)
                return;

            var margins = ActiveMargins();
            // AABB projects a bit larger than the visible wood; slight north clearance keeps
            // YADZY readable, slight south bias eats the paper strip above Home/Roll.
            const float northClearance = 0.008f;
            const float southBias = 0.003f;
            var targetMin = new Vector2(margins.left, Mathf.Max(0.02f, margins.bottom - southBias));
            var targetMax = new Vector2(1f - margins.right, Mathf.Max(targetMin.y + 0.1f, 1f - margins.top - northClearance));
            var targetW = Mathf.Max(0.05f, targetMax.x - targetMin.x);
            var targetH = Mathf.Max(0.05f, targetMax.y - targetMin.y);
            var targetCenter = (targetMin + targetMax) * 0.5f;

            for (var iter = 0; iter < 5; iter++)
            {
                if (!TryProjectAuthoredViewport(camera, out var minV, out var maxV))
                    return;

                var curW = Mathf.Max(0.0001f, maxV.x - minV.x);
                var curH = Mathf.Max(0.0001f, maxV.y - minV.y);
                var ls = _authoredRoot.localScale;
                ls.x *= targetW / curW;
                ls.z *= targetH / curH;
                ls.y = (ls.x + ls.z) * 0.5f;
                _authoredRoot.localScale = ls;

                if (!TryProjectAuthoredViewport(camera, out minV, out maxV))
                    return;

                var curCenter = (minV + maxV) * 0.5f;
                var curWorld = ViewportToFloor(camera, curCenter.x, curCenter.y);
                var tgtWorld = ViewportToFloor(camera, targetCenter.x, targetCenter.y);
                var move = tgtWorld - curWorld;
                move.y = 0f;
                _authoredRoot.position += move;

                if (TryGetAuthoredWorldBounds(out var wb))
                {
                    var p = _authoredRoot.position;
                    p.y += floorY - wb.min.y;
                    _authoredRoot.position = p;
                }
            }
        }

        private bool TryProjectAuthoredViewport(Camera camera, out Vector2 minV, out Vector2 maxV)
        {
            minV = new Vector2(1f, 1f);
            maxV = new Vector2(0f, 0f);
            if (!TryGetAuthoredWorldBounds(out var bounds))
                return false;

            var c = bounds.center;
            var e = bounds.extents;
            for (var i = 0; i < 8; i++)
            {
                var corner = c + new Vector3(
                    (i & 1) == 0 ? -e.x : e.x,
                    (i & 2) == 0 ? -e.y : e.y,
                    (i & 4) == 0 ? -e.z : e.z);
                var v = camera.WorldToViewportPoint(corner);
                if (v.z <= 0.01f)
                    continue;
                minV.x = Mathf.Min(minV.x, v.x);
                minV.y = Mathf.Min(minV.y, v.y);
                maxV.x = Mathf.Max(maxV.x, v.x);
                maxV.y = Mathf.Max(maxV.y, v.y);
            }

            return maxV.x > minV.x && maxV.y > minV.y;
        }

        private bool TryGetAuthoredWorldBounds(out Bounds bounds)
        {
            bounds = new Bounds(Vector3.zero, Vector3.zero);
            if (_authoredRenderers == null || _authoredRenderers.Length == 0)
                return false;

            var has = false;
            for (var i = 0; i < _authoredRenderers.Length; i++)
            {
                var renderer = _authoredRenderers[i];
                if (renderer == null || !renderer.enabled)
                    continue;
                if (!has)
                {
                    bounds = renderer.bounds;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return has;
        }

        private Bounds CalculateAuthoredLocalBounds()
        {
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            var has = false;
            if (_authoredRenderers == null)
                return bounds;

            for (var i = 0; i < _authoredRenderers.Length; i++)
            {
                var renderer = _authoredRenderers[i];
                if (renderer == null)
                    continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;

                var meshBounds = filter.sharedMesh.bounds;
                // Mesh bounds are in the renderer's local space; convert into authored root space.
                var localToRoot = _authoredRoot.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                var corners = new Vector3[8];
                var c = meshBounds.center;
                var e = meshBounds.extents;
                corners[0] = localToRoot.MultiplyPoint3x4(c + new Vector3(-e.x, -e.y, -e.z));
                corners[1] = localToRoot.MultiplyPoint3x4(c + new Vector3(-e.x, -e.y, e.z));
                corners[2] = localToRoot.MultiplyPoint3x4(c + new Vector3(-e.x, e.y, -e.z));
                corners[3] = localToRoot.MultiplyPoint3x4(c + new Vector3(-e.x, e.y, e.z));
                corners[4] = localToRoot.MultiplyPoint3x4(c + new Vector3(e.x, -e.y, -e.z));
                corners[5] = localToRoot.MultiplyPoint3x4(c + new Vector3(e.x, -e.y, e.z));
                corners[6] = localToRoot.MultiplyPoint3x4(c + new Vector3(e.x, e.y, -e.z));
                corners[7] = localToRoot.MultiplyPoint3x4(c + new Vector3(e.x, e.y, e.z));
                for (var k = 0; k < 8; k++)
                {
                    if (!has)
                    {
                        bounds = new Bounds(corners[k], Vector3.zero);
                        has = true;
                    }
                    else
                    {
                        bounds.Encapsulate(corners[k]);
                    }
                }
            }

            return bounds;
        }

        private void PaintAuthoredMaterials()
        {
            if (_authoredRenderers == null)
                return;

            // Authored GLB ships baked wood albedo/normal/roughness. Never replace those
            // with flat procedural tray colors — only tune shadow casting for the pit.
            for (var i = 0; i < _authoredRenderers.Length; i++)
            {
                var renderer = _authoredRenderers[i];
                if (renderer == null)
                    continue;

                var shared = renderer.sharedMaterials;
                if (shared == null || shared.Length == 0)
                    continue;

                var floorOnly = shared.Length == 1 && shared[0] != null
                    && shared[0].name.IndexOf("Floor", System.StringComparison.OrdinalIgnoreCase) >= 0;
                renderer.shadowCastingMode = floorOnly ? ShadowCastingMode.Off : ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }

        private void SplitKeepBand(FloorQuad crate, out FloorQuad pit, out FloorQuad keep)
        {
            var minX = Mathf.Min(crate.Bl.x, crate.Br.x);
            var maxX = Mathf.Max(crate.Bl.x, crate.Br.x);
            var minZ = Mathf.Min(crate.Bl.z, crate.Br.z);
            var maxZ = Mathf.Max(crate.Tl.z, crate.Tr.z);
            var depth = Mathf.Max(0.2f, maxZ - minZ);
            var keepDepth = Mathf.Clamp(depth * _keepBandFraction, 0.12f, depth * 0.4f);
            var pitSouth = minZ + keepDepth;

            keep = new FloorQuad
            {
                Bl = new Vector3(minX, floorY, minZ),
                Br = new Vector3(maxX, floorY, minZ),
                Tr = new Vector3(maxX, floorY, pitSouth),
                Tl = new Vector3(minX, floorY, pitSouth)
            };
            pit = new FloorQuad
            {
                Bl = new Vector3(minX, floorY, pitSouth),
                Br = new Vector3(maxX, floorY, pitSouth),
                Tr = new Vector3(maxX, floorY, maxZ),
                Tl = new Vector3(minX, floorY, maxZ)
            };
        }

        private static FloorQuad InsetQuad(FloorQuad quad, float inset)
        {
            var center = quad.Center;
            return new FloorQuad
            {
                Bl = InsetPoint(quad.Bl, center, inset),
                Br = InsetPoint(quad.Br, center, inset),
                Tr = InsetPoint(quad.Tr, center, inset),
                Tl = InsetPoint(quad.Tl, center, inset)
            };
        }

        private static Vector3 InsetPoint(Vector3 point, Vector3 center, float inset)
        {
            var delta = center - point;
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.0001f)
                return point;
            return point + delta.normalized * inset;
        }

        private static Vector3 LocalOf(Vector3 world, Vector3 center)
        {
            return world - center;
        }

        private static Mesh BuildFloorMesh(FloorQuad quad, Vector3 center)
        {
            var mesh = new Mesh { name = "DiceTrayFloor" };
            // Keep Y so the pit sits slightly above the frame floor plane (no z-fight stripes).
            var bl = LocalOf(quad.Bl, center);
            var br = LocalOf(quad.Br, center);
            var tr = LocalOf(quad.Tr, center);
            var tl = LocalOf(quad.Tl, center);
            mesh.vertices = new[] { bl, br, tr, tl };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// North + West + East around the felt pit only. South is the keep shelf board.
        /// </summary>
        private Mesh BuildSolidWoodRails(FloorQuad pit, Vector3 center, float height, float thickness)
        {
            var mesh = new Mesh { name = "DiceTrayWoodRails" };
            var verts = new List<Vector3>(96);
            var tris = new List<int>(144);

            var minX = Mathf.Min(pit.Bl.x, pit.Br.x) - center.x;
            var maxX = Mathf.Max(pit.Bl.x, pit.Br.x) - center.x;
            var minZ = Mathf.Min(pit.Bl.z, pit.Br.z) - center.z;
            var maxZ = Mathf.Max(pit.Tl.z, pit.Tr.z) - center.z;
            var t = thickness;
            var y0 = -0.01f;
            var y1 = height;
            var outerMinX = minX - t;
            var outerMaxX = maxX + t;
            var outerMaxZ = maxZ + t;
            const float seam = 0.002f;

            AppendBox(verts, tris, outerMinX, outerMaxX, y0, y1, maxZ - seam, outerMaxZ); // North
            AppendBox(verts, tris, outerMinX, minX + seam, y0, y1, minZ, maxZ); // West
            AppendBox(verts, tris, maxX - seam, outerMaxX, y0, y1, minZ, maxZ); // East

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Continuous top cap on the frame — crisp border without neon glow.
        /// </summary>
        private Mesh BuildBoxTopLip(FloorQuad quad, Vector3 center, float height, float thickness, float lip)
        {
            var mesh = new Mesh { name = "DiceTrayBoxLip" };
            var verts = new List<Vector3>(96);
            var tris = new List<int>(144);

            var minX = Mathf.Min(Mathf.Min(quad.Bl.x, quad.Br.x), Mathf.Min(quad.Tr.x, quad.Tl.x)) - center.x;
            var maxX = Mathf.Max(Mathf.Max(quad.Bl.x, quad.Br.x), Mathf.Max(quad.Tr.x, quad.Tl.x)) - center.x;
            var minZ = Mathf.Min(Mathf.Min(quad.Bl.z, quad.Br.z), Mathf.Min(quad.Tr.z, quad.Tl.z)) - center.z;
            var maxZ = Mathf.Max(Mathf.Max(quad.Bl.z, quad.Br.z), Mathf.Max(quad.Tr.z, quad.Tl.z)) - center.z;
            var t = thickness;
            var y0 = height - Mathf.Max(0.012f, lip * 0.55f);
            var y1 = height + 0.006f;
            var overhang = Mathf.Max(0.008f, lip * 0.35f);

            // No south lip — keep shelf is the near board.
            AppendBox(verts, tris, minX - t - overhang, maxX + t + overhang, y0, y1, maxZ - overhang, maxZ + t + overhang); // North
            AppendBox(verts, tris, minX - t - overhang, minX + overhang, y0, y1, minZ, maxZ - overhang); // West
            AppendBox(verts, tris, maxX - overhang, maxX + t + overhang, y0, y1, minZ, maxZ - overhang); // East

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AppendBox(
            List<Vector3> verts,
            List<int> tris,
            float x0,
            float x1,
            float y0,
            float y1,
            float z0,
            float z1)
        {
            // Corner labels: *b = bottom y0, *t = top y1; Bl/Br/Tr/Tl in XZ.
            var blb = new Vector3(x0, y0, z0);
            var brb = new Vector3(x1, y0, z0);
            var trb = new Vector3(x1, y0, z1);
            var tlb = new Vector3(x0, y0, z1);
            var blt = new Vector3(x0, y1, z0);
            var brt = new Vector3(x1, y1, z0);
            var trt = new Vector3(x1, y1, z1);
            var tlt = new Vector3(x0, y1, z1);

            // Winding must yield outward normals after RecalculateNormals — Lit wood
            // culls / blacks out inverted tops and side faces (looks like paper strips).
            AddQuad(verts, tris, blt, tlt, trt, brt); // +Y top
            AddQuad(verts, tris, blb, brb, trb, tlb); // -Y bottom
            AddQuad(verts, tris, blb, blt, brt, brb); // -Z south
            AddQuad(verts, tris, brb, brt, trt, trb); // +X east
            AddQuad(verts, tris, trb, trt, tlt, tlb); // +Z north
            AddQuad(verts, tris, tlb, tlt, blt, blb); // -X west
        }

        private Mesh BuildNeonRimMesh(FloorQuad quad, Vector3 center, float height, float thickness, float bevel)
        {
            var mesh = new Mesh { name = "DiceTrayNeonRim" };
            var verts = new List<Vector3>(64);
            var tris = new List<int>(96);
            var inset = thickness * 0.35f + Mathf.Max(bevel * 0.35f, 0.01f);
            var rim = new FloorQuad
            {
                Bl = LocalOf(quad.Bl, center),
                Br = LocalOf(quad.Br, center),
                Tr = LocalOf(quad.Tr, center),
                Tl = LocalOf(quad.Tl, center)
            };
            var rimCenter = (rim.Bl + rim.Br + rim.Tr + rim.Tl) * 0.25f;
            rim.Bl = InsetPoint(rim.Bl, rimCenter, inset);
            rim.Br = InsetPoint(rim.Br, rimCenter, inset);
            rim.Tr = InsetPoint(rim.Tr, rimCenter, inset);
            rim.Tl = InsetPoint(rim.Tl, rimCenter, inset);

            var y = Mathf.Clamp01(neonHeightFactor) * height;
            var t = Mathf.Max(0.004f, neonThickness);
            AppendNeonEdge(verts, tris, rim.Bl, rim.Br, y, t);
            AppendNeonEdge(verts, tris, rim.Br, rim.Tr, y, t);
            AppendNeonEdge(verts, tris, rim.Tr, rim.Tl, y, t);
            AppendNeonEdge(verts, tris, rim.Tl, rim.Bl, y, t);

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AppendNeonEdge(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, float y, float thickness)
        {
            var along = b - a;
            along.y = 0f;
            if (along.sqrMagnitude < 0.0001f)
                return;

            along.Normalize();
            var side = Vector3.Cross(Vector3.up, along).normalized * (thickness * 0.5f);
            var h = Vector3.up * (thickness * 0.5f);
            var p0 = new Vector3(a.x, y, a.z) - side - h;
            var p1 = new Vector3(b.x, y, b.z) - side - h;
            var p2 = new Vector3(b.x, y, b.z) + side - h;
            var p3 = new Vector3(a.x, y, a.z) + side - h;
            var p4 = p0 + h * 2f;
            var p5 = p1 + h * 2f;
            var p6 = p2 + h * 2f;
            var p7 = p3 + h * 2f;

            AddQuad(verts, tris, p0, p1, p5, p4);
            AddQuad(verts, tris, p1, p2, p6, p5);
            AddQuad(verts, tris, p2, p3, p7, p6);
            AddQuad(verts, tris, p3, p0, p4, p7);
            AddQuad(verts, tris, p4, p5, p6, p7);
            AddQuad(verts, tris, p0, p3, p2, p1);
        }

        private static void AddQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var i = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            verts.Add(d);
            tris.Add(i);
            tris.Add(i + 1);
            tris.Add(i + 2);
            tris.Add(i);
            tris.Add(i + 2);
            tris.Add(i + 3);
        }

        private void BuildColliders(FloorQuad quad)
        {
            var t = Mathf.Max(0.10f, wallThickness);
            // Tall invisible rails — dice loft above the visible wood, so guards must clear the hop.
            var guardH = Mathf.Max(WallHeight + 1.6f, containmentHeight, 2.2f);

            // Playable floor + walls that sit OUTSIDE the pit so dice never spawn inside solids.
            Vector3 floorMin;
            Vector3 floorMax;
            if (_authoredReady && TryGetAuthoredWorldBounds(out var authoredBounds))
            {
                var rim = Mathf.Max(0.08f, t * 0.9f);
                floorMin = new Vector3(authoredBounds.min.x + rim, floorY, authoredBounds.min.z + rim);
                floorMax = new Vector3(authoredBounds.max.x - rim, floorY, authoredBounds.max.z - rim);
            }
            else
            {
                var inset = Mathf.Max(0.04f, t);
                var insetQuad = InsetQuad(quad, inset);
                floorMin = new Vector3(
                    Mathf.Min(Mathf.Min(insetQuad.Bl.x, insetQuad.Br.x), Mathf.Min(insetQuad.Tr.x, insetQuad.Tl.x)),
                    floorY,
                    Mathf.Min(Mathf.Min(insetQuad.Bl.z, insetQuad.Br.z), Mathf.Min(insetQuad.Tr.z, insetQuad.Tl.z)));
                floorMax = new Vector3(
                    Mathf.Max(Mathf.Max(insetQuad.Bl.x, insetQuad.Br.x), Mathf.Max(insetQuad.Tr.x, insetQuad.Tl.x)),
                    floorY,
                    Mathf.Max(Mathf.Max(insetQuad.Bl.z, insetQuad.Br.z), Mathf.Max(insetQuad.Tr.z, insetQuad.Tl.z)));
            }

            var floorCenter = (floorMin + floorMax) * 0.5f;
            // Raise the collider to the recessed felt (not mesh bottom) so dice don't sink into wood/felt.
            var feltY = _authoredReady
                ? floorY + Mathf.Max(0.04f, WallHeight * 0.30f)
                : floorY + 0.004f;
            const float floorThickness = 0.08f;
            ConfigureBox(
                _floorCollider,
                new Vector3(floorCenter.x, feltY - floorThickness * 0.5f, floorCenter.z),
                Quaternion.identity,
                new Vector3(Mathf.Max(0.2f, floorMax.x - floorMin.x), floorThickness, Mathf.Max(0.2f, floorMax.z - floorMin.z)));

            // Side rails only (N/W/E) + south at the keep pedestal outer edge. No ceiling lid —
            // dice drop in from above.
            var halfT = t * 0.5f;
            // South (−Z): keep-pedestal outer face (dice stay on / above the shelf).
            ConfigureAxisWall(_wallColliders[0],
                new Vector3(floorCenter.x, floorY + guardH * 0.5f, floorMin.z - halfT),
                new Vector3(floorMax.x - floorMin.x + t, guardH, t));
            ConfigureAxisWall(_wallColliders[1], // East (+X)
                new Vector3(floorMax.x + halfT, floorY + guardH * 0.5f, floorCenter.z),
                new Vector3(t, guardH, floorMax.z - floorMin.z + t));
            ConfigureAxisWall(_wallColliders[2], // North (+Z)
                new Vector3(floorCenter.x, floorY + guardH * 0.5f, floorMax.z + halfT),
                new Vector3(floorMax.x - floorMin.x + t, guardH, t));
            ConfigureAxisWall(_wallColliders[3], // West (−X)
                new Vector3(floorMin.x - halfT, floorY + guardH * 0.5f, floorCenter.z),
                new Vector3(t, guardH, floorMax.z - floorMin.z + t));

            if (_lidCollider != null)
            {
                _lidCollider.enabled = false;
                _lidCollider.gameObject.SetActive(false);
            }

            ApplyPhysicsMaterial(_floorCollider);
            for (var i = 0; i < _wallColliders.Length; i++)
                ApplyPhysicsMaterial(_wallColliders[i]);
        }

        private void ConfigureAxisWall(BoxCollider box, Vector3 worldCenter, Vector3 worldSize)
        {
            if (box == null)
                return;

            box.enabled = true;
            box.isTrigger = false;
            box.gameObject.layer = 2; // Ignore Raycast — contain dice, never steal clicks
            ConfigureBox(box, worldCenter, Quaternion.identity, worldSize);
        }

        private static void ConfigureBox(BoxCollider box, Vector3 worldCenter, Quaternion worldRotation, Vector3 worldSize)
        {
            if (box == null)
                return;

            var host = box.transform;
            host.SetPositionAndRotation(worldCenter, worldRotation);
            var lossy = host.lossyScale;
            box.center = Vector3.zero;
            box.size = new Vector3(
                worldSize.x / Mathf.Max(0.0001f, Mathf.Abs(lossy.x)),
                worldSize.y / Mathf.Max(0.0001f, Mathf.Abs(lossy.y)),
                worldSize.z / Mathf.Max(0.0001f, Mathf.Abs(lossy.z)));
        }

        private void ApplyPhysicsMaterial(BoxCollider box)
        {
            if (box != null)
                box.sharedMaterial = _physicsMaterial;
        }

        private void PushDiceInside()
        {
            if (!_hasBounds)
                return;

            var pad = 0.08f;
            var min = _innerBounds.min + new Vector3(pad, 0f, pad);
            var max = _innerBounds.max - new Vector3(pad, 0f, pad);
            var bodies = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
            for (var i = 0; i < bodies.Length; i++)
            {
                var body = bodies[i];
                if (body == null || !IsDieBody(body))
                    continue;

                var p = body.position;
                var clamped = new Vector3(
                    Mathf.Clamp(p.x, min.x, max.x),
                    Mathf.Max(p.y, floorY + 0.05f),
                    Mathf.Clamp(p.z, min.z, max.z));
                if ((clamped - p).sqrMagnitude < 0.0001f)
                    continue;

                body.position = Vector3.Lerp(p, clamped, 0.85f);
                if (!body.isKinematic)
                {
                    body.linearVelocity *= 0.35f;
                    body.angularVelocity *= 0.35f;
                }
            }
        }

        private bool IsDieBody(Rigidbody body)
        {
            if (body.GetComponent<DieSelectable>() != null)
                return true;

            if (string.IsNullOrEmpty(dieTag))
                return false;

            // CompareTag throws if the tag was never registered in TagManager.
            try
            {
                return body.CompareTag(dieTag);
            }
            catch (UnityException)
            {
                return false;
            }
        }

        private void EnsureHierarchy()
        {
            _floorFilter = EnsureChildMesh("TrayFloor", out _floorRenderer);
            _wallsFilter = EnsureChildMesh("TrayWalls", out _wallsRenderer);
            _neonFilter = EnsureChildMesh("TrayNeonRim", out _neonRenderer);

            _floorCollider = EnsureColliderHost("TrayFloorCollider", ref _floorCollider);
            _wallColliders[0] = EnsureColliderHost("TrayWall_S", ref _wallColliders[0]);
            _wallColliders[1] = EnsureColliderHost("TrayWall_N", ref _wallColliders[1]);
            _wallColliders[2] = EnsureColliderHost("TrayWall_W", ref _wallColliders[2]);
            _wallColliders[3] = EnsureColliderHost("TrayWall_E", ref _wallColliders[3]);
            _lidCollider = EnsureColliderHost("TrayLid", ref _lidCollider);

            // Hide lid visually — collider only.
            var lidRenderer = _lidCollider.GetComponent<MeshRenderer>();
            if (lidRenderer != null)
                lidRenderer.enabled = false;
        }

        private MeshFilter EnsureChildMesh(string childName, out MeshRenderer renderer)
        {
            var child = transform.Find(childName);
            if (child == null)
            {
                var go = new GameObject(childName);
                go.transform.SetParent(transform, false);
                child = go.transform;
            }

            var filter = child.GetComponent<MeshFilter>();
            if (filter == null)
                filter = child.gameObject.AddComponent<MeshFilter>();
            renderer = child.GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = child.gameObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return filter;
        }

        private BoxCollider EnsureColliderHost(string childName, ref BoxCollider cache)
        {
            if (cache != null)
                return cache;

            var child = transform.Find(childName);
            if (child == null)
            {
                var go = new GameObject(childName);
                go.transform.SetParent(transform, false);
                child = go.transform;
            }

            cache = child.GetComponent<BoxCollider>();
            if (cache == null)
                cache = child.gameObject.AddComponent<BoxCollider>();
            return cache;
        }

        private void EnsurePhysicsMaterial()
        {
            if (_physicsMaterial == null)
            {
                _physicsMaterial = new PhysicsMaterial("DiceTrayPhysics")
                {
                    bounceCombine = PhysicsMaterialCombine.Maximum,
                    frictionCombine = PhysicsMaterialCombine.Average
                };
            }

            _physicsMaterial.bounciness = bounciness;
            _physicsMaterial.dynamicFriction = dynamicFriction;
            _physicsMaterial.staticFriction = staticFriction;
        }

        private void EnsureMaterials()
        {
            var skin = BoardSkinConfig.Active;
            // Keep Classic Clean palette even if an older in-memory skin was cached.
            if (skin != null && skin.skinId == "classic-clean")
                skin.ApplyClassicCleanDefaults();

            // Lit felt + wood so dice cast real soft shadows into the tray.
            if (_floorMat == null || !IsLitMaterial(_floorMat))
            {
                if (_floorMat != null)
                    DestroyImmediateSafe(_floorMat);
                _floorMat = CreateLitMaterial(
                    "TrayFloorMat",
                    skin.floorColor,
                    skin.floorSmoothness,
                    0f,
                    false,
                    Color.black,
                    0f);
            }
            else
            {
                PaintMaterial(_floorMat, skin.floorColor, skin.floorSmoothness, 0f, false, Color.black, 0f);
            }

            if (_wallMat == null || !IsLitMaterial(_wallMat))
            {
                if (_wallMat != null)
                    DestroyImmediateSafe(_wallMat);
                _wallMat = CreateLitMaterial(
                    "TrayWallMat",
                    skin.wallColor,
                    skin.wallSmoothness,
                    0.02f,
                    false,
                    Color.black,
                    0f);
            }
            else
            {
                PaintMaterial(_wallMat, skin.wallColor, skin.wallSmoothness, 0.02f, false, Color.black, 0f);
            }

            if (_neonMat == null)
                _neonMat = CreateFlatMaterial("TrayRimMat", skin.rimColor);
            else
                PaintFlat(_neonMat, skin.rimColor);
        }

        private static Material CreateFlatMaterial(string materialName, Color color)
        {
            var shader = ResolveFlatShader();
            var material = new Material(shader) { name = materialName };
            PaintFlat(material, color);
            return material;
        }

        private static void PaintFlat(Material material, Color color)
        {
            if (material == null)
                return;

            color.a = 1f;
            material.color = color;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);
            // Kill specular banding if a Lit shader was resolved as fallback.
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0.02f);
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", 0.02f);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", 0f);
            material.DisableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor"))
                material.SetColor("_EmissionColor", Color.black);
        }

        private static Shader ResolveFlatShader()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null)
            {
                var unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlit != null)
                    return unlit;
                var simple = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (simple != null)
                    return simple;
            }

            var unlitBuiltin = Shader.Find("Unlit/Color");
            if (unlitBuiltin != null)
                return unlitBuiltin;
            return ResolveLitShader();
        }

        private static Color Hex(int rgb)
        {
            var r = ((rgb >> 16) & 255) / 255f;
            var g = ((rgb >> 8) & 255) / 255f;
            var b = (rgb & 255) / 255f;
            return new Color(r, g, b, 1f);
        }

        private static Material CreateLitMaterial(
            string materialName,
            Color color,
            float smoothness,
            float metallic,
            bool emission,
            Color emissionColor,
            float emissionIntensity)
        {
            var shader = ResolveLitShader();
            var material = new Material(shader) { name = materialName };
            PaintMaterial(material, color, smoothness, metallic, emission, emissionColor, emissionIntensity);
            return material;
        }

        private static void PaintMaterial(
            Material material,
            Color color,
            float smoothness,
            float metallic,
            bool emission,
            Color emissionColor,
            float emissionIntensity)
        {
            if (material == null)
                return;

            color.a = 1f;
            material.color = color;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", smoothness);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", metallic);

            if (emission)
            {
                material.EnableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor"))
                    material.SetColor("_EmissionColor", emissionColor * emissionIntensity);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor"))
                    material.SetColor("_EmissionColor", Color.black);
            }
        }

        private static Shader ResolveLitShader()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null)
            {
                var urp = Shader.Find("Universal Render Pipeline/Lit");
                if (urp != null)
                    return urp;
                var simple = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (simple != null)
                    return simple;
            }

            var standard = Shader.Find("Standard");
            if (standard != null)
                return standard;
            return Shader.Find("Sprites/Default");
        }

        private static bool IsLitMaterial(Material material)
        {
            if (material == null || material.shader == null)
                return false;
            var name = material.shader.name;
            // "Unlit" contains the substring "Lit" — exclude it explicitly.
            if (name.IndexOf("Unlit", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return false;
            return name.IndexOf("Lit", System.StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("Standard", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void DestroyImmediateSafe(Object target)
        {
            if (target == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(target);
            else
                Object.DestroyImmediate(target);
        }

        private void ReplaceMesh(ref Mesh slot, Mesh next, MeshFilter filter)
        {
            if (filter != null)
                filter.sharedMesh = next;

            if (slot != null && slot != next)
                DestroyMesh(slot);

            slot = next;
        }

        private void ReleaseMeshes()
        {
            DestroyMesh(_floorMesh);
            DestroyMesh(_wallsMesh);
            DestroyMesh(_neonMesh);
            _floorMesh = null;
            _wallsMesh = null;
            _neonMesh = null;
        }

        private void ReleaseMaterials()
        {
            DestroyAsset(_floorMat);
            DestroyAsset(_wallMat);
            DestroyAsset(_neonMat);
            _floorMat = null;
            _wallMat = null;
            _neonMat = null;

            if (_physicsMaterial != null)
            {
                DestroyAsset(_physicsMaterial);
                _physicsMaterial = null;
            }
        }

        private static void DestroyMesh(Mesh mesh)
        {
            if (mesh == null)
                return;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                DestroyImmediate(mesh);
                return;
            }
#endif
            Destroy(mesh);
        }

        private static void DestroyAsset(Object asset)
        {
            if (asset == null)
                return;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                DestroyImmediate(asset);
                return;
            }
#endif
            Destroy(asset);
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmos || !_hasBounds)
                return;

            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.35f);
            Gizmos.DrawWireCube(_outerBounds.center, _outerBounds.size);
            Gizmos.color = new Color(0.4f, 1f, 0.5f, 0.55f);
            Gizmos.DrawWireCube(_innerBounds.center, new Vector3(_innerBounds.size.x, 0.02f, _innerBounds.size.z));
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!isActiveAndEnabled)
                return;

            EditorApplication.delayCall += () =>
            {
                if (this == null)
                    return;
                Rebuild();
            };
        }
#endif
    }
}
