using System.Collections.Generic;
using UnityEngine;

public class ObjectPool : MonoBehaviour
{
    [SerializeField]
    protected GameObject objectToPool;

    [SerializeField]
    protected int poolSize = 10;

    [SerializeField, Min(0)]
    [Tooltip("Maximum expanded pool capacity (0 = unlimited). Ignored when recycleActiveWhenFull is enabled.")]
    protected int maxPoolSize = 60;

    [SerializeField]
    [Tooltip("If true, recycles the oldest active object once poolSize is reached (e.g. track marks). If false, expands up to maxPoolSize and never recycles active objects.")]
    private bool recycleActiveWhenFull = false;

    protected Queue<GameObject> objectPool;

    [SerializeField] private Transform spawnedObjectsParent;

    [SerializeField] private bool alwaysDestroy = false;

    public Transform SpawnedObjectsParent
    {
        get => spawnedObjectsParent;
        set => spawnedObjectsParent = value;
    }

    public bool AlwaysDestroy
    {
        get => alwaysDestroy;
        set => alwaysDestroy = value;
    }

    public GameObject ObjectToPool => objectToPool;
    public int PoolSize => poolSize;
    public int MaxPoolSize => maxPoolSize;
    public int ActivePoolCount => objectPool != null ? objectPool.Count : 0;

    private bool hasWarnedMaxCap = false;

    private void Awake()
    {
        objectPool = new Queue<GameObject>();
    }

    public void Initialize(GameObject objectToPool, int poolSize = 10, int maxPoolSize = 60, bool recycleActiveWhenFull = false)
    {
        this.objectToPool = objectToPool;
        this.poolSize = Mathf.Max(0, poolSize);
        this.maxPoolSize = Mathf.Max(0, maxPoolSize);
        this.recycleActiveWhenFull = recycleActiveWhenFull;
        hasWarnedMaxCap = false;

        if (objectPool == null)
            objectPool = new Queue<GameObject>();
    }

    public GameObject CreateObject()
    {
        if (objectToPool == null)
            return null;

        if (objectPool == null)
            objectPool = new Queue<GameObject>();

        CreateObjectParentIfNeeded();

        // Search existing pooled objects for an inactive instance without disturbing active ones.
        int count = objectPool.Count;
        for (int i = 0; i < count; i++)
        {
            GameObject candidate = objectPool.Dequeue();
            if (candidate == null)
                continue;

            objectPool.Enqueue(candidate);

            if (!candidate.activeInHierarchy)
            {
                candidate.transform.position = transform.position;
                candidate.transform.rotation = Quaternion.identity;
                candidate.SetActive(true);
                return candidate;
            }
        }

        // Ring-buffer mode (e.g. track marks): expand up to poolSize, then recycle the oldest object.
        if (recycleActiveWhenFull)
        {
            if (objectPool.Count < poolSize)
            {
                return InstantiateNewPooledObject();
            }

            GameObject oldest = objectPool.Dequeue();
            if (oldest == null)
            {
                return InstantiateNewPooledObject();
            }

            oldest.transform.position = transform.position;
            oldest.transform.rotation = Quaternion.identity;
            oldest.SetActive(true);
            objectPool.Enqueue(oldest);
            return oldest;
        }

        // Dynamic non-recycling mode (e.g. bullets): expand if under maxPoolSize.
        if (maxPoolSize <= 0 || objectPool.Count < maxPoolSize)
        {
            return InstantiateNewPooledObject();
        }

        if (!hasWarnedMaxCap)
        {
            hasWarnedMaxCap = true;
            Debug.LogWarning($"[{nameof(ObjectPool)}] Reached maxPoolSize ({maxPoolSize}) for '{objectToPool.name}' on '{gameObject.name}'. Skipping spawn instead of recycling active objects.", this);
        }

        return null;
    }

    private GameObject InstantiateNewPooledObject()
    {
        GameObject spawnedObject = Instantiate(objectToPool, transform.position, Quaternion.identity);
        spawnedObject.name = transform.root.name + "_" + objectToPool.name + "_" + objectPool.Count;
        spawnedObject.transform.SetParent(spawnedObjectsParent);
        if (spawnedObject.GetComponent<DestroyIfDisabled>() == null)
        {
            spawnedObject.AddComponent<DestroyIfDisabled>();
        }
        objectPool.Enqueue(spawnedObject);
        return spawnedObject;
    }

    private void CreateObjectParentIfNeeded()
    {
        if (spawnedObjectsParent == null)
        {
            string name = "ObjectPool" + (objectToPool != null ? objectToPool.name : "");
            var parentObject = GameObject.Find(name);
            if (parentObject != null)
            {
                spawnedObjectsParent = parentObject.transform;
            }
            else
            {
                spawnedObjectsParent = new GameObject(name).transform;
            }
        }
    }

    private void OnDestroy()
    {
        if (objectPool == null)
            return;

        foreach (var item in objectPool)
        {
            if (item == null)
            {
                continue;
            }
            else if (item.activeSelf == false || alwaysDestroy)
            {
                Destroy(item);
            }
            else
            {
                var destroyIfDisabled = item.GetComponent<DestroyIfDisabled>();
                if (destroyIfDisabled != null)
                {
                    destroyIfDisabled.SelfDestructionEnabled = true;
                }
            }
        }
    }
}
