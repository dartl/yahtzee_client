using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Yahtzee.Core
{
        /// <summary>
        /// Authored D6 from Resources/Dice/Die_D6: rounded cube, circular inset pips,
        /// three material slots (body / pips / ace) so skins can recolor the one-pip.
        /// Authored FBX preferred; scoring uses <see cref="DiceRoller.FaceNormal"/> so top pips match.
        /// Physics stays on a BoxCollider — a mesh collider made throws hang.
        /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProceduralDiceVisual : MonoBehaviour
    {
        private static Material _bodyMat;
        private static Material _pipMat;
        private static Material _acePipMat;
        private static Mesh _dieMesh;

        public static void EnsureOn(GameObject die)
        {
            if (die == null)
                return;

            var visual = die.GetComponent<ProceduralDiceVisual>();
            if (visual == null)
                visual = die.AddComponent<ProceduralDiceVisual>();
            visual.Apply();
            EnsureBoxCollider(die);
        }

        public static void EnsureBoxCollider(GameObject die)
        {
            if (die == null)
                return;

            var meshes = die.GetComponents<MeshCollider>();
            for (var i = 0; i < meshes.Length; i++)
            {
                if (meshes[i] != null)
                    DestroySafe(meshes[i]);
            }

            var box = die.GetComponent<BoxCollider>();
            if (box == null)
                box = die.AddComponent<BoxCollider>();
            box.size = Vector3.one;
            box.center = Vector3.zero;
            box.enabled = true;
        }

        public void Apply()
        {
            EnsureMaterials();
            EnsureDieMesh();

            var filter = GetComponent<MeshFilter>();
            if (filter == null)
                filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = _dieMesh;

            var renderer = GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { _bodyMat, _pipMat, _acePipMat };
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;

            StripLegacyChildren();
        }

        public static void SetColors(Color body, Color pip)
        {
            EnsureMaterials();
            body.a = 1f;
            pip.a = 1f;
            var smooth = BoardSkinConfig.Active.diceSmoothness;
            PaintOpaque(_bodyMat, body, smooth, 0.04f, false, Color.black, 0f);
            PaintOpaque(_pipMat, pip, 0.35f, 0.02f, false, Color.black, 0f);
            var ace = BoardSkinConfig.Active.redAcePip ? BoardSkinConfig.Active.dicePipAce : pip;
            PaintOpaque(_acePipMat, ace, 0.4f, 0.02f, false, Color.black, 0f);
        }

        private void StripLegacyChildren()
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name.StartsWith("Face_") || child.name.StartsWith("Pip_"))
                    DestroySafe(child.gameObject);
            }
        }

        private static void EnsureMaterials()
        {
            var board = BoardSkinConfig.Active;
            if (_bodyMat == null)
                _bodyMat = CreateLit("DieBodyMat", board.diceBody, board.diceSmoothness, 0.04f, false, Color.black, 0f);
            else
                PaintOpaque(_bodyMat, board.diceBody, board.diceSmoothness, 0.04f, false, Color.black, 0f);

            if (_pipMat == null)
                _pipMat = CreateLit("DiePipMat", board.dicePips, 0.35f, 0.02f, false, Color.black, 0f);
            else
                PaintOpaque(_pipMat, board.dicePips, 0.35f, 0.02f, false, Color.black, 0f);

            if (_acePipMat == null)
                _acePipMat = CreateLit("DieAcePipMat", board.dicePipAce, 0.4f, 0.02f, false, Color.black, 0f);
            else
            {
                var ace = board.redAcePip ? board.dicePipAce : board.dicePips;
                PaintOpaque(_acePipMat, ace, 0.4f, 0.02f, false, Color.black, 0f);
            }
        }

        private static void EnsureDieMesh()
        {
            if (_dieMesh != null)
                return;

            _dieMesh = LoadAuthoredDie();
            if (_dieMesh != null)
            {
                // FBX keeps the nicer look; FaceNormal remaps 3↔4 so scoring matches the top pips.
                DiceRoller.UseAuthoredFaceMap = true;
                return;
            }

            DiceRoller.UseAuthoredFaceMap = false;
            _dieMesh = DieMeshBuilder.Build();
            _dieMesh.name = "Die_D6_Procedural";
            _dieMesh.hideFlags = HideFlags.HideAndDontSave;
        }

        private static Mesh LoadAuthoredDie()
        {
            var model = Resources.Load<GameObject>("Dice/Die_D6");
            if (model == null)
                return null;

            var filter = model.GetComponentInChildren<MeshFilter>(true);
            var source = filter != null ? filter.sharedMesh : null;
            if (source == null || source.subMeshCount < 3)
                return null;

            return source;
        }

        /// <summary>Drop cached mesh so the next EnsureOn rebuilds (e.g. after regenerating assets).</summary>
        public static void InvalidateMeshCache()
        {
            _dieMesh = null;
            DiceRoller.UseAuthoredFaceMap = false;
        }

        private static Material CreateLit(
            string name,
            Color color,
            float smoothness,
            float metallic,
            bool emission,
            Color emissionColor,
            float emissionIntensity)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");

            var mat = new Material(shader) { name = name };
            PaintOpaque(mat, color, smoothness, metallic, emission, emissionColor, emissionIntensity);
            return mat;
        }

        private static void PaintOpaque(
            Material mat,
            Color color,
            float smoothness,
            float metallic,
            bool emission,
            Color emissionColor,
            float emissionIntensity)
        {
            if (mat == null)
                return;

            color.a = 1f;
            mat.color = color;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", metallic);

            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 0f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = (int)RenderQueue.Geometry;

            if (!emission)
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", Color.black);
                return;
            }

            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emissionColor * emissionIntensity);
        }

        private static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null)
                return;
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }

        /// <summary>
        /// Fallback when Resources/Dice/Die_D6 is missing. Square inset pips, same face axes:
        /// +Y=1, −Y=6, +Z=2, −Z=5, +X=3, −X=4.
        /// </summary>
        private sealed class DieMeshBuilder
        {
            private const float Bevel = 0.035f;
            private const float PipInset = 0.06f;
            private const float PipDepth = 0.02f;
            private const int Segments = 3;
            private const int Body = 0;
            private const int Pips = 1;
            private const int Ace = 2;

            private static float Inner => 0.5f - Bevel;

            private readonly List<Vector3> _positions = new List<Vector3>(640);
            private readonly List<Vector3> _normals = new List<Vector3>(640);
            private readonly List<Vector2> _uvs = new List<Vector2>(640);
            private readonly List<int>[] _tris =
            {
                new List<int>(900),
                new List<int>(120),
                new List<int>(12)
            };

            private readonly Dictionary<WeldKey, int> _weld = new Dictionary<WeldKey, int>(640);

            public static Mesh Build()
            {
                var builder = new DieMeshBuilder();
                builder.BuildFaces();
                builder.BuildEdges();
                builder.BuildCorners();
                return builder.ToMesh();
            }

            private void BuildFaces()
            {
                for (var value = 1; value <= 6; value++)
                {
                    var normal = DiceRoller.LocalFaceNormals[value];
                    Tangents(normal, out var right, out var up);
                    var stations = Stations();
                    for (var row = 0; row < 3; row++)
                    {
                        for (var col = 0; col < 3; col++)
                        {
                            var u0 = stations[col];
                            var u1 = stations[col + 1];
                            var v0 = stations[row];
                            var v1 = stations[row + 1];
                            if (IsPip(value, col, row))
                                AddPip(value, normal, right, up, col, row, u0, u1, v0, v1);
                            else
                                AddFaceQuad(normal, right, up, u0, v0, u1, v1, normal, Body);
                        }
                    }
                }
            }

            private void AddPip(
                int value,
                Vector3 normal,
                Vector3 right,
                Vector3 up,
                int col,
                int row,
                float u0,
                float u1,
                float v0,
                float v1)
            {
                var ou0 = OrigEdge(col);
                var ou1 = OrigEdge(col + 1);
                var ov0 = OrigEdge(row);
                var ov1 = OrigEdge(row + 1);
                var pu0 = Mathf.Max(u0, ou0 + PipInset);
                var pu1 = Mathf.Min(u1, ou1 - PipInset);
                var pv0 = Mathf.Max(v0, ov0 + PipInset);
                var pv1 = Mathf.Min(v1, ov1 - PipInset);

                // Trapezoids: the cell's outer edge matches the bevel, the inner edge matches the pip.
                AddParamQuad(normal, right, up, u0, v1, u1, v1, pu1, pv1, pu0, pv1);
                AddParamQuad(normal, right, up, u0, v0, pu0, pv0, pu1, pv0, u1, v0);
                AddParamQuad(normal, right, up, u0, v0, u0, v1, pu0, pv1, pu0, pv0);
                AddParamQuad(normal, right, up, pu1, pv0, pu1, pv1, u1, v1, u1, v0);

                var slot = value == 1 ? Ace : Pips;
                AddCap(normal, right, up, pu0, pv0, pu1, pv1, slot);
                AddWall(normal, right, up, pu0, pv0, pu1, pv0, up);
                AddWall(normal, right, up, pu1, pv1, pu0, pv1, -up);
                AddWall(normal, right, up, pu0, pv1, pu0, pv0, right);
                AddWall(normal, right, up, pu1, pv0, pu1, pv1, -right);
            }

            private void AddCap(
                Vector3 normal,
                Vector3 right,
                Vector3 up,
                float u0,
                float v0,
                float u1,
                float v1,
                int slot)
            {
                var depth = -normal * PipDepth;
                AddQuad(
                    OnFace(normal, right, up, u0, v0) + depth,
                    OnFace(normal, right, up, u1, v0) + depth,
                    OnFace(normal, right, up, u1, v1) + depth,
                    OnFace(normal, right, up, u0, v1) + depth,
                    normal, normal, normal, normal,
                    slot);
            }

            private void AddWall(
                Vector3 normal,
                Vector3 right,
                Vector3 up,
                float u0,
                float v0,
                float u1,
                float v1,
                Vector3 outward)
            {
                var depth = -normal * PipDepth;
                var a = OnFace(normal, right, up, u0, v0);
                var b = OnFace(normal, right, up, u1, v1);
                AddQuad(a, b, b + depth, a + depth, outward, outward, outward, outward, Body);
            }

            private void AddParamQuad(
                Vector3 normal,
                Vector3 right,
                Vector3 up,
                float u0,
                float v0,
                float u1,
                float v1,
                float u2,
                float v2,
                float u3,
                float v3)
            {
                AddQuad(
                    OnFace(normal, right, up, u0, v0),
                    OnFace(normal, right, up, u1, v1),
                    OnFace(normal, right, up, u2, v2),
                    OnFace(normal, right, up, u3, v3),
                    normal, normal, normal, normal,
                    Body);
            }

            private void AddFaceQuad(
                Vector3 normal,
                Vector3 right,
                Vector3 up,
                float u0,
                float v0,
                float u1,
                float v1,
                Vector3 faceNormal,
                int slot)
            {
                AddQuad(
                    OnFace(normal, right, up, u0, v0),
                    OnFace(normal, right, up, u1, v0),
                    OnFace(normal, right, up, u1, v1),
                    OnFace(normal, right, up, u0, v1),
                    faceNormal, faceNormal, faceNormal, faceNormal,
                    slot);
            }

            private void BuildEdges()
            {
                for (var vary = 0; vary < 3; vary++)
                {
                    var axisA = (vary + 1) % 3;
                    var axisB = (vary + 2) % 3;
                    for (var signA = -1; signA <= 1; signA += 2)
                    {
                        for (var signB = -1; signB <= 1; signB += 2)
                            AddEdge(vary, axisA, signA, axisB, signB);
                    }
                }
            }

            private void AddEdge(int vary, int axisA, int signA, int axisB, int signB)
            {
                var stations = Stations();
                for (var s = 0; s < stations.Length - 1; s++)
                {
                    for (var step = 0; step < Segments; step++)
                    {
                        var a0 = step * (Mathf.PI * 0.5f) / Segments;
                        var a1 = (step + 1) * (Mathf.PI * 0.5f) / Segments;
                        AddQuad(
                            EdgePoint(vary, axisA, signA, axisB, signB, stations[s], a0),
                            EdgePoint(vary, axisA, signA, axisB, signB, stations[s + 1], a0),
                            EdgePoint(vary, axisA, signA, axisB, signB, stations[s + 1], a1),
                            EdgePoint(vary, axisA, signA, axisB, signB, stations[s], a1),
                            EdgeNormal(axisA, signA, axisB, signB, a0),
                            EdgeNormal(axisA, signA, axisB, signB, a0),
                            EdgeNormal(axisA, signA, axisB, signB, a1),
                            EdgeNormal(axisA, signA, axisB, signB, a1),
                            Body);
                    }
                }
            }

            private void BuildCorners()
            {
                for (var sx = -1; sx <= 1; sx += 2)
                {
                    for (var sy = -1; sy <= 1; sy += 2)
                    {
                        for (var sz = -1; sz <= 1; sz += 2)
                            AddCorner(sx, sy, sz);
                    }
                }
            }

            private void AddCorner(int sx, int sy, int sz)
            {
                var signs = new[] { sx, sy, sz };
                var loop = new List<Vector3>(12);
                var loopN = new List<Vector3>(12);
                for (var start = 0; start < 3; start++)
                {
                    var axisA = start;
                    var axisB = (start + 1) % 3;
                    var vary = (start + 2) % 3;
                    var from = start == 0 ? 0 : 1;
                    var to = start == 2 ? Segments - 1 : Segments;
                    for (var step = from; step <= to; step++)
                    {
                        var angle = step * (Mathf.PI * 0.5f) / Segments;
                        loop.Add(EdgePoint(vary, axisA, signs[axisA], axisB, signs[axisB], signs[vary] * Inner, angle));
                        loopN.Add(EdgeNormal(axisA, signs[axisA], axisB, signs[axisB], angle));
                    }
                }

                var diagonal = new Vector3(sx, sy, sz);
                var centerN = diagonal.normalized;
                var center = diagonal * Inner + centerN * Bevel;
                var centerIndex = Vert(center, centerN);
                for (var i = 0; i < loop.Count; i++)
                {
                    var next = (i + 1) % loop.Count;
                    if ((loop[next] - loop[i]).sqrMagnitude < 1e-10f)
                        continue;

                    var a = Vert(loop[i], loopN[i]);
                    var b = Vert(loop[next], loopN[next]);
                    var cross = Vector3.Cross(loop[i] - center, loop[next] - center);
                    if (Vector3.Dot(cross, centerN) >= 0f)
                        AddTri(centerIndex, a, b, Body);
                    else
                        AddTri(centerIndex, b, a, Body);
                }
            }

            private Mesh ToMesh()
            {
                var mesh = new Mesh();
                mesh.SetVertices(_positions);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uvs);
                mesh.subMeshCount = 3;
                for (var slot = 0; slot < 3; slot++)
                    mesh.SetTriangles(_tris[slot], slot);
                mesh.RecalculateBounds();
                return mesh;
            }

            private void AddQuad(
                Vector3 p0,
                Vector3 p1,
                Vector3 p2,
                Vector3 p3,
                Vector3 n0,
                Vector3 n1,
                Vector3 n2,
                Vector3 n3,
                int slot)
            {
                var cross = Vector3.Cross(p1 - p0, p2 - p1);
                var desired = n0 + n1 + n2 + n3;
                if (Vector3.Dot(cross, desired) >= 0f)
                {
                    AddTri(Vert(p0, n0), Vert(p1, n1), Vert(p2, n2), slot);
                    AddTri(Vert(p0, n0), Vert(p2, n2), Vert(p3, n3), slot);
                }
                else
                {
                    AddTri(Vert(p0, n0), Vert(p2, n2), Vert(p1, n1), slot);
                    AddTri(Vert(p0, n0), Vert(p3, n3), Vert(p2, n2), slot);
                }
            }

            private void AddTri(int a, int b, int c, int slot)
            {
                _tris[slot].Add(a);
                _tris[slot].Add(b);
                _tris[slot].Add(c);
            }

            private int Vert(Vector3 position, Vector3 normal)
            {
                normal = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
                var key = new WeldKey(position, normal);
                if (_weld.TryGetValue(key, out var index))
                    return index;

                index = _positions.Count;
                _positions.Add(position);
                _normals.Add(normal);
                _uvs.Add(new Vector2(position.x + 0.5f, position.z + 0.5f));
                _weld.Add(key, index);
                return index;
            }

            private static Vector3 OnFace(Vector3 normal, Vector3 right, Vector3 up, float u, float v)
            {
                return normal * 0.5f + right * u + up * v;
            }

            private static Vector3 EdgePoint(int vary, int axisA, int signA, int axisB, int signB, float along, float angle)
            {
                var p = Vector3.zero;
                SetAxis(ref p, vary, along);
                SetAxis(ref p, axisA, signA * (Inner + Mathf.Cos(angle) * Bevel));
                SetAxis(ref p, axisB, signB * (Inner + Mathf.Sin(angle) * Bevel));
                return p;
            }

            private static Vector3 EdgeNormal(int axisA, int signA, int axisB, int signB, float angle)
            {
                var n = Vector3.zero;
                SetAxis(ref n, axisA, signA * Mathf.Cos(angle));
                SetAxis(ref n, axisB, signB * Mathf.Sin(angle));
                return n.normalized;
            }

            private static float[] Stations()
            {
                const float third = 1f / 6f;
                return new[] { -Inner, -third, third, Inner };
            }

            private static float OrigEdge(int index)
            {
                if (index <= 0)
                    return -0.5f;
                if (index >= 3)
                    return 0.5f;
                return (index - 1.5f) / 3f;
            }

            private static bool IsPip(int value, int col, int row)
            {
                switch (value)
                {
                    case 1: return col == 1 && row == 1;
                    case 2: return (col == 0 && row == 2) || (col == 2 && row == 0);
                    case 3: return (col == 0 && row == 2) || (col == 1 && row == 1) || (col == 2 && row == 0);
                    case 4: return (col == 0 || col == 2) && (row == 0 || row == 2);
                    case 5: return IsPip(4, col, row) || (col == 1 && row == 1);
                    default: return (col == 0 || col == 2) && row >= 0 && row <= 2;
                }
            }

            private static void Tangents(Vector3 normal, out Vector3 right, out Vector3 up)
            {
                var n = normal.normalized;
                var hint = Mathf.Abs(Vector3.Dot(n, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
                right = Vector3.Cross(hint, n).normalized;
                up = Vector3.Cross(n, right).normalized;
            }

            private static void SetAxis(ref Vector3 value, int axis, float component)
            {
                if (axis == 0)
                    value.x = component;
                else if (axis == 1)
                    value.y = component;
                else
                    value.z = component;
            }

            private readonly struct WeldKey : IEquatable<WeldKey>
            {
                private readonly int _px;
                private readonly int _py;
                private readonly int _pz;
                private readonly int _nx;
                private readonly int _ny;
                private readonly int _nz;

                public WeldKey(Vector3 position, Vector3 normal)
                {
                    _px = Mathf.RoundToInt(position.x * 10000f);
                    _py = Mathf.RoundToInt(position.y * 10000f);
                    _pz = Mathf.RoundToInt(position.z * 10000f);
                    _nx = Mathf.RoundToInt(normal.x * 4f);
                    _ny = Mathf.RoundToInt(normal.y * 4f);
                    _nz = Mathf.RoundToInt(normal.z * 4f);
                }

                public bool Equals(WeldKey other)
                {
                    return _px == other._px && _py == other._py && _pz == other._pz
                           && _nx == other._nx && _ny == other._ny && _nz == other._nz;
                }

                public override bool Equals(object obj)
                {
                    return obj is WeldKey other && Equals(other);
                }

                public override int GetHashCode()
                {
                    return HashCode.Combine(_px, _py, _pz, _nx, _ny, _nz);
                }
            }
        }
    }
}
