using UnityEngine;
using UnityEditor;

namespace BloodyHell.Editor
{
    /// <summary>
    /// Bakes a watertight, signed 3D Euclidean Distance Field (Texture3D) from a Unity Terrain heightmap
    /// for use with VFX Graph's Collision (Signed Distance Field) block.
    /// </summary>
    public static class TerrainSDFBaker
    {
        public const string DefaultOutputPath = "Assets/FastTerrainAssets/BossTerrain_2.asset";
        public const int Resolution = 128;
        public static readonly Vector3 BoxCenter = new Vector3(0f, 25f, 0f);
        public const float BoxSize = 256f;

        private const float InfDist = 1e12f;

        [MenuItem("Tools/Bloody Hell/Bake Terrain SDF (BossTerrain)")]
        public static void BakeBossTerrainMenu()
        {
            Terrain terrain = null;
            GameObject bossTerrainObj = GameObject.Find("BossTerrain");
            if (bossTerrainObj != null)
                terrain = bossTerrainObj.GetComponent<Terrain>();

            if (terrain == null)
                terrain = Terrain.activeTerrain;

            if (terrain == null)
            {
                Debug.LogError("[TerrainSDFBaker] No Terrain found in the active scene.");
                return;
            }

            BakeTerrainSDF(terrain, DefaultOutputPath, Resolution, BoxCenter, BoxSize);
        }

        public static Texture3D BakeTerrainSDF(Terrain terrain, string assetPath, int res, Vector3 boxCenter, float boxSize)
        {
            TerrainData data = terrain.terrainData;
            Vector3 terrainOrigin = terrain.transform.position;
            Vector3 terrainSize = data.size;
            float voxelSize = boxSize / res;
            Vector3 boxMin = boxCenter - Vector3.one * (boxSize * 0.5f);

            int total = res * res * res;
            float[] outsideDistSq = new float[total];
            float[] insideDistSq = new float[total];
            bool[] isOutside = new bool[total];

            // Precompute terrain world height for each (x, z) column
            float[,] columnHeight = new float[res, res];
            for (int z = 0; z < res; z++)
            {
                float wz = boxMin.z + (z + 0.5f) * voxelSize;
                float nz = Mathf.Clamp01((wz - terrainOrigin.z) / terrainSize.z);
                for (int x = 0; x < res; x++)
                {
                    float wx = boxMin.x + (x + 0.5f) * voxelSize;
                    float nx = Mathf.Clamp01((wx - terrainOrigin.x) / terrainSize.x);
                    columnHeight[x, z] = terrainOrigin.y + data.GetInterpolatedHeight(nx, nz);
                }
            }

            // Initialize seed arrays for outside (above terrain) and inside (below terrain)
            for (int z = 0; z < res; z++)
            {
                for (int y = 0; y < res; y++)
                {
                    float wy = boxMin.y + (y + 0.5f) * voxelSize;
                    int yOffset = y * res + z * res * res;
                    for (int x = 0; x < res; x++)
                    {
                        int idx = x + yOffset;
                        bool outside = wy > columnHeight[x, z];
                        isOutside[idx] = outside;
                        outsideDistSq[idx] = outside ? InfDist : 0f;
                        insideDistSq[idx] = outside ? 0f : InfDist;
                    }
                }
            }

            // Compute exact 3D Euclidean Distance Transform in voxel units
            ComputeEDT3D(outsideDistSq, res);
            ComputeEDT3D(insideDistSq, res);

            // Combine into signed distance normalized by boxSize (VFX Graph SDF convention)
            Color[] colors = new Color[total];
            float minVal = float.MaxValue;
            float maxVal = float.MinValue;
            float invBoxSize = 1f / boxSize;

            for (int i = 0; i < total; i++)
            {
                // Subtract 0.5 voxel so the zero-crossing sits cleanly on the boundary between voxels
                float distVoxels = isOutside[i]
                    ? Mathf.Max(0f, Mathf.Sqrt(outsideDistSq[i]) - 0.5f)
                    : -Mathf.Max(0f, Mathf.Sqrt(insideDistSq[i]) - 0.5f);

                float normalized = distVoxels * voxelSize * invBoxSize;
                if (normalized < minVal) minVal = normalized;
                if (normalized > maxVal) maxVal = normalized;
                colors[i] = new Color(normalized, 0f, 0f, 1f);
            }

            // Update existing Texture3D asset in place to preserve GUID, or create a new one
            Texture3D existing = AssetDatabase.LoadAssetAtPath<Texture3D>(assetPath);
            Texture3D tex3d;
            if (existing != null && existing.width == res && existing.height == res && existing.depth == res && existing.format == TextureFormat.RHalf)
            {
                tex3d = existing;
            }
            else
            {
                tex3d = new Texture3D(res, res, res, TextureFormat.RHalf, false);
                tex3d.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            }

            tex3d.wrapMode = TextureWrapMode.Clamp;
            tex3d.filterMode = FilterMode.Bilinear;
            tex3d.SetPixels(colors);
            tex3d.Apply(false, false);

            if (existing == null)
            {
                AssetDatabase.CreateAsset(tex3d, assetPath);
            }
            else if (existing != tex3d)
            {
                EditorUtility.CopySerialized(tex3d, existing);
                Object.DestroyImmediate(tex3d);
                tex3d = existing;
            }

            EditorUtility.SetDirty(tex3d);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[TerrainSDFBaker] Baked {res}x{res}x{res} signed SDF to '{assetPath}'. Normalized range: [{minVal:F4}, {maxVal:F4}], BoxCenter={boxCenter}, BoxSize={boxSize}");
            return tex3d;
        }

