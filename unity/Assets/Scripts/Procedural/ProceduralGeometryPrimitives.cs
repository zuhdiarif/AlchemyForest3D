using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyForest.Procedural
{
    public static class ProceduralGeometryPrimitives
    {
        public static Vector2 RemapUv(Vector2 uv, Rect? rect)
        {
            if (!rect.HasValue)
            {
                return uv;
            }
            Rect r = rect.Value;
            return new Vector2(r.x + uv.x * r.width, r.y + uv.y * r.height);
        }

        public static void AddQuad(
            ProceduralMeshBuilder builder,
            float width = 1.0f,
            float height = 1.0f,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;
            Vector3 v0 = new Vector3(-hw, -hh, 0.0f);
            Vector3 v1 = new Vector3(-hw, hh, 0.0f);
            Vector3 v2 = new Vector3(hw, hh, 0.0f);
            Vector3 v3 = new Vector3(hw, -hh, 0.0f);
            builder.AddFlatQuad(
                v0, v1, v2, v3,
                RemapUv(new Vector2(0.0f, 0.0f), uvRect),
                RemapUv(new Vector2(0.0f, 1.0f), uvRect),
                RemapUv(new Vector2(1.0f, 1.0f), uvRect),
                RemapUv(new Vector2(1.0f, 0.0f), uvRect),
                submesh
            );
        }

        public static void AddBox(
            ProceduralMeshBuilder builder,
            Vector3 center,
            Vector3 size,
            int submesh = 0,
            Rect? uvRect = null,
            Color32? color = null
        )
        {
            Vector3 h = size * 0.5f;
            Vector3 p000 = center + new Vector3(-h.x, -h.y, -h.z);
            Vector3 p100 = center + new Vector3(h.x, -h.y, -h.z);
            Vector3 p110 = center + new Vector3(h.x, h.y, -h.z);
            Vector3 p010 = center + new Vector3(-h.x, h.y, -h.z);
            Vector3 p001 = center + new Vector3(-h.x, -h.y, h.z);
            Vector3 p101 = center + new Vector3(h.x, -h.y, h.z);
            Vector3 p111 = center + new Vector3(h.x, h.y, h.z);
            Vector3 p011 = center + new Vector3(-h.x, h.y, h.z);

            Vector2 u00 = RemapUv(new Vector2(0.0f, 0.0f), uvRect);
            Vector2 u01 = RemapUv(new Vector2(0.0f, 1.0f), uvRect);
            Vector2 u11 = RemapUv(new Vector2(1.0f, 1.0f), uvRect);
            Vector2 u10 = RemapUv(new Vector2(1.0f, 0.0f), uvRect);

            builder.AddFlatQuadOutward(p000, p010, p110, p100, center, u00, u01, u11, u10, submesh, color);
            builder.AddFlatQuadOutward(p101, p111, p011, p001, center, u00, u01, u11, u10, submesh, color);
            builder.AddFlatQuadOutward(p001, p011, p010, p000, center, u00, u01, u11, u10, submesh, color);
            builder.AddFlatQuadOutward(p100, p110, p111, p101, center, u00, u01, u11, u10, submesh, color);
            builder.AddFlatQuadOutward(p010, p011, p111, p110, center, u00, u01, u11, u10, submesh, color);
            builder.AddFlatQuadOutward(p001, p000, p100, p101, center, u00, u01, u11, u10, submesh, color);
        }

        public static void AddBeveledBox(
            ProceduralMeshBuilder builder,
            Vector3 center,
            Vector3 size,
            float bevel,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            float hx = Mathf.Max(0.002f, size.x * 0.5f);
            float hy = Mathf.Max(0.002f, size.y * 0.5f);
            float hz = Mathf.Max(0.002f, size.z * 0.5f);
            float b = Mathf.Clamp(bevel, 0.0f, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.45f);
            if (b < 1e-4f)
            {
                AddBox(builder, center, size, submesh, uvRect);
                return;
            }

            float ix = hx - b;
            float iy = hy - b;
            float iz = hz - b;

            Vector2 u00 = RemapUv(new Vector2(0.0f, 0.0f), uvRect);
            Vector2 u01 = RemapUv(new Vector2(0.0f, 1.0f), uvRect);
            Vector2 u11 = RemapUv(new Vector2(1.0f, 1.0f), uvRect);
            Vector2 u10 = RemapUv(new Vector2(1.0f, 0.0f), uvRect);

            Vector3 px00 = center + new Vector3(hx, -iy, -iz);
            Vector3 px01 = center + new Vector3(hx, -iy, iz);
            Vector3 px11 = center + new Vector3(hx, iy, iz);
            Vector3 px10 = center + new Vector3(hx, iy, -iz);
            builder.AddFlatQuadOutward(px00, px10, px11, px01, center, u00, u01, u11, u10, submesh);

            Vector3 nx00 = center + new Vector3(-hx, -iy, -iz);
            Vector3 nx01 = center + new Vector3(-hx, -iy, iz);
            Vector3 nx11 = center + new Vector3(-hx, iy, iz);
            Vector3 nx10 = center + new Vector3(-hx, iy, -iz);
            builder.AddFlatQuadOutward(nx01, nx11, nx10, nx00, center, u00, u01, u11, u10, submesh);

            Vector3 py00 = center + new Vector3(-ix, hy, -iz);
            Vector3 py01 = center + new Vector3(-ix, hy, iz);
            Vector3 py11 = center + new Vector3(ix, hy, iz);
            Vector3 py10 = center + new Vector3(ix, hy, -iz);
            builder.AddFlatQuadOutward(py00, py01, py11, py10, center, u00, u01, u11, u10, submesh);

            Vector3 ny00 = center + new Vector3(-ix, -hy, -iz);
            Vector3 ny01 = center + new Vector3(-ix, -hy, iz);
            Vector3 ny11 = center + new Vector3(ix, -hy, iz);
            Vector3 ny10 = center + new Vector3(ix, -hy, -iz);
            builder.AddFlatQuadOutward(ny01, ny00, ny10, ny11, center, u00, u01, u11, u10, submesh);

            Vector3 pz00 = center + new Vector3(-ix, -iy, hz);
            Vector3 pz01 = center + new Vector3(-ix, iy, hz);
            Vector3 pz11 = center + new Vector3(ix, iy, hz);
            Vector3 pz10 = center + new Vector3(ix, -iy, hz);
            builder.AddFlatQuadOutward(pz10, pz11, pz01, pz00, center, u00, u01, u11, u10, submesh);

            Vector3 nz00 = center + new Vector3(-ix, -iy, -hz);
            Vector3 nz01 = center + new Vector3(-ix, iy, -hz);
            Vector3 nz11 = center + new Vector3(ix, iy, -hz);
            Vector3 nz10 = center + new Vector3(ix, -iy, -hz);
            builder.AddFlatQuadOutward(nz00, nz01, nz11, nz10, center, u00, u01, u11, u10, submesh);

            builder.AddFlatQuadOutward(py01, pz01, pz11, py11, center, u00, u01, u11, u10, submesh);
            builder.AddFlatQuadOutward(py10, nz11, nz01, py00, center, u00, u01, u11, u10, submesh);
            builder.AddFlatQuadOutward(ny11, pz10, pz00, ny01, center, u00, u01, u11, u10, submesh);
            builder.AddFlatQuadOutward(ny00, nz00, nz10, ny10, center, u00, u01, u11, u10, submesh);

            builder.AddFlatQuadOutward(px11, pz11, pz10, px01, center, u00, u01, u11, u10, submesh);
            builder.AddFlatQuadOutward(px00, nz10, nz11, px10, center, u00, u01, u11, u10, submesh);
            builder.AddFlatQuadOutward(nx01, pz00, pz01, nx11, center, u00, u01, u11, u10, submesh);
            builder.AddFlatQuadOutward(nx10, nz01, nz00, nx00, center, u00, u01, u11, u10, submesh);

            builder.AddFlatQuadOutward(px10, py10, py11, px11, center, u00, u01, u11, u10, submesh);
            builder.AddFlatQuadOutward(px01, ny11, ny10, px00, center, u00, u01, u11, u10, submesh);
            builder.AddFlatQuadOutward(nx11, py01, py00, nx10, center, u00, u01, u11, u10, submesh);
            builder.AddFlatQuadOutward(nx00, ny00, ny01, nx01, center, u00, u01, u11, u10, submesh);

            builder.AddFlatTriangleOutward(px11, py11, pz11, center, u00, u01, u10, submesh);
            builder.AddFlatTriangleOutward(px10, pz10, py10, center, u00, u01, u10, submesh);
            builder.AddFlatTriangleOutward(px10, nz11, py10, center, u00, u01, u10, submesh);
            builder.AddFlatTriangleOutward(px01, pz10, ny11, center, u00, u01, u10, submesh);
            builder.AddFlatTriangleOutward(px00, ny10, nz10, center, u00, u01, u10, submesh);
            builder.AddFlatTriangleOutward(nx11, pz01, py01, center, u00, u01, u10, submesh);
            builder.AddFlatTriangleOutward(nx10, py00, nz01, center, u00, u01, u10, submesh);
            builder.AddFlatTriangleOutward(nx01, ny01, pz00, center, u00, u01, u10, submesh);
            builder.AddFlatTriangleOutward(nx00, nz00, ny00, center, u00, u01, u10, submesh);
        }

        public static void AddPrism(
            ProceduralMeshBuilder builder,
            Vector3 bottomCenter,
            float radiusBottom,
            float radiusTop,
            float height,
            int sides,
            bool flatShaded = true,
            bool capBottom = true,
            bool capTop = true,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            sides = Mathf.Max(3, sides);
            Vector2[] profile;
            if (capBottom && capTop)
            {
                profile = new Vector2[4];
                profile[0] = new Vector2(0.0f, bottomCenter.y);
                profile[1] = new Vector2(radiusBottom, bottomCenter.y);
                profile[2] = new Vector2(radiusTop, bottomCenter.y + height);
                profile[3] = new Vector2(0.0f, bottomCenter.y + height);
            }
            else if (capBottom)
            {
                profile = new Vector2[3];
                profile[0] = new Vector2(0.0f, bottomCenter.y);
                profile[1] = new Vector2(radiusBottom, bottomCenter.y);
                profile[2] = new Vector2(radiusTop, bottomCenter.y + height);
            }
            else if (capTop)
            {
                profile = new Vector2[3];
                profile[0] = new Vector2(radiusBottom, bottomCenter.y);
                profile[1] = new Vector2(radiusTop, bottomCenter.y + height);
                profile[2] = new Vector2(0.0f, bottomCenter.y + height);
            }
            else
            {
                profile = new Vector2[2];
                profile[0] = new Vector2(radiusBottom, bottomCenter.y);
                profile[1] = new Vector2(radiusTop, bottomCenter.y + height);
            }

            builder.PushTransform(new Vector3(bottomCenter.x, 0.0f, bottomCenter.z), Quaternion.identity, Vector3.one);
            AddLathe(builder, profile, sides, flatShaded, false, false, submesh, uvRect);
            builder.PopMatrix();
        }

        public static void AddCylinder(
            ProceduralMeshBuilder builder,
            Vector3 center,
            float radius,
            float height,
            int radialSegs = 16,
            bool flatShaded = false,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            AddPrism(
                builder,
                center - new Vector3(0.0f, height * 0.5f, 0.0f),
                radius,
                radius,
                height,
                radialSegs,
                flatShaded,
                true,
                true,
                submesh,
                uvRect
            );
        }

        public static void AddCone(
            ProceduralMeshBuilder builder,
            Vector3 bottomCenter,
            float radius,
            float height,
            int sides = 10,
            bool flatShaded = true,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            AddPrism(builder, bottomCenter, radius, 0.0f, height, sides, flatShaded, true, false, submesh, uvRect);
        }

        public static void AddUvSphere(
            ProceduralMeshBuilder builder,
            Vector3 center,
            Vector3 radii,
            int lonSegs = 16,
            int latSegs = 12,
            bool flatShaded = false,
            int submesh = 0,
            Rect? uvRect = null,
            Func<Vector3, Vector2> customUvMapper = null
        )
        {
            lonSegs = Mathf.Max(4, lonSegs);
            latSegs = Mathf.Max(3, latSegs);
            float rx = Mathf.Max(1e-4f, radii.x);
            float ry = Mathf.Max(1e-4f, radii.y);
            float rz = Mathf.Max(1e-4f, radii.z);

            Vector3[,] pos = new Vector3[lonSegs + 1, latSegs + 1];
            Vector3[,] nrm = new Vector3[lonSegs + 1, latSegs + 1];
            Vector2[,] uvs = new Vector2[lonSegs + 1, latSegs + 1];

            for (int lat = 0; lat <= latSegs; lat++)
            {
                float vFrac = lat / (float)latSegs;
                float phi = -Mathf.PI * 0.5f + vFrac * Mathf.PI;
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);
                for (int lon = 0; lon <= lonSegs; lon++)
                {
                    float uFrac = lon / (float)lonSegs;
                    float theta = uFrac * Mathf.PI * 2.0f;
                    float ct = Mathf.Cos(theta);
                    float st = Mathf.Sin(theta);
                    Vector3 unitDir = new Vector3(cp * ct, sp, cp * st);
                    pos[lon, lat] = center + new Vector3(unitDir.x * rx, unitDir.y * ry, unitDir.z * rz);
                    nrm[lon, lat] = new Vector3(unitDir.x / rx, unitDir.y / ry, unitDir.z / rz).normalized;
                    Vector2 rawUv = customUvMapper != null ? customUvMapper(unitDir) : new Vector2(uFrac, vFrac);
                    uvs[lon, lat] = RemapUv(rawUv, uvRect);
                }
            }

            if (flatShaded)
            {
                for (int lat = 0; lat < latSegs; lat++)
                {
                    for (int lon = 0; lon < lonSegs; lon++)
                    {
                        Vector3 p00 = pos[lon, lat];
                        Vector3 p01 = pos[lon, lat + 1];
                        Vector3 p11 = pos[lon + 1, lat + 1];
                        Vector3 p10 = pos[lon + 1, lat];

                        Vector2 uv00 = uvs[lon, lat];
                        Vector2 uv01 = uvs[lon, lat + 1];
                        Vector2 uv11 = uvs[lon + 1, lat + 1];
                        Vector2 uv10 = uvs[lon + 1, lat];

                        if (lat < latSegs - 1)
                        {
                            builder.AddFlatTriangleOutward(p00, p01, p11, center, uv00, uv01, uv11, submesh);
                        }
                        if (lat > 0)
                        {
                            builder.AddFlatTriangleOutward(p00, p11, p10, center, uv00, uv11, uv10, submesh);
                        }
                    }
                }
            }
            else
            {
                int[,] indices = new int[lonSegs + 1, latSegs + 1];
                for (int lat = 0; lat <= latSegs; lat++)
                {
                    for (int lon = 0; lon <= lonSegs; lon++)
                    {
                        indices[lon, lat] = builder.AddSmoothVertex(pos[lon, lat], nrm[lon, lat], uvs[lon, lat]);
                    }
                }
                for (int lat = 0; lat < latSegs; lat++)
                {
                    for (int lon = 0; lon < lonSegs; lon++)
                    {
                        int i00 = indices[lon, lat];
                        int i01 = indices[lon, lat + 1];
                        int i11 = indices[lon + 1, lat + 1];
                        int i10 = indices[lon + 1, lat];

                        if (lat < latSegs - 1)
                        {
                            builder.AddTriangleIndices(i00, i01, i11, submesh);
                        }
                        if (lat > 0)
                        {
                            builder.AddTriangleIndices(i00, i11, i10, submesh);
                        }
                    }
                }
            }
        }

        public static void AddIcosphere(
            ProceduralMeshBuilder builder,
            Vector3 center,
            Vector3 radii,
            int subdivisions = 1,
            float noiseAmp = 0.0f,
            float noiseSeed = 0.0f,
            bool flatShaded = true,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            List<Vector3> verts = new List<Vector3>(64);
            Dictionary<long, int> midCache = new Dictionary<long, int>();

            float t = (1.0f + Mathf.Sqrt(5.0f)) * 0.5f;
            verts.Add(new Vector3(-1, t, 0).normalized);
            verts.Add(new Vector3(1, t, 0).normalized);
            verts.Add(new Vector3(-1, -t, 0).normalized);
            verts.Add(new Vector3(1, -t, 0).normalized);

            verts.Add(new Vector3(0, -1, t).normalized);
            verts.Add(new Vector3(0, 1, t).normalized);
            verts.Add(new Vector3(0, -1, -t).normalized);
            verts.Add(new Vector3(0, 1, -t).normalized);

            verts.Add(new Vector3(t, 0, -1).normalized);
            verts.Add(new Vector3(t, 0, 1).normalized);
            verts.Add(new Vector3(-t, 0, -1).normalized);
            verts.Add(new Vector3(-t, 0, 1).normalized);

            List<int> faces = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };

            subdivisions = Mathf.Clamp(subdivisions, 0, 3);
            for (int s = 0; s < subdivisions; s++)
            {
                List<int> next = new List<int>(faces.Count * 4);
                for (int i = 0; i < faces.Count; i += 3)
                {
                    int a = faces[i];
                    int b = faces[i + 1];
                    int c = faces[i + 2];
                    int ab = GetMidpointIndex(a, b, verts, midCache);
                    int bc = GetMidpointIndex(b, c, verts, midCache);
                    int ca = GetMidpointIndex(c, a, verts, midCache);

                    next.Add(a); next.Add(ab); next.Add(ca);
                    next.Add(b); next.Add(bc); next.Add(ab);
                    next.Add(c); next.Add(ca); next.Add(bc);
                    next.Add(ab); next.Add(bc); next.Add(ca);
                }
                faces = next;
            }

            Vector3[] scaledVerts = new Vector3[verts.Count];
            Vector2[] uvs = new Vector2[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 d = verts[i];
                float disp = 1.0f;
                if (Mathf.Abs(noiseAmp) > 1e-4f)
                {
                    float n = DeterministicNoise3D(d * 2.15f + new Vector3(noiseSeed * 1.37f, noiseSeed * 2.11f, noiseSeed * 0.73f));
                    disp += (n - 0.5f) * 2.0f * noiseAmp;
                }
                scaledVerts[i] = center + new Vector3(d.x * radii.x * disp, d.y * radii.y * disp, d.z * radii.z * disp);
                float u = Mathf.Atan2(d.z, d.x) / (Mathf.PI * 2.0f) + 0.5f;
                float v = Mathf.Asin(Mathf.Clamp(d.y, -1.0f, 1.0f)) / Mathf.PI + 0.5f;
                uvs[i] = RemapUv(new Vector2(u, v), uvRect);
            }

            if (flatShaded)
            {
                for (int i = 0; i + 2 < faces.Count; i += 3)
                {
                    int i0 = faces[i];
                    int i1 = faces[i + 1];
                    int i2 = faces[i + 2];
                    builder.AddFlatTriangleOutward(
                        scaledVerts[i0], scaledVerts[i1], scaledVerts[i2],
                        center,
                        uvs[i0], uvs[i1], uvs[i2],
                        submesh
                    );
                }
            }
            else
            {
                Vector3[] accumNormals = new Vector3[verts.Count];
                List<int> orientedFaces = new List<int>(faces.Count);
                for (int i = 0; i + 2 < faces.Count; i += 3)
                {
                    int i0 = faces[i];
                    int i1 = faces[i + 1];
                    int i2 = faces[i + 2];
                    Vector3 p0 = scaledVerts[i0];
                    Vector3 p1 = scaledVerts[i1];
                    Vector3 p2 = scaledVerts[i2];
                    Vector3 triCenter = (p0 + p1 + p2) * (1.0f / 3.0f);
                    Vector3 cross = Vector3.Cross(p1 - p0, p2 - p0);
                    if (Vector3.Dot(cross, triCenter - center) < 0.0f)
                    {
                        int tmp = i1;
                        i1 = i2;
                        i2 = tmp;
                        cross = -cross;
                    }
                    orientedFaces.Add(i0);
                    orientedFaces.Add(i1);
                    orientedFaces.Add(i2);
                    accumNormals[i0] += cross;
                    accumNormals[i1] += cross;
                    accumNormals[i2] += cross;
                }
                int[] outIndices = new int[verts.Count];
                for (int i = 0; i < verts.Count; i++)
                {
                    Vector3 n = accumNormals[i].sqrMagnitude > 1e-8f ? accumNormals[i].normalized : verts[i];
                    outIndices[i] = builder.AddSmoothVertex(scaledVerts[i], n, uvs[i]);
                }
                for (int i = 0; i + 2 < orientedFaces.Count; i += 3)
                {
                    builder.AddTriangleIndices(outIndices[orientedFaces[i]], outIndices[orientedFaces[i + 1]], outIndices[orientedFaces[i + 2]], submesh);
                }
            }
        }

        private static int GetMidpointIndex(int a, int b, List<Vector3> verts, Dictionary<long, int> cache)
        {
            long smaller = a < b ? a : b;
            long greater = a < b ? b : a;
            long key = (smaller << 32) | greater;
            if (cache.TryGetValue(key, out int cached))
            {
                return cached;
            }
            Vector3 mid = ((verts[a] + verts[b]) * 0.5f).normalized;
            int idx = verts.Count;
            verts.Add(mid);
            cache[key] = idx;
            return idx;
        }

        public static void AddTorus(
            ProceduralMeshBuilder builder,
            Vector3 center,
            float majorRadius,
            float minorRadius,
            int majorSegs = 16,
            int minorSegs = 8,
            bool flatShaded = true,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            majorSegs = Mathf.Max(6, majorSegs);
            minorSegs = Mathf.Max(4, minorSegs);
            Vector3[,] pos = new Vector3[majorSegs + 1, minorSegs + 1];
            Vector3[,] nrm = new Vector3[majorSegs + 1, minorSegs + 1];
            Vector2[,] uvs = new Vector2[majorSegs + 1, minorSegs + 1];

            for (int i = 0; i <= majorSegs; i++)
            {
                float u = i / (float)majorSegs;
                float phi = u * Mathf.PI * 2.0f;
                Vector3 radDir = new Vector3(Mathf.Cos(phi), 0.0f, Mathf.Sin(phi));
                Vector3 ringCenter = center + radDir * majorRadius;
                for (int j = 0; j <= minorSegs; j++)
                {
                    float v = j / (float)minorSegs;
                    float theta = v * Mathf.PI * 2.0f;
                    Vector3 localOff = radDir * Mathf.Cos(theta) + Vector3.up * Mathf.Sin(theta);
                    pos[i, j] = ringCenter + localOff * minorRadius;
                    nrm[i, j] = localOff.normalized;
                    uvs[i, j] = RemapUv(new Vector2(u, v), uvRect);
                }
            }

            if (flatShaded)
            {
                for (int i = 0; i < majorSegs; i++)
                {
                    for (int j = 0; j < minorSegs; j++)
                    {
                        Vector3 p00 = pos[i, j];
                        Vector3 p01 = pos[i, j + 1];
                        Vector3 p11 = pos[i + 1, j + 1];
                        Vector3 p10 = pos[i + 1, j];
                        Vector3 avgN = nrm[i, j] + nrm[i, j + 1] + nrm[i + 1, j + 1] + nrm[i + 1, j];
                        AddOrientedFlatQuad(
                            builder, p00, p01, p11, p10,
                            uvs[i, j], uvs[i, j + 1], uvs[i + 1, j + 1], uvs[i + 1, j],
                            avgN, submesh
                        );
                    }
                }
            }
            else
            {
                int[,] idx = new int[majorSegs + 1, minorSegs + 1];
                for (int i = 0; i <= majorSegs; i++)
                {
                    for (int j = 0; j <= minorSegs; j++)
                    {
                        idx[i, j] = builder.AddSmoothVertex(pos[i, j], nrm[i, j], uvs[i, j]);
                    }
                }
                for (int i = 0; i < majorSegs; i++)
                {
                    for (int j = 0; j < minorSegs; j++)
                    {
                        Vector3 p00 = pos[i, j];
                        Vector3 p01 = pos[i, j + 1];
                        Vector3 p11 = pos[i + 1, j + 1];
                        Vector3 avgN = nrm[i, j] + nrm[i, j + 1] + nrm[i + 1, j + 1];
                        if (Vector3.Dot(Vector3.Cross(p01 - p00, p11 - p00), avgN) >= 0.0f)
                        {
                            builder.AddTriangleIndices(idx[i, j], idx[i, j + 1], idx[i + 1, j + 1], submesh);
                            builder.AddTriangleIndices(idx[i, j], idx[i + 1, j + 1], idx[i + 1, j], submesh);
                        }
                        else
                        {
                            builder.AddTriangleIndices(idx[i, j], idx[i + 1, j + 1], idx[i, j + 1], submesh);
                            builder.AddTriangleIndices(idx[i, j], idx[i + 1, j], idx[i + 1, j + 1], submesh);
                        }
                    }
                }
            }
        }

        public static void AddLathe(
            ProceduralMeshBuilder builder,
            Vector2[] profileRadiusY,
            int radialSegs,
            bool flatShaded = true,
            bool capBottom = false,
            bool capTop = false,
            int submesh = 0,
            Rect? uvRect = null,
            float arcRadians = Mathf.PI * 2.0f
        )
        {
            if (profileRadiusY == null || profileRadiusY.Length < 2)
            {
                return;
            }
            radialSegs = Mathf.Max(3, radialSegs);
            int pLen = profileRadiusY.Length;

            float[] vCoords = new float[pLen];
            float totalArc = 0.0f;
            for (int j = 1; j < pLen; j++)
            {
                totalArc += Vector2.Distance(profileRadiusY[j - 1], profileRadiusY[j]);
                vCoords[j] = totalArc;
            }
            float invArc = totalArc > 1e-5f ? 1.0f / totalArc : 1.0f;
            for (int j = 0; j < pLen; j++)
            {
                vCoords[j] *= invArc;
            }

            Vector2[] profOutward = new Vector2[pLen];
            for (int j = 0; j < pLen; j++)
            {
                Vector2 dir;
                if (j == 0) dir = profileRadiusY[1] - profileRadiusY[0];
                else if (j == pLen - 1) dir = profileRadiusY[pLen - 1] - profileRadiusY[pLen - 2];
                else
                {
                    Vector2 d0 = (profileRadiusY[j] - profileRadiusY[j - 1]).normalized;
                    Vector2 d1 = (profileRadiusY[j + 1] - profileRadiusY[j]).normalized;
                    dir = d0 + d1;
                    if (dir.sqrMagnitude < 1e-5f) dir = d1;
                }
                Vector2 n2 = new Vector2(dir.y, -dir.x);
                profOutward[j] = n2.sqrMagnitude > 1e-8f ? n2.normalized : Vector2.right;
            }

            for (int j = 0; j < pLen - 1; j++)
            {
                Vector2 a = profileRadiusY[j];
                Vector2 b = profileRadiusY[j + 1];
                if (Vector2.Distance(a, b) < 1e-6f)
                {
                    continue;
                }
                bool degStart = a.x < 1e-5f;
                bool degEnd = b.x < 1e-5f;
                Vector2 segDir = b - a;
                Vector2 segOutward = new Vector2(segDir.y, -segDir.x).normalized;

                if (flatShaded)
                {
                    for (int i = 0; i < radialSegs; i++)
                    {
                        float u0 = i / (float)radialSegs;
                        float u1 = (i + 1) / (float)radialSegs;
                        float th0 = u0 * arcRadians;
                        float th1 = u1 * arcRadians;
                        float c0 = Mathf.Cos(th0);
                        float s0 = Mathf.Sin(th0);
                        float c1 = Mathf.Cos(th1);
                        float s1 = Mathf.Sin(th1);

                        Vector3 p00 = new Vector3(a.x * c0, a.y, a.x * s0);
                        Vector3 p10 = new Vector3(a.x * c1, a.y, a.x * s1);
                        Vector3 p01 = new Vector3(b.x * c0, b.y, b.x * s0);
                        Vector3 p11 = new Vector3(b.x * c1, b.y, b.x * s1);

                        Vector2 uv00 = RemapUv(new Vector2(u0, vCoords[j]), uvRect);
                        Vector2 uv10 = RemapUv(new Vector2(u1, vCoords[j]), uvRect);
                        Vector2 uv01 = RemapUv(new Vector2(u0, vCoords[j + 1]), uvRect);
                        Vector2 uv11 = RemapUv(new Vector2(u1, vCoords[j + 1]), uvRect);

                        float thMid = (th0 + th1) * 0.5f;
                        Vector3 hintN = new Vector3(segOutward.x * Mathf.Cos(thMid), segOutward.y, segOutward.x * Mathf.Sin(thMid));

                        if (degStart)
                        {
                            AddOrientedFlatTri(builder, p00, p01, p11, uv00, uv01, uv11, hintN, submesh);
                        }
                        else if (degEnd)
                        {
                            AddOrientedFlatTri(builder, p00, p01, p10, uv00, uv01, uv10, hintN, submesh);
                        }
                        else
                        {
                            AddOrientedFlatQuad(builder, p00, p01, p11, p10, uv00, uv01, uv11, uv10, hintN, submesh);
                        }
                    }
                }
                else
                {
                    int[,] ringIdx = new int[radialSegs + 1, 2];
                    for (int i = 0; i <= radialSegs; i++)
                    {
                        float u = i / (float)radialSegs;
                        float th = u * arcRadians;
                        float ct = Mathf.Cos(th);
                        float st = Mathf.Sin(th);

                        Vector3 pa = new Vector3(a.x * ct, a.y, a.x * st);
                        Vector3 pb = new Vector3(b.x * ct, b.y, b.x * st);
                        Vector3 na = new Vector3(profOutward[j].x * ct, profOutward[j].y, profOutward[j].x * st).normalized;
                        Vector3 nb = new Vector3(profOutward[j + 1].x * ct, profOutward[j + 1].y, profOutward[j + 1].x * st).normalized;

                        ringIdx[i, 0] = builder.AddSmoothVertex(pa, na, RemapUv(new Vector2(u, vCoords[j]), uvRect));
                        ringIdx[i, 1] = builder.AddSmoothVertex(pb, nb, RemapUv(new Vector2(u, vCoords[j + 1]), uvRect));
                    }
                    for (int i = 0; i < radialSegs; i++)
                    {
                        float thMid = ((i + 0.5f) / radialSegs) * arcRadians;
                        Vector3 hintN = new Vector3(segOutward.x * Mathf.Cos(thMid), segOutward.y, segOutward.x * Mathf.Sin(thMid));
                        Vector3 q00 = new Vector3(a.x * Mathf.Cos((i / (float)radialSegs) * arcRadians), a.y, a.x * Mathf.Sin((i / (float)radialSegs) * arcRadians));
                        Vector3 q10 = new Vector3(a.x * Mathf.Cos(((i + 1) / (float)radialSegs) * arcRadians), a.y, a.x * Mathf.Sin(((i + 1) / (float)radialSegs) * arcRadians));
                        Vector3 q01 = new Vector3(b.x * Mathf.Cos((i / (float)radialSegs) * arcRadians), b.y, b.x * Mathf.Sin((i / (float)radialSegs) * arcRadians));
                        Vector3 q11 = new Vector3(b.x * Mathf.Cos(((i + 1) / (float)radialSegs) * arcRadians), b.y, b.x * Mathf.Sin(((i + 1) / (float)radialSegs) * arcRadians));

                        if (degStart)
                        {
                            bool fwd = Vector3.Dot(Vector3.Cross(q01 - q00, q11 - q00), hintN) >= 0.0f;
                            if (fwd) builder.AddTriangleIndices(ringIdx[i, 0], ringIdx[i, 1], ringIdx[i + 1, 1], submesh);
                            else builder.AddTriangleIndices(ringIdx[i, 0], ringIdx[i + 1, 1], ringIdx[i, 1], submesh);
                        }
                        else if (degEnd)
                        {
                            bool fwd = Vector3.Dot(Vector3.Cross(q01 - q00, q10 - q00), hintN) >= 0.0f;
                            if (fwd) builder.AddTriangleIndices(ringIdx[i, 0], ringIdx[i, 1], ringIdx[i + 1, 0], submesh);
                            else builder.AddTriangleIndices(ringIdx[i, 0], ringIdx[i + 1, 0], ringIdx[i, 1], submesh);
                        }
                        else
                        {
                            bool fwd = Vector3.Dot(Vector3.Cross(q01 - q00, q11 - q00), hintN) >= 0.0f;
                            if (fwd)
                            {
                                builder.AddTriangleIndices(ringIdx[i, 0], ringIdx[i, 1], ringIdx[i + 1, 1], submesh);
                                builder.AddTriangleIndices(ringIdx[i, 0], ringIdx[i + 1, 1], ringIdx[i + 1, 0], submesh);
                            }
                            else
                            {
                                builder.AddTriangleIndices(ringIdx[i, 0], ringIdx[i + 1, 1], ringIdx[i, 1], submesh);
                                builder.AddTriangleIndices(ringIdx[i, 0], ringIdx[i + 1, 0], ringIdx[i + 1, 1], submesh);
                            }
                        }
                    }
                }
            }

            if (capBottom && profileRadiusY[0].x > 1e-5f)
            {
                AddSteinerDiscCap(builder, profileRadiusY[0].y, profileRadiusY[0].x, radialSegs, false, flatShaded, submesh, uvRect);
            }
            if (capTop && profileRadiusY[pLen - 1].x > 1e-5f)
            {
                AddSteinerDiscCap(builder, profileRadiusY[pLen - 1].y, profileRadiusY[pLen - 1].x, radialSegs, true, flatShaded, submesh, uvRect);
            }
        }

        private static void AddSteinerDiscCap(
            ProceduralMeshBuilder builder,
            float y,
            float radius,
            int radialSegs,
            bool facingUp,
            bool flatShaded,
            int submesh,
            Rect? uvRect
        )
        {
            Vector3 center = new Vector3(0.0f, y, 0.0f);
            Vector3 n = facingUp ? Vector3.up : Vector3.down;
            Vector2 uvCenter = RemapUv(new Vector2(0.5f, 0.5f), uvRect);

            if (flatShaded)
            {
                for (int i = 0; i < radialSegs; i++)
                {
                    float a0 = (i / (float)radialSegs) * Mathf.PI * 2.0f;
                    float a1 = ((i + 1) / (float)radialSegs) * Mathf.PI * 2.0f;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, y, Mathf.Sin(a0) * radius);
                    Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, y, Mathf.Sin(a1) * radius);
                    Vector2 uv0 = RemapUv(new Vector2(0.5f + Mathf.Cos(a0) * 0.5f, 0.5f + Mathf.Sin(a0) * 0.5f), uvRect);
                    Vector2 uv1 = RemapUv(new Vector2(0.5f + Mathf.Cos(a1) * 0.5f, 0.5f + Mathf.Sin(a1) * 0.5f), uvRect);
                    AddOrientedFlatTri(builder, center, p0, p1, uvCenter, uv0, uv1, n, submesh);
                }
            }
            else
            {
                int cIdx = builder.AddSmoothVertex(center, n, uvCenter);
                int[] rim = new int[radialSegs + 1];
                for (int i = 0; i <= radialSegs; i++)
                {
                    float a = (i / (float)radialSegs) * Mathf.PI * 2.0f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                    Vector2 uv = RemapUv(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f), uvRect);
                    rim[i] = builder.AddSmoothVertex(p, n, uv);
                }
                for (int i = 0; i < radialSegs; i++)
                {
                    if (facingUp)
                    {
                        builder.AddTriangleIndices(cIdx, rim[i + 1], rim[i], submesh);
                    }
                    else
                    {
                        builder.AddTriangleIndices(cIdx, rim[i], rim[i + 1], submesh);
                    }
                }
            }
        }

        public static Vector3 EvalCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1.0f - t;
            float u2 = u * u;
            float t2 = t * t;
            return (u2 * u) * p0 + (3.0f * u2 * t) * p1 + (3.0f * u * t2) * p2 + (t2 * t) * p3;
        }

        public static Vector3 EvalCubicBezierDerivative(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1.0f - t;
            return 3.0f * u * u * (p1 - p0) + 6.0f * u * t * (p2 - p1) + 3.0f * t * t * (p3 - p2);
        }

        public static void AddBezierTube(
            ProceduralMeshBuilder builder,
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            float radiusStart,
            float radiusEnd,
            int lengthSteps = 12,
            int radialSegs = 8,
            bool flatShaded = true,
            bool capStart = true,
            bool capEnd = true,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            lengthSteps = Mathf.Max(2, lengthSteps);
            radialSegs = Mathf.Max(3, radialSegs);

            Vector3[] centers = new Vector3[lengthSteps + 1];
            Vector3[] tangents = new Vector3[lengthSteps + 1];
            Vector3[] normals = new Vector3[lengthSteps + 1];
            Vector3[] binormals = new Vector3[lengthSteps + 1];

            for (int k = 0; k <= lengthSteps; k++)
            {
                float t = k / (float)lengthSteps;
                centers[k] = EvalCubicBezier(p0, p1, p2, p3, t);
                Vector3 tan = EvalCubicBezierDerivative(p0, p1, p2, p3, t);
                if (tan.sqrMagnitude < 1e-8f)
                {
                    tan = p3 - p0;
                }
                tangents[k] = tan.sqrMagnitude > 1e-8f ? tan.normalized : Vector3.up;
            }

            Vector3 refAxis = Mathf.Abs(tangents[0].y) < 0.9f ? Vector3.up : Vector3.forward;
            normals[0] = Vector3.Cross(refAxis, tangents[0]).normalized;
            binormals[0] = Vector3.Cross(tangents[0], normals[0]).normalized;

            for (int k = 1; k <= lengthSteps; k++)
            {
                Quaternion rot = Quaternion.FromToRotation(tangents[k - 1], tangents[k]);
                Vector3 n = (rot * normals[k - 1]);
                n = (n - tangents[k] * Vector3.Dot(n, tangents[k]));
                normals[k] = n.sqrMagnitude > 1e-8f ? n.normalized : normals[k - 1];
                binormals[k] = Vector3.Cross(tangents[k], normals[k]).normalized;
            }

            Vector3[,] ringPos = new Vector3[lengthSteps + 1, radialSegs + 1];
            Vector3[,] ringNrm = new Vector3[lengthSteps + 1, radialSegs + 1];
            Vector2[,] ringUv = new Vector2[lengthSteps + 1, radialSegs + 1];

            for (int k = 0; k <= lengthSteps; k++)
            {
                float vFrac = k / (float)lengthSteps;
                float rad = Mathf.Lerp(radiusStart, radiusEnd, vFrac);
                for (int s = 0; s <= radialSegs; s++)
                {
                    float uFrac = s / (float)radialSegs;
                    float ang = uFrac * Mathf.PI * 2.0f;
                    Vector3 outDir = normals[k] * Mathf.Cos(ang) + binormals[k] * Mathf.Sin(ang);
                    ringPos[k, s] = centers[k] + outDir * rad;
                    ringNrm[k, s] = outDir.normalized;
                    ringUv[k, s] = RemapUv(new Vector2(uFrac, vFrac), uvRect);
                }
            }

            if (flatShaded)
            {
                for (int k = 0; k < lengthSteps; k++)
                {
                    for (int s = 0; s < radialSegs; s++)
                    {
                        Vector3 a0 = ringPos[k, s];
                        Vector3 a1 = ringPos[k, s + 1];
                        Vector3 b0 = ringPos[k + 1, s];
                        Vector3 b1 = ringPos[k + 1, s + 1];
                        Vector3 avgN = ringNrm[k, s] + ringNrm[k, s + 1] + ringNrm[k + 1, s] + ringNrm[k + 1, s + 1];
                        AddOrientedFlatQuad(
                            builder, a0, b0, b1, a1,
                            ringUv[k, s], ringUv[k + 1, s], ringUv[k + 1, s + 1], ringUv[k, s + 1],
                            avgN, submesh
                        );
                    }
                }
            }
            else
            {
                int[,] idx = new int[lengthSteps + 1, radialSegs + 1];
                for (int k = 0; k <= lengthSteps; k++)
                {
                    for (int s = 0; s <= radialSegs; s++)
                    {
                        idx[k, s] = builder.AddSmoothVertex(ringPos[k, s], ringNrm[k, s], ringUv[k, s]);
                    }
                }
                for (int k = 0; k < lengthSteps; k++)
                {
                    for (int s = 0; s < radialSegs; s++)
                    {
                        Vector3 a0 = ringPos[k, s];
                        Vector3 b0 = ringPos[k + 1, s];
                        Vector3 b1 = ringPos[k + 1, s + 1];
                        Vector3 avgN = ringNrm[k, s] + ringNrm[k + 1, s] + ringNrm[k + 1, s + 1];
                        if (Vector3.Dot(Vector3.Cross(b0 - a0, b1 - a0), avgN) >= 0.0f)
                        {
                            builder.AddTriangleIndices(idx[k, s], idx[k + 1, s], idx[k + 1, s + 1], submesh);
                            builder.AddTriangleIndices(idx[k, s], idx[k + 1, s + 1], idx[k, s + 1], submesh);
                        }
                        else
                        {
                            builder.AddTriangleIndices(idx[k, s], idx[k + 1, s + 1], idx[k + 1, s], submesh);
                            builder.AddTriangleIndices(idx[k, s], idx[k, s + 1], idx[k + 1, s + 1], submesh);
                        }
                    }
                }
            }

            if (capStart && radiusStart > 1e-5f)
            {
                AddTubeSteinerCap(builder, centers[0], ringPos, 0, radialSegs, -tangents[0], submesh, uvRect);
            }
            if (capEnd && radiusEnd > 1e-5f)
            {
                AddTubeSteinerCap(builder, centers[lengthSteps], ringPos, lengthSteps, radialSegs, tangents[lengthSteps], submesh, uvRect);
            }
        }

        private static void AddTubeSteinerCap(
            ProceduralMeshBuilder builder,
            Vector3 center,
            Vector3[,] ringPos,
            int ringIdx,
            int radialSegs,
            Vector3 capNormal,
            int submesh,
            Rect? uvRect
        )
        {
            Vector2 uvCenter = RemapUv(new Vector2(0.5f, 0.5f), uvRect);
            for (int s = 0; s < radialSegs; s++)
            {
                float a0 = (s / (float)radialSegs) * Mathf.PI * 2.0f;
                float a1 = ((s + 1) / (float)radialSegs) * Mathf.PI * 2.0f;
                Vector2 uv0 = RemapUv(new Vector2(0.5f + Mathf.Cos(a0) * 0.5f, 0.5f + Mathf.Sin(a0) * 0.5f), uvRect);
                Vector2 uv1 = RemapUv(new Vector2(0.5f + Mathf.Cos(a1) * 0.5f, 0.5f + Mathf.Sin(a1) * 0.5f), uvRect);
                AddOrientedFlatTri(builder, center, ringPos[ringIdx, s], ringPos[ringIdx, s + 1], uvCenter, uv0, uv1, capNormal, submesh);
            }
        }

        public static void AddBezierPatch(
            ProceduralMeshBuilder builder,
            Vector3[,] controlPoints,
            int uSteps = 8,
            int vSteps = 8,
            bool flatShaded = false,
            bool doubleSided = false,
            bool flipNormal = false,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            if (controlPoints == null) return;
            int n = controlPoints.GetLength(0) - 1;
            int m = controlPoints.GetLength(1) - 1;
            if (n < 1 || m < 1) return;

            uSteps = Mathf.Max(2, uSteps);
            vSteps = Mathf.Max(2, vSteps);

            Vector3[,] pts = new Vector3[uSteps + 1, vSteps + 1];
            Vector3[,] nrm = new Vector3[uSteps + 1, vSteps + 1];
            Vector2[,] uvs = new Vector2[uSteps + 1, vSteps + 1];

            for (int iu = 0; iu <= uSteps; iu++)
            {
                float u = iu / (float)uSteps;
                for (int iv = 0; iv <= vSteps; iv++)
                {
                    float v = iv / (float)vSteps;
                    pts[iu, iv] = EvaluateBezierSurface(controlPoints, n, m, u, v);
                    Vector3 du = EvaluateBezierSurfaceDu(controlPoints, n, m, u, v);
                    Vector3 dv = EvaluateBezierSurfaceDv(controlPoints, n, m, u, v);
                    Vector3 surfN = Vector3.Cross(dv, du);
                    if (surfN.sqrMagnitude < 1e-10f)
                    {
                        surfN = Vector3.up;
                    }
                    else
                    {
                        surfN.Normalize();
                    }
                    if (flipNormal) surfN = -surfN;
                    nrm[iu, iv] = surfN;
                    uvs[iu, iv] = RemapUv(new Vector2(u, v), uvRect);
                }
            }

            EmitSurfaceGrid(builder, pts, nrm, uvs, uSteps, vSteps, flatShaded, doubleSided, submesh);
        }

        private static Vector3 EvaluateBezierSurface(Vector3[,] cp, int n, int m, float u, float v)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float bu = Bernstein(n, i, u);
                for (int j = 0; j <= m; j++)
                {
                    sum += cp[i, j] * (bu * Bernstein(m, j, v));
                }
            }
            return sum;
        }

        private static Vector3 EvaluateBezierSurfaceDu(Vector3[,] cp, int n, int m, float u, float v)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                float bdu = n * Bernstein(n - 1, i, u);
                for (int j = 0; j <= m; j++)
                {
                    sum += (cp[i + 1, j] - cp[i, j]) * (bdu * Bernstein(m, j, v));
                }
            }
            return sum;
        }

        private static Vector3 EvaluateBezierSurfaceDv(Vector3[,] cp, int n, int m, float u, float v)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float bu = Bernstein(n, i, u);
                for (int j = 0; j < m; j++)
                {
                    sum += (cp[i, j + 1] - cp[i, j]) * (bu * m * Bernstein(m - 1, j, v));
                }
            }
            return sum;
        }

        private static float Bernstein(int n, int i, float t)
        {
            return Binomial(n, i) * Mathf.Pow(t, i) * Mathf.Pow(1.0f - t, n - i);
        }

        private static float Binomial(int n, int k)
        {
            if (k < 0 || k > n) return 0.0f;
            float res = 1.0f;
            for (int i = 1; i <= k; i++)
            {
                res = res * (n - k + i) / i;
            }
            return res;
        }

        private static void EmitSurfaceGrid(
            ProceduralMeshBuilder builder,
            Vector3[,] pts,
            Vector3[,] nrm,
            Vector2[,] uvs,
            int uSteps,
            int vSteps,
            bool flatShaded,
            bool doubleSided,
            int submesh
        )
        {
            if (flatShaded)
            {
                for (int iu = 0; iu < uSteps; iu++)
                {
                    for (int iv = 0; iv < vSteps; iv++)
                    {
                        Vector3 p00 = pts[iu, iv];
                        Vector3 p10 = pts[iu + 1, iv];
                        Vector3 p11 = pts[iu + 1, iv + 1];
                        Vector3 p01 = pts[iu, iv + 1];
                        Vector3 avgN = nrm[iu, iv] + nrm[iu + 1, iv] + nrm[iu + 1, iv + 1] + nrm[iu, iv + 1];

                        AddOrientedFlatQuad(
                            builder, p00, p01, p11, p10,
                            uvs[iu, iv], uvs[iu, iv + 1], uvs[iu + 1, iv + 1], uvs[iu + 1, iv],
                            avgN, submesh
                        );
                        if (doubleSided)
                        {
                            AddOrientedFlatQuad(
                                builder, p00, p01, p11, p10,
                                uvs[iu, iv], uvs[iu, iv + 1], uvs[iu + 1, iv + 1], uvs[iu + 1, iv],
                                -avgN, submesh
                            );
                        }
                    }
                }
            }
            else
            {
                int[,] frontIdx = new int[uSteps + 1, vSteps + 1];
                for (int iu = 0; iu <= uSteps; iu++)
                {
                    for (int iv = 0; iv <= vSteps; iv++)
                    {
                        frontIdx[iu, iv] = builder.AddSmoothVertex(pts[iu, iv], nrm[iu, iv], uvs[iu, iv]);
                    }
                }
                for (int iu = 0; iu < uSteps; iu++)
                {
                    for (int iv = 0; iv < vSteps; iv++)
                    {
                        Vector3 p00 = pts[iu, iv];
                        Vector3 p01 = pts[iu, iv + 1];
                        Vector3 p11 = pts[iu + 1, iv + 1];
                        Vector3 avgN = nrm[iu, iv] + nrm[iu, iv + 1] + nrm[iu + 1, iv + 1];
                        if (Vector3.Dot(Vector3.Cross(p01 - p00, p11 - p00), avgN) >= 0.0f)
                        {
                            builder.AddTriangleIndices(frontIdx[iu, iv], frontIdx[iu, iv + 1], frontIdx[iu + 1, iv + 1], submesh);
                            builder.AddTriangleIndices(frontIdx[iu, iv], frontIdx[iu + 1, iv + 1], frontIdx[iu + 1, iv], submesh);
                        }
                        else
                        {
                            builder.AddTriangleIndices(frontIdx[iu, iv], frontIdx[iu + 1, iv + 1], frontIdx[iu, iv + 1], submesh);
                            builder.AddTriangleIndices(frontIdx[iu, iv], frontIdx[iu + 1, iv], frontIdx[iu + 1, iv + 1], submesh);
                        }
                    }
                }
                if (doubleSided)
                {
                    int[,] backIdx = new int[uSteps + 1, vSteps + 1];
                    for (int iu = 0; iu <= uSteps; iu++)
                    {
                        for (int iv = 0; iv <= vSteps; iv++)
                        {
                            backIdx[iu, iv] = builder.AddSmoothVertex(pts[iu, iv], -nrm[iu, iv], uvs[iu, iv]);
                        }
                    }
                    for (int iu = 0; iu < uSteps; iu++)
                    {
                        for (int iv = 0; iv < vSteps; iv++)
                        {
                            Vector3 p00 = pts[iu, iv];
                            Vector3 p01 = pts[iu, iv + 1];
                            Vector3 p11 = pts[iu + 1, iv + 1];
                            Vector3 avgN = -(nrm[iu, iv] + nrm[iu, iv + 1] + nrm[iu + 1, iv + 1]);
                            if (Vector3.Dot(Vector3.Cross(p01 - p00, p11 - p00), avgN) >= 0.0f)
                            {
                                builder.AddTriangleIndices(backIdx[iu, iv], backIdx[iu, iv + 1], backIdx[iu + 1, iv + 1], submesh);
                                builder.AddTriangleIndices(backIdx[iu, iv], backIdx[iu + 1, iv + 1], backIdx[iu + 1, iv], submesh);
                            }
                            else
                            {
                                builder.AddTriangleIndices(backIdx[iu, iv], backIdx[iu + 1, iv + 1], backIdx[iu, iv + 1], submesh);
                                builder.AddTriangleIndices(backIdx[iu, iv], backIdx[iu + 1, iv], backIdx[iu + 1, iv + 1], submesh);
                            }
                        }
                    }
                }
            }
        }

        public static void AddBezierLeafBlade(
            ProceduralMeshBuilder builder,
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            float maxHalfWidth,
            float midribFold,
            int lengthSteps = 6,
            bool doubleSided = true,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            lengthSteps = Mathf.Max(2, lengthSteps);
            Vector3[] leftPts = new Vector3[lengthSteps + 1];
            Vector3[] midPts = new Vector3[lengthSteps + 1];
            Vector3[] rightPts = new Vector3[lengthSteps + 1];

            Vector3 prevTan = EvalCubicBezierDerivative(p0, p1, p2, p3, 0.0f).normalized;
            if (prevTan.sqrMagnitude < 1e-6f) prevTan = Vector3.up;
            Vector3 sideHint = Mathf.Abs(prevTan.x) < 0.85f ? Vector3.right : Vector3.forward;

            for (int i = 0; i <= lengthSteps; i++)
            {
                float t = i / (float)lengthSteps;
                Vector3 c = EvalCubicBezier(p0, p1, p2, p3, t);
                Vector3 tan = EvalCubicBezierDerivative(p0, p1, p2, p3, t);
                if (tan.sqrMagnitude < 1e-8f) tan = prevTan;
                tan.Normalize();
                prevTan = tan;

                Vector3 upDir = Vector3.Cross(tan, sideHint);
                if (upDir.sqrMagnitude < 1e-6f)
                {
                    upDir = Vector3.Cross(tan, Vector3.forward);
                }
                upDir.Normalize();
                Vector3 rightDir = Vector3.Cross(upDir, tan).normalized;

                float widthEnv = Mathf.Sin(t * Mathf.PI * 0.92f) * (1.0f - t * 0.25f);
                if (i == lengthSteps) widthEnv = 0.0f;
                float hw = maxHalfWidth * Mathf.Max(0.0f, widthEnv);
                float fold = midribFold * widthEnv;

                midPts[i] = c - upDir * fold;
                leftPts[i] = c - rightDir * hw + upDir * fold * 0.35f;
                rightPts[i] = c + rightDir * hw + upDir * fold * 0.35f;
            }

            for (int i = 0; i < lengthSteps; i++)
            {
                float v0 = i / (float)lengthSteps;
                float v1 = (i + 1) / (float)lengthSteps;
                Vector2 uL0 = RemapUv(new Vector2(0.0f, v0), uvRect);
                Vector2 uM0 = RemapUv(new Vector2(0.5f, v0), uvRect);
                Vector2 uR0 = RemapUv(new Vector2(1.0f, v0), uvRect);
                Vector2 uL1 = RemapUv(new Vector2(0.0f, v1), uvRect);
                Vector2 uM1 = RemapUv(new Vector2(0.5f, v1), uvRect);
                Vector2 uR1 = RemapUv(new Vector2(1.0f, v1), uvRect);

                if (i == lengthSteps - 1)
                {
                    builder.AddFlatTriangle(leftPts[i], midPts[i + 1], midPts[i], uL0, uM1, uM0, submesh);
                    builder.AddFlatTriangle(midPts[i], midPts[i + 1], rightPts[i], uM0, uM1, uR0, submesh);
                    if (doubleSided)
                    {
                        builder.AddFlatTriangle(leftPts[i], midPts[i], midPts[i + 1], uL0, uM0, uM1, submesh);
                        builder.AddFlatTriangle(midPts[i], rightPts[i], midPts[i + 1], uM0, uR0, uM1, submesh);
                    }
                }
                else
                {
                    builder.AddFlatQuad(leftPts[i], leftPts[i + 1], midPts[i + 1], midPts[i], uL0, uL1, uM1, uM0, submesh);
                    builder.AddFlatQuad(midPts[i], midPts[i + 1], rightPts[i + 1], rightPts[i], uM0, uM1, uR1, uR0, submesh);
                    if (doubleSided)
                    {
                        builder.AddFlatQuad(leftPts[i], midPts[i], midPts[i + 1], leftPts[i + 1], uL0, uM0, uM1, uL1, submesh);
                        builder.AddFlatQuad(midPts[i], rightPts[i], rightPts[i + 1], midPts[i + 1], uM0, uR0, uR1, uM1, submesh);
                    }
                }
            }
        }

        public static void AddExtrudedPolygon(
            ProceduralMeshBuilder builder,
            Vector2[] polygon2D,
            float depth,
            bool capFront = true,
            bool capBack = true,
            int submesh = 0,
            Rect? uvRect = null
        )
        {
            if (polygon2D == null || polygon2D.Length < 3)
            {
                return;
            }
            Vector2[] pts = EnsureCcwPolygon2D(polygon2D);
            int n = pts.Length;
            float halfD = depth * 0.5f;

            Vector2 min = pts[0];
            Vector2 max = pts[0];
            for (int i = 1; i < n; i++)
            {
                if (pts[i].x < min.x) min.x = pts[i].x;
                if (pts[i].y < min.y) min.y = pts[i].y;
                if (pts[i].x > max.x) max.x = pts[i].x;
                if (pts[i].y > max.y) max.y = pts[i].y;
            }
            float spanX = Mathf.Max(1e-4f, max.x - min.x);
            float spanY = Mathf.Max(1e-4f, max.y - min.y);

            List<int> tris = TriangulateCcwPolygon2D(pts);
            if (capFront)
            {
                for (int i = 0; i + 2 < tris.Count; i += 3)
                {
                    Vector2 a = pts[tris[i]];
                    Vector2 b = pts[tris[i + 1]];
                    Vector2 c = pts[tris[i + 2]];
                    Vector3 p0 = new Vector3(a.x, a.y, -halfD);
                    Vector3 p1 = new Vector3(b.x, b.y, -halfD);
                    Vector3 p2 = new Vector3(c.x, c.y, -halfD);
                    Vector2 u0 = RemapUv(new Vector2((a.x - min.x) / spanX, (a.y - min.y) / spanY), uvRect);
                    Vector2 u1 = RemapUv(new Vector2((b.x - min.x) / spanX, (b.y - min.y) / spanY), uvRect);
                    Vector2 u2 = RemapUv(new Vector2((c.x - min.x) / spanX, (c.y - min.y) / spanY), uvRect);
                    AddOrientedFlatTri(builder, p0, p1, p2, u0, u1, u2, Vector3.back, submesh);
                }
            }
            if (capBack)
            {
                for (int i = 0; i + 2 < tris.Count; i += 3)
                {
                    Vector2 a = pts[tris[i]];
                    Vector2 b = pts[tris[i + 1]];
                    Vector2 c = pts[tris[i + 2]];
                    Vector3 p0 = new Vector3(a.x, a.y, halfD);
                    Vector3 p1 = new Vector3(b.x, b.y, halfD);
                    Vector3 p2 = new Vector3(c.x, c.y, halfD);
                    Vector2 u0 = RemapUv(new Vector2((a.x - min.x) / spanX, (a.y - min.y) / spanY), uvRect);
                    Vector2 u1 = RemapUv(new Vector2((b.x - min.x) / spanX, (b.y - min.y) / spanY), uvRect);
                    Vector2 u2 = RemapUv(new Vector2((c.x - min.x) / spanX, (c.y - min.y) / spanY), uvRect);
                    AddOrientedFlatTri(builder, p0, p1, p2, u0, u1, u2, Vector3.forward, submesh);
                }
            }

            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % n];
                Vector2 edge = b - a;
                Vector3 outward = new Vector3(edge.y, -edge.x, 0.0f).normalized;
                Vector3 f0 = new Vector3(a.x, a.y, -halfD);
                Vector3 f1 = new Vector3(b.x, b.y, -halfD);
                Vector3 b0 = new Vector3(a.x, a.y, halfD);
                Vector3 b1 = new Vector3(b.x, b.y, halfD);
                float u0f = i / (float)n;
                float u1f = (i + 1) / (float)n;
                AddOrientedFlatQuad(
                    builder, f0, f1, b1, b0,
                    RemapUv(new Vector2(u0f, 0.0f), uvRect),
                    RemapUv(new Vector2(u1f, 0.0f), uvRect),
                    RemapUv(new Vector2(u1f, 1.0f), uvRect),
                    RemapUv(new Vector2(u0f, 1.0f), uvRect),
                    outward, submesh
                );
            }
        }

        private static Vector2[] EnsureCcwPolygon2D(Vector2[] polygon)
        {
            float area2 = 0.0f;
            for (int i = 0; i < polygon.Length; i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[(i + 1) % polygon.Length];
                area2 += a.x * b.y - b.x * a.y;
            }
            if (area2 >= 0.0f)
            {
                return polygon;
            }
            Vector2[] reversed = new Vector2[polygon.Length];
            for (int i = 0; i < polygon.Length; i++)
            {
                reversed[i] = polygon[polygon.Length - 1 - i];
            }
            return reversed;
        }

        private static List<int> TriangulateCcwPolygon2D(Vector2[] pts)
        {
            List<int> result = new List<int>((pts.Length - 2) * 3);
            List<int> rem = new List<int>(pts.Length);
            for (int i = 0; i < pts.Length; i++)
            {
                rem.Add(i);
            }

            int guard = 0;
            int maxGuard = pts.Length * pts.Length + 8;
            while (rem.Count > 3 && guard++ < maxGuard)
            {
                bool clipped = false;
                for (int i = 0; i < rem.Count; i++)
                {
                    int prev = rem[(i + rem.Count - 1) % rem.Count];
                    int curr = rem[i];
                    int next = rem[(i + 1) % rem.Count];
                    Vector2 a = pts[prev];
                    Vector2 b = pts[curr];
                    Vector2 c = pts[next];
                    float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (cross <= 1e-6f)
                    {
                        continue;
                    }
                    bool containsOther = false;
                    for (int k = 0; k < rem.Count; k++)
                    {
                        int vi = rem[k];
                        if (vi == prev || vi == curr || vi == next) continue;
                        if (PointInTriangle2D(pts[vi], a, b, c))
                        {
                            containsOther = true;
                            break;
                        }
                    }
                    if (!containsOther)
                    {
                        result.Add(prev);
                        result.Add(curr);
                        result.Add(next);
                        rem.RemoveAt(i);
                        clipped = true;
                        break;
                    }
                }
                if (!clipped)
                {
                    break;
                }
            }
            if (rem.Count == 3)
            {
                result.Add(rem[0]);
                result.Add(rem[1]);
                result.Add(rem[2]);
            }
            return result;
        }

        private static bool PointInTriangle2D(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float c1 = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            float c2 = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x);
            float c3 = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
            return c1 >= -1e-6f && c2 >= -1e-6f && c3 >= -1e-6f;
        }

        private static void AddOrientedFlatTri(
            ProceduralMeshBuilder builder,
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector2 uv0,
            Vector2 uv1,
            Vector2 uv2,
            Vector3 desiredOutward,
            int submesh
        )
        {
            Vector3 cross = Vector3.Cross(p1 - p0, p2 - p0);
            if (Vector3.Dot(cross, desiredOutward) < 0.0f)
            {
                builder.AddFlatTriangle(p0, p2, p1, uv0, uv2, uv1, submesh);
            }
            else
            {
                builder.AddFlatTriangle(p0, p1, p2, uv0, uv1, uv2, submesh);
            }
        }

        private static void AddOrientedFlatQuad(
            ProceduralMeshBuilder builder,
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            Vector2 uv0,
            Vector2 uv1,
            Vector2 uv2,
            Vector2 uv3,
            Vector3 desiredOutward,
            int submesh
        )
        {
            AddOrientedFlatTri(builder, p0, p1, p2, uv0, uv1, uv2, desiredOutward, submesh);
            AddOrientedFlatTri(builder, p0, p2, p3, uv0, uv2, uv3, desiredOutward, submesh);
        }

        public static float DeterministicNoise3D(Vector3 p)
        {
            float a = Mathf.Sin(p.x * 12.9898f + p.y * 78.233f + p.z * 37.719f) * 43758.5453f;
            float f1 = a - Mathf.Floor(a);
            float b = Mathf.Sin(p.x * 1.9f + p.z * 2.3f) * Mathf.Cos(p.y * 2.1f - p.x * 1.4f) * 0.5f + 0.5f;
            return b * 0.72f + f1 * 0.28f;
        }
    }
}
