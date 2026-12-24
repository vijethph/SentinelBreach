using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using System.Linq;





public class SegmentSpawner : MonoBehaviour
{
    public static SegmentSpawner Instance { get; private set; }

    private SegmentDirector director;

    [Header("Segment Configs (assign all SegmentConfig SOs)")]
    public SegmentConfig[] segmentConfigs;

    [Header("Spawning Config")]
    public int   segmentsAhead  = 5;
    public float segmentLength  = 30f;

    private Queue<GameObject> activeSegments = new Queue<GameObject>();
    private float  nextSpawnZ = 0f;
    private Transform player;
	private Dictionary<GameObject, ObjectPool<GameObject>> pools
    = new Dictionary<GameObject, ObjectPool<GameObject>>();
    private readonly Dictionary<GameObject, GameObject> prefabBySegment = new Dictionary<GameObject, GameObject>();

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (player == null) { Debug.LogError("SegmentSpawner: No Player found!"); return; }

        director = new SegmentDirector(segmentConfigs, UnityEngine.Random.Range(0, int.MaxValue));

#if UNITY_ANDROID || UNITY_WEBGL || UNITY_IOS
        // Spawn with ScriptableObject defaults immediately (the floor must exist
        // on frame one); streamed JSON overrides apply to later picks when loaded.
        SpawnInitialSegments();
        StartCoroutine(LoadJSONOverridesAsync());
#else
        LoadJSONOverrides();
        SpawnInitialSegments();
#endif
    }

    private void SpawnInitialSegments()
    {
        for (int i = 0; i < segmentsAhead; i++)
            SpawnNextSegment();
    }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SetEncounterActive(bool active)
    {
        if (director != null)
            director.SetEncounterActive(active);
    }

    void Update()
    {
        if (player == null) return;

        if (segmentLength <= 0f)
        {
            Debug.LogError("[SegmentSpawner] segmentLength must be positive; skipping spawn update.");
            return;
        }

        int spawnsThisFrame = 0;
        while (player.position.z + (segmentsAhead * segmentLength) > nextSpawnZ && spawnsThisFrame < 12)
        {
            SpawnNextSegment();
            spawnsThisFrame++;
        }

        while (activeSegments.Count > segmentsAhead + 2)
        {
            GameObject old = activeSegments.Dequeue();
            
			ReleaseSegment(old);
        }
    }

    void SpawnNextSegment()
	{
		SegmentConfig chosen = PickWeightedSegment();
		if (chosen == null || chosen.segmentPrefab == null)
		{
			Debug.LogWarning("[SegmentSpawner] No valid segment config available; advancing spawn cursor to avoid a stall.");
			nextSpawnZ += segmentLength;
			return;
		}

		GameObject prefab = chosen.segmentPrefab;

		
		if (!pools.ContainsKey(prefab))
		{
			pools[prefab] = new ObjectPool<GameObject>(
				createFunc:  () => Instantiate(prefab),
				actionOnGet: obj => obj.SetActive(true),
				actionOnRelease: OnSegmentReleasedToPool,
				actionOnDestroy: obj => Destroy(obj),
				defaultCapacity: 3, maxSize: 10
			);
		}

		GameObject seg = pools[prefab].Get();
		prefabBySegment[seg] = prefab;
		seg.transform.position = new Vector3(0f, 0f, nextSpawnZ);
		seg.transform.rotation = Quaternion.identity;
		NotifyPoolGet(seg);
		activeSegments.Enqueue(seg);
		nextSpawnZ += segmentLength;
	}
	
	private void OnSegmentReleasedToPool(GameObject seg)
	{
		NotifyPoolRelease(seg);
		seg.SetActive(false);
	}

	public static void NotifyPoolGet(GameObject segment)
	{
		if (segment == null) return;
		foreach (IPoolResettable resettable in segment.GetComponentsInChildren<IPoolResettable>(true))
			resettable.OnPoolGet();
	}

	public static void NotifyPoolRelease(GameObject segment)
	{
		if (segment == null) return;
		foreach (IPoolResettable resettable in segment.GetComponentsInChildren<IPoolResettable>(true))
			resettable.OnPoolRelease();
	}

	void ReleaseSegment(GameObject seg)
	{
		if (seg == null) return;

		if (prefabBySegment.TryGetValue(seg, out GameObject prefab) &&
			prefab != null && pools.TryGetValue(prefab, out ObjectPool<GameObject> pool))
		{
			prefabBySegment.Remove(seg);
			pool.Release(seg);
			return;
		}

		NotifyPoolRelease(seg);
		prefabBySegment.Remove(seg);
		Destroy(seg);
	}

    SegmentConfig PickWeightedSegment()
    {
        float dist = player != null ? player.position.z : 0f;
        int   tier = SentinelManager.Instance != null ? SentinelManager.Instance.currentTier : 1;

        if (director == null)
            director = new SegmentDirector(segmentConfigs, UnityEngine.Random.Range(0, int.MaxValue));
        SegmentConfig directed = director.NextSegment(dist, tier);
        if (directed != null)
            return directed;

        
        var eligible = segmentConfigs
            .Where(c => c != null && c.segmentPrefab != null
                        && dist >= c.minDistance
                        && tier >= c.minSentinelTier)
            .ToList();

        if (eligible.Count == 0)
        {
            // Fall back to the first authored config that has a prefab, if any.
            if (segmentConfigs != null)
            {
                foreach (SegmentConfig config in segmentConfigs)
                {
                    if (config != null && config.segmentPrefab != null)
                        return config;
                }
            }
            return null;
        }

        int totalWeight = eligible.Sum(c => c.spawnWeight);
        int roll = Random.Range(0, totalWeight);
        int cumulative = 0;

        foreach (var config in eligible)
        {
            cumulative += config.spawnWeight;
            if (roll < cumulative) return config;
        }
        return eligible[eligible.Count - 1];
    }

    

    IEnumerator LoadJSONOverridesAsync()
    {
        string json = null;
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, "segment_config.json");

