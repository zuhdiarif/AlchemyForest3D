using UnityEngine;
using UnityEngine.Rendering;

namespace AlchemyForest.Procedural
{
    public enum ProceduralPrimitiveKind
    {
        Quad = 0,
        Sphere = 1,
        Cylinder = 2,
        ShowcaseFlaskBody = 3,
        ShowcaseFlaskNeck = 4,
        ShowcaseFlaskCork = 5
    }

    public static class ProceduralRuntimePrimitives
    {
        private static Mesh _quadMesh;
        private static Mesh _sphereMesh;
        private static Mesh _cylinderMesh;
        private static Mesh _showcaseFlaskBodyMesh;
        private static Mesh _showcaseFlaskNeckMesh;
        private static Mesh _showcaseFlaskCorkMesh;

        public static Mesh QuadMesh
        {
            get
            {
                if (_quadMesh == null)
                {
                    ProceduralMeshBuilder b = new ProceduralMeshBuilder();
                    ProceduralGeometryPrimitives.AddQuad(b, 1.0f, 1.0f);
                    _quadMesh = b.BuildMesh("Proc_RuntimeQuad");
                    _quadMesh.hideFlags = HideFlags.HideAndDontSave;
                }
                return _quadMesh;
            }
        }

        public static Mesh UnitSphereMesh
        {
            get
            {
                if (_sphereMesh == null)
                {
                    ProceduralMeshBuilder b = new ProceduralMeshBuilder();
                    ProceduralGeometryPrimitives.AddUvSphere(b, Vector3.zero, new Vector3(0.5f, 0.5f, 0.5f), 16, 12, false);
                    _sphereMesh = b.BuildMesh("Proc_RuntimeSphere");
                    _sphereMesh.hideFlags = HideFlags.HideAndDontSave;
                }
                return _sphereMesh;
            }
        }

        public static Mesh UnitCylinderMesh
        {
            get
            {
                if (_cylinderMesh == null)
                {
                    ProceduralMeshBuilder b = new ProceduralMeshBuilder();
                    ProceduralGeometryPrimitives.AddCylinder(b, Vector3.zero, 0.5f, 2.0f, 20, false);
                    _cylinderMesh = b.BuildMesh("Proc_RuntimeCylinder");
                    _cylinderMesh.hideFlags = HideFlags.HideAndDontSave;
                }
                return _cylinderMesh;
            }
        }

        public static Mesh ShowcaseFlaskBodyMesh
        {
            get
            {
                if (_showcaseFlaskBodyMesh == null)
                {
                    ProceduralMeshBuilder b = new ProceduralMeshBuilder();
                    Vector2[] profile =
                    {
                        new Vector2(0.0f, -0.17f),
                        new Vector2(0.11f, -0.17f),
                        new Vector2(0.17f, -0.09f),
                        new Vector2(0.17f, 0.02f),
                        new Vector2(0.10f, 0.12f),
                        new Vector2(0.055f, 0.16f),
                        new Vector2(0.0f, 0.16f)
                    };
                    ProceduralGeometryPrimitives.AddLathe(b, profile, 12, true);
                    _showcaseFlaskBodyMesh = b.BuildMesh("Proc_ShowcaseFlaskBody");
                    _showcaseFlaskBodyMesh.hideFlags = HideFlags.HideAndDontSave;
                }
                return _showcaseFlaskBodyMesh;
            }
        }

        public static Mesh ShowcaseFlaskNeckMesh
        {
            get
            {
                if (_showcaseFlaskNeckMesh == null)
                {
                    ProceduralMeshBuilder b = new ProceduralMeshBuilder();
                    Vector2[] profile =
                    {
                        new Vector2(0.055f, 0.0f),
                        new Vector2(0.062f, 0.0f),
                        new Vector2(0.060f, 0.10f),
                        new Vector2(0.082f, 0.13f),
                        new Vector2(0.066f, 0.13f),
                        new Vector2(0.048f, 0.10f),
                        new Vector2(0.048f, 0.0f)
                    };
                    ProceduralGeometryPrimitives.AddLathe(b, profile, 12, true);
                    _showcaseFlaskNeckMesh = b.BuildMesh("Proc_ShowcaseFlaskNeck");
                    _showcaseFlaskNeckMesh.hideFlags = HideFlags.HideAndDontSave;
                }
                return _showcaseFlaskNeckMesh;
            }
        }

        public static Mesh ShowcaseFlaskCorkMesh
        {
            get
            {
                if (_showcaseFlaskCorkMesh == null)
                {
                    ProceduralMeshBuilder b = new ProceduralMeshBuilder();
                    Vector2[] profile =
                    {
                        new Vector2(0.0f, 0.0f),
                        new Vector2(0.050f, 0.0f),
                        new Vector2(0.066f, 0.09f),
                        new Vector2(0.0f, 0.09f)
                    };
                    ProceduralGeometryPrimitives.AddLathe(b, profile, 10, true);
                    _showcaseFlaskCorkMesh = b.BuildMesh("Proc_ShowcaseFlaskCork");
                    _showcaseFlaskCorkMesh.hideFlags = HideFlags.HideAndDontSave;
                }
                return _showcaseFlaskCorkMesh;
            }
        }

        public static Mesh GetMesh(ProceduralPrimitiveKind kind)
        {
            switch (kind)
            {
                case ProceduralPrimitiveKind.Quad: return QuadMesh;
                case ProceduralPrimitiveKind.Sphere: return UnitSphereMesh;
                case ProceduralPrimitiveKind.Cylinder: return UnitCylinderMesh;
                case ProceduralPrimitiveKind.ShowcaseFlaskBody: return ShowcaseFlaskBodyMesh;
                case ProceduralPrimitiveKind.ShowcaseFlaskNeck: return ShowcaseFlaskNeckMesh;
                case ProceduralPrimitiveKind.ShowcaseFlaskCork: return ShowcaseFlaskCorkMesh;
                default: return QuadMesh;
            }
        }

        public static GameObject CreateMeshObject(
            string name,
            ProceduralPrimitiveKind kind,
            Material material = null,
            bool castShadows = false,
            bool receiveShadows = false
        )
        {
            GameObject go = new GameObject(name);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetMesh(kind);
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            if (material != null)
            {
                mr.sharedMaterial = material;
            }
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            return go;
        }
    }
}
