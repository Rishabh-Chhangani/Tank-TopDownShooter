using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Procedurally spawns cover, sandbags, and interactive obstacles in the arena
/// based on an ObstacleProfileSO, enforcing tank clearance corridors via GridPlacementManager.
/// </summary>
public class ArenaObstacleGenerator : AbstractMapGenerator
{
    [Header("Profile & Configuration")]
    [SerializeField] private ObstacleProfileSO obstacleProfile;
    [SerializeField] private Vector2Int arenaSize = new Vector2Int(30, 15);
    [SerializeField] private bool useGroundTilemapBounds = true;
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private int borderPadding = 2;

    [Header("Safe Zones")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private int playerSafeRadius = 4;
    [SerializeField] private List<Transform> enemySpawnPoints = new List<Transform>();
    [SerializeField] private int enemySafeRadius = 3;

    [Header("Hierarchy & Spawning")]
    [SerializeField] private Transform obstacleContainer;
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int seed = 0;

    [Header("Runtime Auto-Generation")]
    [Tooltip("If true, automatically generates obstacles on game start if no obstacles are pre-placed.")]
    [SerializeField] private bool generateOnStart = true;

    [Header("Wave Loop Integration")]
    [SerializeField] private bool regenerateOnWavePrep = false;
    [Tooltip("Optional profiles per wave index (Wave 1 = Index 0). If empty, uses ObstacleProfile.")]
    [SerializeField] private List<ObstacleProfileSO> waveProgressionProfiles = new List<ObstacleProfileSO>();

    [Header("Debug & Gizmos")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private bool showGridOccupancy = false;

    private GridPlacementManager _gridManager;
    private readonly List<GameObject> _spawnedInstances = new List<GameObject>();

    public ObstacleProfileSO ObstacleProfile
    {
        get => obstacleProfile;
        set => obstacleProfile = value;
    }

    public Transform ObstacleContainer => obstacleContainer;
    public GridPlacementManager GridManager => _gridManager;
    public IReadOnlyList<GameObject> SpawnedInstances => _spawnedInstances;

    private void Awake()
    {
        if (regenerateOnWavePrep)
        {
            var waveManager = FindObjectOfType<WaveManager>();
            if (waveManager != null)
            {
                waveManager.OnStateChanged += HandleWaveStateChanged;
            }
        }
    }

    private void Start()
    {
        if (generateOnStart)
        {
            EnsureObstacleContainer();
            if (obstacleContainer.childCount == 0)
            {
                GenerateMap();
            }
        }
    }

    private void OnDestroy()
    {
        if (regenerateOnWavePrep)
        {
            var waveManager = FindObjectOfType<WaveManager>();
            if (waveManager != null)
            {
                waveManager.OnStateChanged -= HandleWaveStateChanged;
            }
        }
    }

    private void HandleWaveStateChanged(WaveManager.WaveStates state)
    {
        if (state == WaveManager.WaveStates.WavePrep)
        {
            var waveManager = FindObjectOfType<WaveManager>();
            if (waveManager != null && waveProgressionProfiles != null && waveProgressionProfiles.Count > 0)
            {
                int waveIdx = Mathf.Clamp(waveManager.CurrentWave - 1, 0, waveProgressionProfiles.Count - 1);
                if (waveProgressionProfiles[waveIdx] != null)
                {
                    obstacleProfile = waveProgressionProfiles[waveIdx];
                }
            }

            GenerateMap();
        }
    }

    public override void GenerateMap()
    {
        // For actual gameplay levels (like Lvl-1), we preserve the pre-designed Ground tilemap
        // and generate only the obstacle layer.
        RunProceduralGeneration();
    }

    protected override void RunProceduralGeneration()
    {
        if (obstacleProfile == null)
        {
            Debug.LogWarning("[ArenaObstacleGenerator] No ObstacleProfileSO assigned. Aborting obstacle generation.", this);
            return;
        }

        // 1. Clear any previously spawned obstacles
        ClearObstacles();

        // 2. Set seed if not random
        if (!useRandomSeed)
        {
            Random.InitState(seed);
        }

        // 3. Resolve Arena Bounds
        BoundsInt arenaBounds = ResolveArenaBounds();

        // 4. Resolve Safe Zone Centers
        Vector2Int playerGridPos = ResolvePlayerSpawnGridPos();
        List<Vector2Int> enemyGridPositions = ResolveEnemySpawnGridPositions();

        // 5. Initialize the Grid Placement Manager
        _gridManager = new GridPlacementManager();
        _gridManager.Initialize(
            arenaBounds,
            borderPadding,
            playerGridPos,
            playerSafeRadius,
            enemyGridPositions,
            enemySafeRadius
        );

        // 6. Ensure Container exists
        EnsureObstacleContainer();

        // 7. Determine Target Count from Profile
        int minCount = Mathf.Min(obstacleProfile.TargetObstacleCount.x, obstacleProfile.TargetObstacleCount.y);
        int maxCount = Mathf.Max(obstacleProfile.TargetObstacleCount.x, obstacleProfile.TargetObstacleCount.y);
        int targetCount = Random.Range(minCount, maxCount + 1);

        // 8. Execute Generation Loop
        ExecutePlacement(targetCount);
    }

    private void ExecutePlacement(int targetCount)
    {
        List<Vector2Int> candidates = _gridManager.GetEmptyCandidateCells();
        if (candidates.Count == 0)
        {
            Debug.LogWarning("[ArenaObstacleGenerator] No empty candidate cells available in arena.", this);
            return;
        }

        // Shuffle candidates using Fisher-Yates
        Shuffle(candidates);

        int placedNodes = 0;

        foreach (var cellPos in candidates)
        {
            if (placedNodes >= targetCount)
                break;

            bool canSpawnFormation = obstacleProfile.AllowedFormations != null
                                  && obstacleProfile.AllowedFormations.Count > 0
                                  && Random.value < obstacleProfile.FormationChance;

            if (canSpawnFormation)
            {
                FormationDefinitionSO formation = SelectWeightedFormation(obstacleProfile.AllowedFormations);
                if (formation != null && _gridManager.CanPlaceFormation(cellPos, formation))
                {
                    _gridManager.PlaceFormation(cellPos, formation);
                    SpawnFormationPrefabs(cellPos, formation);
                    placedNodes++;
                    continue;
                }
            }

            // Standalone obstacle placement
            if (obstacleProfile.AllowedObstacles != null && obstacleProfile.AllowedObstacles.Count > 0)
            {
                ObstacleDefinitionSO obstacle = SelectWeightedObstacle(obstacleProfile.AllowedObstacles);
                if (obstacle != null && _gridManager.CanPlaceObstacle(cellPos, obstacle))
                {
                    _gridManager.PlaceObstacle(cellPos, obstacle);
                    SpawnObstaclePrefab(cellPos, obstacle);
                    placedNodes++;
                }
            }
        }

        Debug.Log($"[ArenaObstacleGenerator] Generated {placedNodes}/{targetCount} obstacle nodes successfully.");
    }

    private void SpawnObstaclePrefab(Vector2Int globalGridPos, ObstacleDefinitionSO obstacle)
    {
        if (obstacle == null || obstacle.Prefab == null)
            return;

        Vector3 worldPos = GridToWorldPosition(globalGridPos);
        GameObject instance = Instantiate(obstacle.Prefab, worldPos, Quaternion.identity, obstacleContainer);
        instance.name = $"{obstacle.ObstacleName}_{globalGridPos.x}_{globalGridPos.y}";
        _spawnedInstances.Add(instance);
    }

    private void SpawnFormationPrefabs(Vector2Int globalRootPos, FormationDefinitionSO formation)
    {
        if (formation == null)
            return;

        GameObject formationGroup = new GameObject($"Formation_{formation.FormationName}_{globalRootPos.x}_{globalRootPos.y}");
        formationGroup.transform.SetParent(obstacleContainer, false);
        _spawnedInstances.Add(formationGroup);

        foreach (var element in formation.Elements)
        {
            if (element.obstacle == null || element.obstacle.Prefab == null)
                continue;

            Vector2Int elementGridPos = globalRootPos + element.relativeOffset;
            Vector3 worldPos = GridToWorldPosition(elementGridPos);

            GameObject instance = Instantiate(element.obstacle.Prefab, worldPos, Quaternion.identity, formationGroup.transform);
            instance.name = $"{element.obstacle.ObstacleName}_{element.relativeOffset.x}_{element.relativeOffset.y}";
            _spawnedInstances.Add(instance);
        }
    }

    public Vector3 GridToWorldPosition(Vector2Int globalGridPos)
    {
        if (groundTilemap != null)
        {
            Vector3 cellCenter = groundTilemap.GetCellCenterWorld(new Vector3Int(globalGridPos.x, globalGridPos.y, 0));
            return new Vector3(cellCenter.x, cellCenter.y, 0f);
        }

        return new Vector3(globalGridPos.x + 0.5f, globalGridPos.y + 0.5f, 0f);
    }

    public Vector2Int WorldToGridPosition(Vector3 worldPos)
    {
        if (groundTilemap != null)
        {
            Vector3Int cell = groundTilemap.WorldToCell(worldPos);
            return new Vector2Int(cell.x, cell.y);
        }

        return new Vector2Int(Mathf.FloorToInt(worldPos.x), Mathf.FloorToInt(worldPos.y));
    }

    private BoundsInt ResolveArenaBounds()
    {
        if (useGroundTilemapBounds && groundTilemap == null)
        {
            var groundObj = GameObject.Find("Ground");
            if (groundObj != null)
            {
                groundTilemap = groundObj.GetComponent<Tilemap>();
            }
        }

        if (useGroundTilemapBounds && groundTilemap != null)
        {
            groundTilemap.CompressBounds();
            BoundsInt bounds = groundTilemap.cellBounds;
            if (bounds.size.x > 0 && bounds.size.y > 0)
            {
                return bounds;
            }
        }

        // Fallback: centered on startPosition
        int halfW = arenaSize.x / 2;
        int halfH = arenaSize.y / 2;
        return new BoundsInt(startPosition.x - halfW, startPosition.y - halfH, 0, arenaSize.x, arenaSize.y, 1);
    }

    private Vector2Int ResolvePlayerSpawnGridPos()
    {
        if (playerTransform == null)
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }

        if (playerTransform != null)
        {
            return WorldToGridPosition(playerTransform.position);
        }

        return startPosition;
    }

    private List<Vector2Int> ResolveEnemySpawnGridPositions()
    {
        List<Vector2Int> positions = new List<Vector2Int>();

        if (enemySpawnPoints == null || enemySpawnPoints.Count == 0)
        {
            var spawnObjects = GameObject.FindGameObjectsWithTag("Respawn");
            foreach (var obj in spawnObjects)
            {
                positions.Add(WorldToGridPosition(obj.transform.position));
            }

            // Also check for GameObjects containing Spawn Point in name
            if (positions.Count == 0)
            {
                var allSpawns = FindObjectsOfType<Transform>();
                foreach (var t in allSpawns)
                {
                    if (t != null && t.name.Contains("Spawn Point"))
                    {
                        positions.Add(WorldToGridPosition(t.position));
                    }
                }
            }
        }
        else
        {
            foreach (var t in enemySpawnPoints)
            {
                if (t != null)
                {
                    positions.Add(WorldToGridPosition(t.position));
                }
            }
        }

        return positions;
    }

    private void EnsureObstacleContainer()
    {
        if (obstacleContainer == null)
        {
            var existing = transform.Find("--- Obstacles ---");
            if (existing != null)
            {
                obstacleContainer = existing;
            }
            else
            {
                var newContainer = new GameObject("--- Obstacles ---");
                newContainer.transform.SetParent(transform, false);
                obstacleContainer = newContainer.transform;
            }
        }
    }

    public void ClearObstacles()
    {
        EnsureObstacleContainer();

        if (obstacleContainer != null)
        {
            // Destroy all children cleanly (supports both Editor and Play mode)
            var children = new List<GameObject>();
            foreach (Transform child in obstacleContainer)
            {
                if (child != null)
                {
                    children.Add(child.gameObject);
                }
            }

            foreach (var child in children)
            {
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        _spawnedInstances.Clear();
    }

    private ObstacleDefinitionSO SelectWeightedObstacle(IReadOnlyList<ObstacleDefinitionSO> list)
    {
        if (list == null || list.Count == 0)
            return null;

        float totalWeight = 0f;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null) totalWeight += list[i].SpawnWeight;
        }

        if (totalWeight <= 0f)
            return list[0];

        float roll = Random.Range(0f, totalWeight);
        float current = 0f;

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null) continue;
            current += list[i].SpawnWeight;
            if (roll <= current)
                return list[i];
        }