#if UNITY_ANDROID || UNITY_WEBGL || UNITY_IOS
        using (var request = UnityEngine.Networking.UnityWebRequest.Get(path))
        {
            yield return request.SendWebRequest();
            if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                json = request.downloadHandler.text;
            else
                Debug.LogWarning($"[SegmentSpawner] StreamingAssets JSON load failed: {request.error}");
        }
#else
        if (System.IO.File.Exists(path))
        {
            try { json = System.IO.File.ReadAllText(path); }
            catch (System.Exception e) { Debug.LogWarning($"[SegmentSpawner] Failed to load JSON config: {e.Message}"); }
        }
        yield return null;
#endif

        if (!string.IsNullOrEmpty(json))
            ApplyJSONOverrides(json);
    }

    void LoadJSONOverrides()
    {
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, "segment_config.json");
        if (!System.IO.File.Exists(path)) return;
        try { ApplyJSONOverrides(System.IO.File.ReadAllText(path)); }
        catch (System.Exception e) { Debug.LogWarning($"[SegmentSpawner] Failed to load JSON config: {e.Message}"); }
    }

    public void ApplyJSONOverrides(string json)
    {
        if (string.IsNullOrEmpty(json) || segmentConfigs == null) return;

        if (director != null)
            director.RefreshBags();

        try
        {
            SegmentConfigJSON data = JsonUtility.FromJson<SegmentConfigJSON>(json);
            if (data == null || data.overrides == null) return;

            foreach (var ov in data.overrides)
            {
                foreach (var config in segmentConfigs)
                {
                    if (config != null && config.name == ov.configName)
                    {
                        config.spawnWeight = ov.spawnWeight;
                        config.minDistance = ov.minDistance;
                        Debug.Log($"[SegmentSpawner] JSON override applied: {ov.configName}");
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[SegmentSpawner] Failed to parse JSON config: {e.Message}");
        }
    }

    [System.Serializable] class SegmentConfigJSON { public SegmentOverride[] overrides; }
    [System.Serializable] class SegmentOverride   { public string configName; public int spawnWeight; public float minDistance; }
}