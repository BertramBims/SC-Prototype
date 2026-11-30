using System.Collections.Generic;
using StillCursed.Interiors;
using UnityEngine;

public class GrassSpawner : MonoBehaviour
{
    [Header("Grass Settings")]
    [Tooltip("Total number of instances to spawn.")]
    public int grassCount = 10000;
    public Mesh grassMesh;
    public Material grassMaterial;
    
    [Header("Spawn Area")]
    [Tooltip("Center and size of the bounding box for random distribution.")]
    public Bounds spawnArea = new Bounds(Vector3.zero, new Vector3(50, 20, 50));
    public LayerMask terrainLayer = ~0; // Default: Everything

    [Header("Keep clear")]
    [Tooltip("Solid things on these layers block grass: it only grows where terrain is the first thing hit.")]
    [SerializeField] private LayerMask obstacleLayers = ~0;
    [Tooltip("No grass inside buildings.")]
    [SerializeField] private bool keepOutOfBuildings = true;
    [Tooltip("Extra areas to keep clear, such as an exit marker. Only their boxes' footprint counts.")]
    [SerializeField] private BoxCollider[] clearAreas;

    // How many random points to try per blade before giving up on finding open ground.
    private const int attemptsPerBlade = 4;

    private Building[] buildings;

    [Header("Scale Variation")]
    public float minHeight = 0.8f;
    public float maxHeight = 1.2f;

    // DrawMeshInstanced supports a maximum of 1023 instances per draw call.
    private const int _maxInstancesPerBatch = 1023;
    
    // Store batches of instances.
    private List<Matrix4x4[]> _matrixBatches = new List<Matrix4x4[]>();
    private List<Vector4[]> _terrainNormalBatches = new List<Vector4[]>();
    
    private MaterialPropertyBlock _mpb;

    private void Start()
    {
        // Ensure resources are assigned.
        if (grassMesh == null || grassMaterial == null)
        {
            Debug.LogError("GrassSpawner: Mesh or Material not assigned in Inspector.");
            return;
        }

        _mpb = new MaterialPropertyBlock();
        buildings = keepOutOfBuildings
            ? FindObjectsByType<Building>(FindObjectsSortMode.None)
            : new Building[0];
        _GenerateGrass();
    }

    private void _GenerateGrass()
    {
        int instancesLeft = grassCount;
        
        while (instancesLeft > 0)
        {
            int currentBatchSize = Mathf.Min(instancesLeft, _maxInstancesPerBatch);
            
            Matrix4x4[] matrixBatch = new Matrix4x4[currentBatchSize];
            Vector4[] normalBatch = new Vector4[currentBatchSize];

            int validInstances = 0;

            // Add a safety margin of attempts to prevent infinite loops if raycasts fail.
            for (int i = 0; i < currentBatchSize * attemptsPerBlade && validInstances < currentBatchSize; i++)
            {
                // Random point at the top of the bounds.
                Vector3 randomTopPoint = new Vector3(
                    Random.Range(spawnArea.min.x, spawnArea.max.x),
                    spawnArea.max.y,
                    Random.Range(spawnArea.min.z, spawnArea.max.z)
                );

                // Raycast downwards to find the terrain.
                if (TryFindOpenGround(randomTopPoint, out RaycastHit hit))
                {
                    Vector3 spawnPos = hit.point;
                    Vector3 terrainNormal = hit.normal;
                    
                    // Apply random Y rotation to break geometric repetition.
                    Quaternion rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
                    
                    float heightScale = Random.Range(minHeight, maxHeight);
                    Vector3 scale = new Vector3(0.35f, heightScale, 1);

                    // Build TRS matrix.
                    matrixBatch[validInstances] = Matrix4x4.TRS(spawnPos, rotation, scale);
                    // Store terrain normal as a Vector4 for buffer compatibility.
                    normalBatch[validInstances] = new Vector4(terrainNormal.x, terrainNormal.y, terrainNormal.z, 0);

                    validInstances++;
                }
            }

            // Store the batch if valid instances were found.
            if (validInstances > 0)
            {
                // A batch can come up short; trim it so no empty instances are drawn.
                System.Array.Resize(ref matrixBatch, validInstances);
                System.Array.Resize(ref normalBatch, validInstances);

                _matrixBatches.Add(matrixBatch);
                _terrainNormalBatches.Add(normalBatch);
            }

            instancesLeft -= currentBatchSize;
        }
    }

    // True if the first solid thing below the point is terrain, outside buildings and clear areas.
    private bool TryFindOpenGround(Vector3 from, out RaycastHit hit)
    {
        int mask = obstacleLayers | terrainLayer;
        if (!Physics.Raycast(from, Vector3.down, out hit, spawnArea.size.y, mask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        bool isTerrain = (terrainLayer & (1 << hit.collider.gameObject.layer)) != 0;
        return isTerrain && !IsKeptClear(hit.point);
    }

    private bool IsKeptClear(Vector3 point)
    {
        for (int i = 0; i < buildings.Length; i++)
        {
            if (buildings[i].Contains(point))
            {
                return true;
            }
        }

        if (clearAreas == null)
        {
            return false;
        }

        for (int i = 0; i < clearAreas.Length; i++)
        {
            if (clearAreas[i] == null)
            {
                continue;
            }

            Bounds bounds = clearAreas[i].bounds;
            if (bounds.Contains(new Vector3(point.x, bounds.center.y, point.z)))
            {
                return true;
            }
        }

        return false;
    }

    private void Update()
    {
        if (grassMesh == null || grassMaterial == null || _matrixBatches.Count == 0) return;

        // Render all grass batches every frame.
        for (int i = 0; i < _matrixBatches.Count; i++)
        {
            // Inject terrain normals into the material property block.
            _mpb.SetVectorArray("_TerrainNormal", _terrainNormalBatches[i]);
            
            // Draw instances directly to avoid hierarchy overhead.
            Graphics.DrawMeshInstanced(grassMesh, 0, grassMaterial, _matrixBatches[i], _matrixBatches[i].Length, _mpb, UnityEngine.Rendering.ShadowCastingMode.Off, false);
        }
    }

    // Draw a translucent green cube in the Scene View to visualize the spawn bounds.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0, 1, 0, 0.2f);
        Gizmos.DrawCube(spawnArea.center, spawnArea.size);
    }
}