        private static void ComputeEDT3D(float[] f, int n)
        {
            float[] line = new float[n];
            float[] d = new float[n];
            int[] v = new int[n];
            float[] z = new float[n + 1];

            // Pass X
            for (int zIdx = 0; zIdx < n; zIdx++)
            {
                for (int yIdx = 0; yIdx < n; yIdx++)
                {
                    int baseIdx = (zIdx * n + yIdx) * n;
                    for (int x = 0; x < n; x++) line[x] = f[baseIdx + x];
                    EDT1D(line, d, v, z, n);
                    for (int x = 0; x < n; x++) f[baseIdx + x] = d[x];
                }
            }

            // Pass Y
            for (int zIdx = 0; zIdx < n; zIdx++)
            {
                for (int xIdx = 0; xIdx < n; xIdx++)
                {
                    int baseIdx = zIdx * n * n + xIdx;
                    for (int y = 0; y < n; y++) line[y] = f[baseIdx + y * n];
                    EDT1D(line, d, v, z, n);
                    for (int y = 0; y < n; y++) f[baseIdx + y * n] = d[y];
                }
            }

            // Pass Z
            for (int yIdx = 0; yIdx < n; yIdx++)
            {
                for (int xIdx = 0; xIdx < n; xIdx++)
                {
                    int baseIdx = yIdx * n + xIdx;
                    int stride = n * n;
                    for (int zz = 0; zz < n; zz++) line[zz] = f[baseIdx + zz * stride];
                    EDT1D(line, d, v, z, n);
                    for (int zz = 0; zz < n; zz++) f[baseIdx + zz * stride] = d[zz];
                }
            }
        }

        // Felzenszwalb & Huttenlocher 1D squared Euclidean distance transform
        private static void EDT1D(float[] f, float[] d, int[] v, float[] z, int n)
        {
            int k = 0;
            v[0] = 0;
            z[0] = -InfDist;
            z[1] = InfDist;

            for (int q = 1; q < n; q++)
            {
                float s;
                while (true)
                {
                    int r = v[k];
                    s = ((f[q] + q * q) - (f[r] + r * r)) / (2f * (q - r));
                    if (s > z[k]) break;
                    k--;
                }
                k++;
                v[k] = q;
                z[k] = s;
                z[k + 1] = InfDist;
            }

            k = 0;
            for (int q = 0; q < n; q++)
            {
                while (z[k + 1] < q) k++;
                int r = v[k];
                float diff = q - r;
                d[q] = diff * diff + f[r];
            }
        }
    }
}