        return list[list.Count - 1];
    }

    private FormationDefinitionSO SelectWeightedFormation(IReadOnlyList<FormationDefinitionSO> list)
    {
        if (list == null || list.Count == 0)
            return null;

        float totalWeight = 0f;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null) totalWeight += list[i].SpawnWeight;
        }

        if (totalWeight <= 0f)
            return list[0];

        float roll = Random.Range(0f, totalWeight);
        float current = 0f;

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null) continue;
            current += list[i].SpawnWeight;
            if (roll <= current)
                return list[i];
        }

        return list[list.Count - 1];
    }

    private static void Shuffle<T>(IList<T> list)
    {
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = Random.Range(0, n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos)
            return;

        // Draw Arena Bounds
        BoundsInt bounds = ResolveArenaBounds();
        Vector3 minPos = GridToWorldPosition(new Vector2Int(bounds.xMin, bounds.yMin));
        Vector3 maxPos = GridToWorldPosition(new Vector2Int(bounds.xMax, bounds.yMax));
        Vector3 center = (minPos + maxPos) * 0.5f;
        Vector3 size = new Vector3(Mathf.Abs(maxPos.x - minPos.x), Mathf.Abs(maxPos.y - minPos.y), 0.1f);

        Gizmos.color = new Color(0f, 0.8f, 1f, 0.5f);
        Gizmos.DrawWireCube(center, size);

        // Draw Player Safe Zone
        Vector2Int playerGrid = ResolvePlayerSpawnGridPos();
        Vector3 playerPos = GridToWorldPosition(playerGrid);
        Gizmos.color = new Color(0.2f, 1f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(playerPos, playerSafeRadius);

        // Draw Enemy Spawn Safe Zones
        List<Vector2Int> enemySpawns = ResolveEnemySpawnGridPositions();
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        foreach (var spawnGrid in enemySpawns)
        {
            Vector3 spawnWorld = GridToWorldPosition(spawnGrid);
            Gizmos.DrawWireSphere(spawnWorld, enemySafeRadius);
        }

        // Draw Cell Occupancy if requested and grid is initialized
        if (showGridOccupancy && _gridManager != null)
        {
            foreach (var placed in _gridManager.PlacedObstacles)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawCube(GridToWorldPosition(placed.RootPosition), Vector3.one * 0.8f);
            }
        }
    }
}
