using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Scatters camera-facing leaf quads over the SURFACE of a mesh (a bush, a tree crown, ...).
/// It uses the same GPU-instancing approach and the same shader (Custom/GrassBlade) as GrassSpawner,
/// but instead of raycasting straight down, it picks random points on the mesh triangles.
/// That way the sides (and top) of a sphere get leaves too.
///
/// The leaf positions are baked in world space at Start, so the bush should not move.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
public class FoliageSpawner : MonoBehaviour
{
    [Header("Leaf Settings")]
    [Tooltip("How many leaves to try to place. Fewer may be placed if Min Distance is too large.")]
    public int leafCount = 150;
    [Tooltip("Mesh for one leaf. Use Unity's built-in Quad (it is centered, unlike a grass blade).")]
    public Mesh leafMesh;
    [Tooltip("A COPY of the grass material (Custom/GrassBlade) set up for leaves.")]
    public Material leafMaterial;

    [Header("Placement")]
    [Tooltip("Minimum distance between two leaves in world units. 0 = fully random.")]
    public float minDistance = 0.2f;
    [Tooltip("Pushes each leaf slightly outwards from the surface (helps avoid self-shadowing).")]
    public float surfaceOffset = 0.05f;
    [Tooltip("Skip leaves that face downwards. -1 keeps everything, 0 keeps only the upper half.")]
    [Range(-1f, 1f)] public float minUpwardFacing = -0.5f;
    [Tooltip("Same seed = same leaf layout every time you press Play.")]
    public int seed = 1234;

    [Header("Leaf Size")]
    public float minSize = 0.4f;
    public float maxSize = 0.6f;

    // DrawMeshInstanced supports a maximum of 1023 instances per draw call.
    private const int _maxInstancesPerBatch = 1023;

    private readonly List<Matrix4x4[]> _matrixBatches = new List<Matrix4x4[]>();
    private readonly List<Vector4[]> _normalBatches = new List<Vector4[]>();
    private MaterialPropertyBlock _mpb;

    private void Start()
    {
        if (leafMesh == null || leafMaterial == null)
        {
            Debug.LogError("FoliageSpawner: Leaf Mesh or Leaf Material not assigned in the Inspector.");
            return;
        }

        _mpb = new MaterialPropertyBlock();
        GenerateLeaves();
    }

    private void GenerateLeaves()
    {
        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null) return;

        // Copy the mesh data into world space once, so scaling/rotating the object is handled for us.
        Vector3[] verts = mesh.vertices;
        Vector3[] normals = mesh.normals;
        int[] tris = mesh.triangles;
        int triCount = tris.Length / 3;
        if (triCount == 0 || normals.Length != verts.Length) return;

        Matrix4x4 localToWorld = transform.localToWorldMatrix;
        Matrix4x4 normalMatrix = localToWorld.inverse.transpose; // correct way to transform normals
        for (int i = 0; i < verts.Length; i++)
        {
            verts[i] = localToWorld.MultiplyPoint3x4(verts[i]);
            normals[i] = normalMatrix.MultiplyVector(normals[i]).normalized;
        }

        // Running total of triangle areas, so that big triangles are picked more often.
        // This is what makes the leaves evenly spread over the whole surface.
        float[] cumulativeArea = new float[triCount];
        float totalArea = 0f;
        for (int i = 0; i < triCount; i++)
        {
            Vector3 a = verts[tris[i * 3]];
            Vector3 b = verts[tris[i * 3 + 1]];
            Vector3 c = verts[tris[i * 3 + 2]];
            totalArea += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            cumulativeArea[i] = totalArea;
        }

        var positions = new List<Vector3>();
        var leafNormals = new List<Vector3>();
        float minDistSqr = minDistance * minDistance;

        // Use our own seed, then restore Unity's random state so other scripts aren't affected.
        Random.State previousState = Random.state;
        Random.InitState(seed);

        int attempts = leafCount * 30;
        while (positions.Count < leafCount && attempts-- > 0)
        {
            // 1) Pick a random triangle (weighted by area).
            float pick = Random.value * totalArea;
            int tri = System.Array.BinarySearch(cumulativeArea, pick);
            if (tri < 0) tri = ~tri;
            tri = Mathf.Min(tri, triCount - 1);

            int i0 = tris[tri * 3];
            int i1 = tris[tri * 3 + 1];
            int i2 = tris[tri * 3 + 2];

            // 2) Pick a random point inside that triangle (barycentric coordinates).
            float u = Random.value;
            float v = Random.value;
            if (u + v > 1f) { u = 1f - u; v = 1f - v; }
            float w = 1f - u - v;

            Vector3 point = w * verts[i0] + u * verts[i1] + v * verts[i2];
            // Smoothly blended vertex normals, so lighting looks like one round shape.
            Vector3 normal = (w * normals[i0] + u * normals[i1] + v * normals[i2]).normalized;

            if (normal.y < minUpwardFacing) continue;

            Vector3 candidate = point + normal * surfaceOffset;

            // 3) Reject the leaf if it is too close to one we already placed.
            bool tooClose = false;
            if (minDistSqr > 0f)
            {
                for (int k = 0; k < positions.Count; k++)
                {
                    if ((positions[k] - candidate).sqrMagnitude < minDistSqr)
                    {
                        tooClose = true;
                        break;
                    }
                }
            }
            if (tooClose) continue;

            positions.Add(candidate);
            leafNormals.Add(normal);
        }

        // Turn the list into batches of at most 1023 instances (same as GrassSpawner).
        for (int start = 0; start < positions.Count; start += _maxInstancesPerBatch)
        {
            int batchSize = Mathf.Min(_maxInstancesPerBatch, positions.Count - start);
            Matrix4x4[] matrices = new Matrix4x4[batchSize];
            Vector4[] normalArray = new Vector4[batchSize];

            for (int j = 0; j < batchSize; j++)
            {
                // The shader turns each quad into a camera-facing billboard,
                // so only position and size matter here (rotation is ignored).
                float size = Random.Range(minSize, maxSize);
                matrices[j] = Matrix4x4.TRS(positions[start + j], Quaternion.identity, new Vector3(size, size, 1f));

                // The shader lights each leaf using this normal (same slot the grass uses for terrain normal).
                Vector3 n = leafNormals[start + j];
                normalArray[j] = new Vector4(n.x, n.y, n.z, 0f);
            }

            _matrixBatches.Add(matrices);
            _normalBatches.Add(normalArray);
        }

        Random.state = previousState;

        if (positions.Count < leafCount)
        {
            Debug.LogWarning($"FoliageSpawner: only placed {positions.Count} of {leafCount} leaves. " +
                             "Lower Min Distance or the leaf size to fit more.");
        }
    }

    private void Update()
    {
        if (leafMesh == null || leafMaterial == null || _matrixBatches.Count == 0) return;

        for (int i = 0; i < _matrixBatches.Count; i++)
        {
            _mpb.SetVectorArray("_TerrainNormal", _normalBatches[i]);
            Graphics.DrawMeshInstanced(leafMesh, 0, leafMaterial, _matrixBatches[i],
                _matrixBatches[i].Length, _mpb, ShadowCastingMode.Off, false);
        }
    }
}