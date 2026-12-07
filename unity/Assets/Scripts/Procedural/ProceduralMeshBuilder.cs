using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlchemyForest.Procedural
{
    public sealed class ProceduralPartSpec
    {
        public string Name;
        public string ParentPath;
        public Mesh Mesh;
        public string MaterialKey;
        public Vector3 LocalPosition;
        public Quaternion LocalRotation = Quaternion.identity;
        public Vector3 LocalScale = Vector3.one;
        public bool CastShadows = true;
        public bool ReceiveShadows = true;
    }

    public sealed class ProceduralModelBlueprint
    {
        public string ModelName;
        public readonly List<ProceduralPartSpec> Parts = new List<ProceduralPartSpec>();

        public void AddEmptyNode(string name, string parentPath, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            Parts.Add(new ProceduralPartSpec
            {
                Name = name,
                ParentPath = parentPath,
                Mesh = null,
                MaterialKey = null,
                LocalPosition = localPos,
                LocalRotation = localRot,
                LocalScale = localScale
            });
        }

        public void AddPart(
            string name,
            string parentPath,
            Mesh mesh,
            string materialKey,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            bool castShadows = true,
            bool receiveShadows = true
        )
        {
            Parts.Add(new ProceduralPartSpec
            {
                Name = name,
                ParentPath = parentPath,
                Mesh = mesh,
                MaterialKey = materialKey,
                LocalPosition = localPos,
                LocalRotation = localRot,
                LocalScale = localScale,
                CastShadows = castShadows,
                ReceiveShadows = receiveShadows
            });
        }
    }

    public sealed class ProceduralMeshBuilder
    {
        private readonly List<Vector3> _verts = new List<Vector3>(512);
        private readonly List<Vector3> _normals = new List<Vector3>(512);
        private readonly List<Vector2> _uvs = new List<Vector2>(512);
        private readonly List<Color32> _colors = new List<Color32>(512);
        private readonly List<List<int>> _submeshes = new List<List<int>>();
        private readonly Stack<Matrix4x4> _matrixStack = new Stack<Matrix4x4>();
        private Matrix4x4 _currentMatrix = Matrix4x4.identity;
        private Matrix4x4 _currentNormalMatrix = Matrix4x4.identity;
        private bool _hasVertexColors;

        public int VertexCount => _verts.Count;

        public ProceduralMeshBuilder()
        {
            _submeshes.Add(new List<int>(1024));
        }

        public void PushTransform(Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            PushMatrix(Matrix4x4.TRS(localPos, localRot, localScale));
        }

        public void PushMatrix(Matrix4x4 localMatrix)
        {
            _matrixStack.Push(_currentMatrix);
            _currentMatrix = _currentMatrix * localMatrix;
            _currentNormalMatrix = ComputeNormalMatrix(_currentMatrix);
        }

        public void PopMatrix()
        {
            if (_matrixStack.Count > 0)
            {
                _currentMatrix = _matrixStack.Pop();
                _currentNormalMatrix = ComputeNormalMatrix(_currentMatrix);
            }
        }

        public Vector3 TransformPoint(Vector3 p)
        {
            return _currentMatrix.MultiplyPoint3x4(p);
        }

        public Vector3 TransformNormal(Vector3 n)
        {
            Vector3 tn = _currentNormalMatrix.MultiplyVector(n);
            float sq = tn.sqrMagnitude;
            return sq > 1e-12f ? tn / Mathf.Sqrt(sq) : Vector3.up;
        }

        public static Matrix4x4 ComputeNormalMatrix(Matrix4x4 m)
        {
            if (Mathf.Abs(m.determinant) > 1e-8f)
            {
                return m.inverse.transpose;
            }
            return Matrix4x4.identity;
        }

        private List<int> GetSubmeshList(int submesh)
        {
            if (submesh < 0) submesh = 0;
            while (_submeshes.Count <= submesh)
            {
                _submeshes.Add(new List<int>(256));
            }
            return _submeshes[submesh];
        }

        public int AddSmoothVertex(Vector3 p, Vector3 n, Vector2 uv, Color32? color = null)
        {
            if (color.HasValue)
            {
                _hasVertexColors = true;
            }
            int idx = _verts.Count;
            _verts.Add(TransformPoint(p));
            _normals.Add(TransformNormal(n));
            _uvs.Add(uv);
            _colors.Add(color.HasValue ? color.Value : new Color32(255, 255, 255, 255));
            return idx;
        }

        public void AddTriangleIndices(int i0, int i1, int i2, int submesh = 0)
        {
            List<int> list = GetSubmeshList(submesh);
            list.Add(i0);
            list.Add(i1);
            list.Add(i2);
        }

        public void AddFlatTriangle(
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector2 uv0,
            Vector2 uv1,
            Vector2 uv2,
            int submesh = 0,
            Color32? color = null
        )
        {
            Vector3 tp0 = TransformPoint(p0);
            Vector3 tp1 = TransformPoint(p1);
            Vector3 tp2 = TransformPoint(p2);
            Vector3 cross = Vector3.Cross(tp1 - tp0, tp2 - tp0);
            float sq = cross.sqrMagnitude;
            if (sq < 1e-12f)
            {
                return;
            }
            Vector3 n = cross / Mathf.Sqrt(sq);
            if (color.HasValue)
            {
                _hasVertexColors = true;
            }
            Color32 c = color.HasValue ? color.Value : new Color32(255, 255, 255, 255);
            int baseIdx = _verts.Count;
            _verts.Add(tp0);
            _verts.Add(tp1);
            _verts.Add(tp2);
            _normals.Add(n);
            _normals.Add(n);
            _normals.Add(n);
            _uvs.Add(uv0);
            _uvs.Add(uv1);
            _uvs.Add(uv2);
            _colors.Add(c);
            _colors.Add(c);
            _colors.Add(c);

            List<int> list = GetSubmeshList(submesh);
            list.Add(baseIdx);
            list.Add(baseIdx + 1);
            list.Add(baseIdx + 2);
        }

        public void AddFlatTriangleOutward(
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 interiorRef,
            Vector2 uv0,
            Vector2 uv1,
            Vector2 uv2,
            int submesh = 0,
            Color32? color = null
        )
        {
            Vector3 centroid = (p0 + p1 + p2) * (1.0f / 3.0f);
            Vector3 cross = Vector3.Cross(p1 - p0, p2 - p0);
            if (Vector3.Dot(cross, centroid - interiorRef) < 0.0f)
            {
                AddFlatTriangle(p0, p2, p1, uv0, uv2, uv1, submesh, color);
            }
            else
            {
                AddFlatTriangle(p0, p1, p2, uv0, uv1, uv2, submesh, color);
            }
        }

        public void AddFlatQuad(
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            Vector2 uv0,
            Vector2 uv1,
            Vector2 uv2,
            Vector2 uv3,
            int submesh = 0,
            Color32? color = null
        )
        {
            AddFlatTriangle(p0, p1, p2, uv0, uv1, uv2, submesh, color);
            AddFlatTriangle(p0, p2, p3, uv0, uv2, uv3, submesh, color);
        }

        public void AddFlatQuadOutward(
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            Vector3 interiorRef,
            Vector2 uv0,
            Vector2 uv1,
            Vector2 uv2,
            Vector2 uv3,
            int submesh = 0,
            Color32? color = null
        )
        {
            AddFlatTriangleOutward(p0, p1, p2, interiorRef, uv0, uv1, uv2, submesh, color);
            AddFlatTriangleOutward(p0, p2, p3, interiorRef, uv0, uv2, uv3, submesh, color);
        }

        public Mesh BuildMesh(string meshName)
        {
            Mesh mesh = new Mesh();
            mesh.name = string.IsNullOrEmpty(meshName) ? "ProceduralMesh" : meshName;
            if (_verts.Count == 0)
            {
                return mesh;
            }

            Vector3[] verts = _verts.ToArray();
            Vector3[] normals = _normals.ToArray();
            Vector2[] uvs = _uvs.ToArray();
            for (int i = 0; i < normals.Length; i++)
            {
                float sq = normals[i].sqrMagnitude;
                normals[i] = sq > 1e-12f ? normals[i] / Mathf.Sqrt(sq) : Vector3.up;
            }

            List<List<int>> nonEmptySubmeshes = new List<List<int>>();
            for (int s = 0; s < _submeshes.Count; s++)
            {
                if (_submeshes[s].Count > 0)
                {
                    nonEmptySubmeshes.Add(_submeshes[s]);
                }
            }
            if (nonEmptySubmeshes.Count == 0)
            {
                nonEmptySubmeshes.Add(new List<int>());
            }

            Vector4[] tangents = ComputeManualTangents(verts, normals, uvs, nonEmptySubmeshes);

            mesh.indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.tangents = tangents;
            if (_hasVertexColors)
            {
                mesh.colors32 = _colors.ToArray();
            }

            mesh.subMeshCount = nonEmptySubmeshes.Count;
            for (int s = 0; s < nonEmptySubmeshes.Count; s++)
            {
                mesh.SetTriangles(nonEmptySubmeshes[s], s, false);
            }
            mesh.bounds = ComputeManualBounds(verts);
            return mesh;
        }

        public static void ApplyManualNormalsAndTangents(
            Vector3[] verts,
            Vector2[] uvs,
            int[] tris,
            out Vector3[] normals,
            out Vector4[] tangents,
            bool flatPerTriangle = false
        )
        {
            int vCount = verts != null ? verts.Length : 0;
            normals = new Vector3[vCount];
            if (vCount == 0 || tris == null)
            {
                tangents = new Vector4[vCount];
                return;
            }

            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                int i0 = tris[i];
                int i1 = tris[i + 1];
                int i2 = tris[i + 2];
                if (i0 < 0 || i0 >= vCount || i1 < 0 || i1 >= vCount || i2 < 0 || i2 >= vCount)
                {
                    continue;
                }
                Vector3 faceCross = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                if (flatPerTriangle)
                {
                    float sq = faceCross.sqrMagnitude;
                    Vector3 n = sq > 1e-12f ? faceCross / Mathf.Sqrt(sq) : Vector3.up;
                    normals[i0] = n;
                    normals[i1] = n;
                    normals[i2] = n;
                }
                else
                {
                    normals[i0] += faceCross;
                    normals[i1] += faceCross;
                    normals[i2] += faceCross;
                }
            }

            for (int i = 0; i < vCount; i++)
            {
                float sq = normals[i].sqrMagnitude;
                normals[i] = sq > 1e-12f ? normals[i] / Mathf.Sqrt(sq) : Vector3.up;
            }

            List<List<int>> submeshes = new List<List<int>>(1) { new List<int>(tris) };
            tangents = ComputeManualTangents(verts, normals, uvs, submeshes);
        }

        public static Vector4[] ComputeManualTangents(
            Vector3[] verts,
            Vector3[] normals,
            Vector2[] uvs,
            List<List<int>> submeshes
        )
        {
            int vCount = verts != null ? verts.Length : 0;
            Vector4[] tangents = new Vector4[vCount];
            if (vCount == 0)
            {
                return tangents;
            }

            Vector3[] tan1 = new Vector3[vCount];
            Vector3[] tan2 = new Vector3[vCount];
            bool hasUvs = uvs != null && uvs.Length == vCount;

            if (hasUvs && submeshes != null)
            {
                for (int s = 0; s < submeshes.Count; s++)
                {
                    List<int> tris = submeshes[s];
                    if (tris == null) continue;
                    for (int i = 0; i + 2 < tris.Count; i += 3)
                    {
                        int i0 = tris[i];
                        int i1 = tris[i + 1];
                        int i2 = tris[i + 2];
                        if (i0 < 0 || i0 >= vCount || i1 < 0 || i1 >= vCount || i2 < 0 || i2 >= vCount)
                        {
                            continue;
                        }
                        Vector3 v0 = verts[i0];
                        Vector3 v1 = verts[i1];
                        Vector3 v2 = verts[i2];
                        Vector2 w0 = uvs[i0];
                        Vector2 w1 = uvs[i1];
                        Vector2 w2 = uvs[i2];

                        float x1 = v1.x - v0.x;
                        float x2 = v2.x - v0.x;
                        float y1 = v1.y - v0.y;
                        float y2 = v2.y - v0.y;
                        float z1 = v1.z - v0.z;
                        float z2 = v2.z - v0.z;

                        float s1 = w1.x - w0.x;
                        float s2 = w2.x - w0.x;
                        float t1 = w1.y - w0.y;
                        float t2 = w2.y - w0.y;

                        float det = s1 * t2 - s2 * t1;
                        if (Mathf.Abs(det) < 1e-8f)
                        {
                            continue;
                        }
                        float r = 1.0f / det;
                        Vector3 sdir = new Vector3((t2 * x1 - t1 * x2) * r, (t2 * y1 - t1 * y2) * r, (t2 * z1 - t1 * z2) * r);
                        Vector3 tdir = new Vector3((s1 * x2 - s2 * x1) * r, (s1 * y2 - s2 * y1) * r, (s1 * z2 - s2 * z1) * r);

                        tan1[i0] += sdir;
                        tan1[i1] += sdir;
                        tan1[i2] += sdir;

                        tan2[i0] += tdir;
                        tan2[i1] += tdir;
                        tan2[i2] += tdir;
                    }
                }
            }

            for (int i = 0; i < vCount; i++)
            {
                Vector3 n = normals != null && i < normals.Length ? normals[i] : Vector3.up;
                float nSq = n.sqrMagnitude;
                n = nSq > 1e-12f ? n / Mathf.Sqrt(nSq) : Vector3.up;

                Vector3 t = tan1[i];
                Vector3 ortho = t - n * Vector3.Dot(n, t);
                float oSq = ortho.sqrMagnitude;
                Vector3 tangent;
                if (oSq > 1e-8f)
                {
                    tangent = ortho / Mathf.Sqrt(oSq);
                }
                else
                {
                    Vector3 axis = Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.forward;
                    tangent = Vector3.Cross(axis, n).normalized;
                }

                float w = Vector3.Dot(Vector3.Cross(n, tangent), tan2[i]) < 0.0f ? -1.0f : 1.0f;
                tangents[i] = new Vector4(tangent.x, tangent.y, tangent.z, w);
            }

            return tangents;
        }

        public static Bounds ComputeManualBounds(Vector3[] verts)
        {
            if (verts == null || verts.Length == 0)
            {
                return new Bounds(Vector3.zero, Vector3.zero);
            }
            Vector3 min = verts[0];
            Vector3 max = verts[0];
            for (int i = 1; i < verts.Length; i++)
            {
                Vector3 p = verts[i];
                if (p.x < min.x) min.x = p.x;
                if (p.y < min.y) min.y = p.y;
                if (p.z < min.z) min.z = p.z;
                if (p.x > max.x) max.x = p.x;
                if (p.y > max.y) max.y = p.y;
                if (p.z > max.z) max.z = p.z;
            }
            return new Bounds((min + max) * 0.5f, max - min);
        }
    }
}
