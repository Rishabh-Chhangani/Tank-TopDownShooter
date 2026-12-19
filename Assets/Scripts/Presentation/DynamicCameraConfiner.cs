using Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Dynamically sizes a PolygonCollider2D to match the active Ground Tilemap's bounds
/// and assigns it to CinemachineConfiner2D on start, scene load, or explicit RefreshConfiner() calls.
/// </summary>
public class DynamicCameraConfiner : MonoBehaviour
{
    public static DynamicCameraConfiner Instance { get; private set; }

    [Header("Cinemachine & Bounds References")]
    [Tooltip("Auto-detected from this GameObject if left empty.")]
    [SerializeField] private CinemachineConfiner2D confiner2D;

    [Tooltip("PolygonCollider2D to resize and assign. Uses confiner2D.m_BoundingShape2D or 'CameraConfiner2D' if empty.")]
    [SerializeField] private PolygonCollider2D confinerCollider;

    [Header("Ground Lookup")]
    [Tooltip("Optional explicit Ground Tilemap. If empty, searches active Tilemaps matching groundObjectName.")]
    [SerializeField] private Tilemap groundTilemapOverride;

    [SerializeField] private string groundObjectName = "Ground";
    [SerializeField] private string fallbackConfinerObjectName = "CameraConfiner2D";

    [Header("Initialization")]
    [SerializeField] private bool refreshOnStart = true;
    [SerializeField] private bool refreshOnSceneLoaded = true;

    [Header("Optional Padding (World Units)")]
    [Tooltip("Positive values expand the confiner outward; negative values inset it.")]
    [SerializeField] private Vector2 padding = Vector2.zero;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }

        if (confiner2D == null)
        {
            confiner2D = GetComponent<CinemachineConfiner2D>();
        }
    }

    private void OnEnable()
    {
        if (refreshOnSceneLoaded)
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        if (refreshOnStart)
        {
            RefreshConfiner();
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshConfiner();
    }

    /// <summary>
    /// Finds the active Ground Tilemap and updates the CinemachineConfiner2D bounds.
    /// Returns true if valid bounds were applied.
    /// </summary>
    public bool RefreshConfiner()
    {
        Tilemap targetGround = groundTilemapOverride != null && groundTilemapOverride.gameObject.activeInHierarchy
            ? groundTilemapOverride
            : FindActiveGroundTilemap();

        return RefreshConfiner(targetGround);
    }

    /// <summary>
    /// Updates the CinemachineConfiner2D bounds to match the specified Ground Tilemap.
    /// Returns true if valid bounds were applied.
    /// </summary>
    public bool RefreshConfiner(Tilemap targetGround)
    {
        if (confiner2D == null)
        {
            Debug.LogWarning($"[{nameof(DynamicCameraConfiner)}] No CinemachineConfiner2D found on '{gameObject.name}'.", this);
            return false;
        }

        if (targetGround == null)
        {
            Debug.LogWarning($"[{nameof(DynamicCameraConfiner)}] No active '{groundObjectName}' Tilemap found in scene '{SceneManager.GetActiveScene().name}'.", this);
            return false;
        }

        Bounds localBounds = targetGround.localBounds;
        if (localBounds.size.x <= 0f || localBounds.size.y <= 0f)
        {
            Debug.LogWarning($"[{nameof(DynamicCameraConfiner)}] '{targetGround.name}' Tilemap has empty bounds ({localBounds.size}). Skipping confiner update.", targetGround);
            return false;
        }

        PolygonCollider2D targetCollider = ResolveConfinerCollider();
        if (targetCollider == null)
        {
            Debug.LogWarning($"[{nameof(DynamicCameraConfiner)}] No PolygonCollider2D found for confiner.", this);
            return false;
        }

        UpdateConfinerShape(targetGround, targetCollider);

        confiner2D.m_BoundingShape2D = targetCollider;
        confiner2D.InvalidateCache();
        return true;
    }

    /// <summary>
    /// Updates targetCollider's path from the Ground Tilemap's bounds.
    /// Override this method in a subclass to support non-rectangular/irregular map shapes later.
    /// </summary>
    protected virtual void UpdateConfinerShape(Tilemap groundTilemap, PolygonCollider2D targetCollider)
    {
        Bounds localBounds = groundTilemap.localBounds;

        Vector3 min = localBounds.min;
        Vector3 max = localBounds.max;

        Vector3[] localCorners =
        {
            new Vector3(min.x, min.y, 0f),
            new Vector3(min.x, max.y, 0f),
            new Vector3(max.x, max.y, 0f),
            new Vector3(max.x, min.y, 0f)
        };

        Transform groundTransform = groundTilemap.transform;
        Transform colliderTransform = targetCollider.transform;
        Vector2[] colliderPoints = new Vector2[4];

        for (int i = 0; i < 4; i++)
        {
            Vector3 worldPoint = groundTransform.TransformPoint(localCorners[i]);
            Vector3 localPoint = colliderTransform.InverseTransformPoint(worldPoint);
            colliderPoints[i] = new Vector2(localPoint.x, localPoint.y);
        }

        if (padding != Vector2.zero)
        {
            colliderPoints[0] += new Vector2(-padding.x, -padding.y);
            colliderPoints[1] += new Vector2(-padding.x, padding.y);
            colliderPoints[2] += new Vector2(padding.x, padding.y);
            colliderPoints[3] += new Vector2(padding.x, -padding.y);
        }

        targetCollider.pathCount = 1;
        targetCollider.SetPath(0, colliderPoints);
    }

    private PolygonCollider2D ResolveConfinerCollider()
    {
        if (confinerCollider != null)
        {
            return confinerCollider;
        }

        if (confiner2D.m_BoundingShape2D is PolygonCollider2D existingPoly)
        {
            confinerCollider = existingPoly;
            return confinerCollider;
        }

        if (!string.IsNullOrWhiteSpace(fallbackConfinerObjectName))
        {
            GameObject found = GameObject.Find(fallbackConfinerObjectName);
            if (found != null && found.TryGetComponent(out PolygonCollider2D foundPoly))
            {
                confinerCollider = foundPoly;
                return confinerCollider;
            }
        }

        return null;
    }

    private Tilemap FindActiveGroundTilemap()
    {
        Tilemap[] tilemaps = FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Tilemap tilemap in tilemaps)
        {
            if (tilemap != null && tilemap.gameObject.name == groundObjectName)
            {
                return tilemap;
            }
        }

        return null;
    }
}
