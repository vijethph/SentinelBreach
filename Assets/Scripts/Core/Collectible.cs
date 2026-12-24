using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum CollectibleType { DataShard, ShieldCell, SurgeToken, GhostChip, InvertChip }

public class Collectible : MonoBehaviour, IPoolResettable
{
    public CollectibleType collectibleType;
    public int             value       = 10;
    public float           rotateSpeed = 90f;
    public float           bobAmp      = 0.1f;
    public float           bobFreq     = 2f;

    private Vector3 startPos;
    private SphereCollider triggerCollider;
    private float baseTriggerRadius;

    private void Awake()
    {
        CacheTriggerRadius();
    }

    private void OnEnable()
    {
        if (triggerCollider == null)
            CacheTriggerRadius();

        if (triggerCollider != null)
        {
            float rangeBonus = SkillTree.Instance != null ? SkillTree.Instance.GetHackRangeBonus() : 0f;
            triggerCollider.radius = baseTriggerRadius + rangeBonus;
        }
    }

    public void OnPoolGet()
    {
        // SegmentSpawner calls this after positioning the segment, so the bob
        // origin is captured in the new segment's world space.
        startPos = transform.position;
        if (triggerCollider != null)
            triggerCollider.enabled = true;
        gameObject.SetActive(true);
    }

    public void OnPoolRelease()
    {
        if (triggerCollider != null)
            triggerCollider.enabled = false;
    }

    private void CacheTriggerRadius()
    {
        triggerCollider = GetComponent<SphereCollider>();
        if (triggerCollider != null)
            baseTriggerRadius = triggerCollider.radius;
    }

	void Start()
	{
		startPos = transform.position;
		
		
		Rigidbody rb = GetComponent<Rigidbody>();
		if (rb == null)
		{
			rb = gameObject.AddComponent<Rigidbody>();
			rb.isKinematic = true;   
			rb.useGravity  = false;
			rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
		}
	}

    void Update()
    {
        transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);
        float y = startPos.y + Mathf.Sin(Time.time * bobFreq) * bobAmp;
        transform.position = new Vector3(transform.position.x, y, transform.position.z);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        CollectibleManager mgr = CollectibleManager.Instance;
        mgr?.Collect(collectibleType, other.gameObject);
        gameObject.SetActive(false);
    }
}