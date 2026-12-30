using System.Collections.Generic;
using UnityEngine;

namespace ApexHorizon.Rendering
{
    /// <summary>
    /// Generates multi-branch organic 3D urban trees and shrubs with custom ApexFoliageSSS
    /// leaf-translucency material and LODGroup support — zero primitive cubes/spheres.
    /// </summary>
    public static class ApexVegetationBuilder
    {
        public static GameObject CreateRealisticTree(Transform parent, string name, Vector3 position, float height, int seed, Material barkMat, Material foliageMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            var rng = new System.Random(seed);

            // 1. Tapered multi-segment organic trunk + primary limbs mesh
            var trunkObj = new GameObject("TrunkAndBranches");
            trunkObj.transform.SetParent(root.transform, false);
            var trunkMF = trunkObj.AddComponent<MeshFilter>();
            trunkMF.sharedMesh = BuildBranchingTrunkMesh(height, rng);
            var trunkMR = trunkObj.AddComponent<MeshRenderer>();
            trunkMR.sharedMaterial = barkMat;

            var trunkCol = trunkObj.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, height * 0.35f, 0f);
            trunkCol.radius = height * 0.055f;
            trunkCol.height = height * 0.7f;

            // 2. Layered organic leaf-cluster canopy using ApexFoliageSSS shader (with wind + backlit translucency)
            var canopyObj = new GameObject("LeafCanopy");
            canopyObj.transform.SetParent(root.transform, false);
            var canopyMF = canopyObj.AddComponent<MeshFilter>();
            canopyMF.sharedMesh = BuildFoliageCanopyMesh(height, rng);
            var canopyMR = canopyObj.AddComponent<MeshRenderer>();
            canopyMR.sharedMaterial = foliageMat;

            // 3. Add LODGroup for scalability across open-world districts
            var lodGroup = root.AddComponent<LODGroup>();
            var lods = new LOD[]
            {
                new LOD(0.18f, new Renderer[] { trunkMR, canopyMR }),
                new LOD(0.03f, new Renderer[] { canopyMR })
            };
            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();

            return root;
        }

        private static Mesh BuildBranchingTrunkMesh(float height, System.Random rng)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float trunkH = height * 0.62f;
            AddTaperedLimb(verts, uvs, tris, Vector3.zero, new Vector3(0f, trunkH, 0f), height * 0.052f, height * 0.022f, 7);

            // 5 primary branches radiating outward
            for (int b = 0; b < 5; b++)
            {
                float angle = (b / 5f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
                float startY = trunkH * (0.58f + (b % 3) * 0.14f);
                Vector3 start = new Vector3(0f, startY, 0f);
                float reach = height * (0.24f + (float)rng.NextDouble() * 0.12f);
                Vector3 end = start + new Vector3(Mathf.Cos(angle) * reach, height * 0.22f, Mathf.Sin(angle) * reach);
                AddTaperedLimb(verts, uvs, tris, start, end, height * 0.024f, height * 0.008f, 5);
            }

            var mesh = new Mesh { name = "ApexTreeTrunk" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static void AddTaperedLimb(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 a, Vector3 b, float rA, float rB, int sides)
        {
            Vector3 dir = (b - a).normalized;
            Vector3 perp1 = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 perp2 = Vector3.Cross(dir, perp1).normalized;

            int baseIdx = verts.Count;
            for (int i = 0; i <= sides; i++)
            {
                float t = (i / (float)sides) * Mathf.PI * 2f;
                Vector3 n = Mathf.Cos(t) * perp1 + Mathf.Sin(t) * perp2;
                verts.Add(a + n * rA);
                uvs.Add(new Vector2(i / (float)sides, 0f));
                verts.Add(b + n * rB);
                uvs.Add(new Vector2(i / (float)sides, 1f));
            }
            for (int i = 0; i < sides; i++)
            {
                int i0 = baseIdx + i * 2;
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                tris.Add(i0 + 2); tris.Add(i0 + 1); tris.Add(i0 + 3);
            }
        }

        private static Mesh BuildFoliageCanopyMesh(float height, System.Random rng)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 18 crossed organic leaf-fan clusters arranged around crown
            int clusters = 18;
            for (int c = 0; c < clusters; c++)
            {
                float angle = (c / (float)clusters) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f;
                float ring = (c < 6) ? 0.14f : ((c < 13) ? 0.28f : 0.08f);
                float yNorm = (c < 6) ? 0.86f : ((c < 13) ? 0.68f : 0.96f);
                Vector3 center = new Vector3(Mathf.Cos(angle) * height * ring, height * yNorm + ((float)rng.NextDouble() - 0.5f) * height * 0.10f, Mathf.Sin(angle) * height * ring);
                float cardSize = height * (0.24f + (float)rng.NextDouble() * 0.10f);

                // 3 intersecting angled leaf-diamond cards per cluster
                for (int k = 0; k < 3; k++)
                {
                    Quaternion rot = Quaternion.Euler((float)rng.NextDouble() * 55f - 27f, angle * Mathf.Rad2Deg + k * 60f, (float)rng.NextDouble() * 40f - 20f);
                    AddLeafCard(verts, uvs, tris, center, rot, cardSize);
                }
            }

            var mesh = new Mesh { name = "ApexTreeCanopy" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static void AddLeafCard(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 center, Quaternion rot, float size)
        {
            int idx = verts.Count;
            float hw = size * 0.55f;
            float hh = size * 0.50f;
            // Diamond-shaped organic leaf cluster silhouette (not a square box!)
            Vector3[] local =
            {
                new Vector3(0f, -hh, 0f),
                new Vector3(-hw, 0f, 0f),
                new Vector3(0f,  hh, 0f),
                new Vector3( hw, 0f, 0f)
            };
            Vector2[] cardUvs = { new(0.5f, 0f), new(0f, 0.5f), new(0.5f, 1f), new(1f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                verts.Add(center + rot * local[i]);
                uvs.Add(cardUvs[i]);
            }
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
        }
    }
}
