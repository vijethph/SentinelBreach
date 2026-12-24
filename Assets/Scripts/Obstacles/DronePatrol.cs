using System.Collections;
using UnityEngine;

public class DronePatrol : MonoBehaviour, IPoolResettable
{
    [Header("Base values (overridden by DifficultyManager at runtime)")]
    public float baseAmplitude = 1.0f;
    public float basePatrolSpeed = 1.2f;
    public float baseHeight = 2.0f;

    [Header("Patrol")]
    public float amplitude = 2.0f;
    public float frequency = 1.5f;
    private float patrolSpeed;
    private float patrolHeight;

    [Header("Bob (up/down float)")]
    public float bobAmplitude = 0.2f;
    public float bobFrequency = 2.0f;

    [Header("Damage")]
    public int damage = 15;
    public float damageCooldown = 1.0f;

    private Vector3 originLocalPosition;
    private float damageTimer;
    private bool isDisabled;
    private float phaseOffset;

    [Header("Projectile Attack (level 3+)")]
    public GameObject projectilePrefab;
    public float fireInterval = 2.5f;
    public int firesAtLevel = 3;
    public float attackRange = 12f;

    private float fireTimer;
    private Transform player;

    void Start()
    {
        if (DifficultyManager.Instance != null)
        {
            amplitude = DifficultyManager.Instance.DroneAmplitude;
            patrolSpeed = DifficultyManager.Instance.DronePatrolSpeed;
            patrolHeight = DifficultyManager.Instance.DronePatrolHeight;
        }
        else
        {
            amplitude = baseAmplitude;
            patrolSpeed = basePatrolSpeed;
            patrolHeight = baseHeight;
        }

        Vector3 pos = transform.localPosition;
        transform.localPosition = new Vector3(pos.x, patrolHeight, pos.z);
        originLocalPosition = transform.localPosition;

        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        fireTimer = Random.Range(0f, fireInterval);
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (isDisabled) return;

        // One local-space motion equation: patrol + bob around the spawn origin.
        float patrolX = originLocalPosition.x + Mathf.Sin(Time.time * frequency + phaseOffset) * amplitude;
        float bobY = originLocalPosition.y + Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        transform.localPosition = new Vector3(patrolX, bobY, originLocalPosition.z);

        if (damageTimer > 0f) damageTimer -= Time.deltaTime;

        if (projectilePrefab != null && player != null)
        {
            int level = PlayerPrefs.GetInt("CipherLevel", 1);
            if (level >= firesAtLevel && IsPlayerInRange())
            {
                fireTimer -= Time.deltaTime;
                if (fireTimer <= 0f)
                {
                    FireAtPlayer();
                    fireTimer = fireInterval;
                }
            }
        }
    }

    public bool IsPlayerInRange()
    {
        if (player == null) return false;
        return Vector3.Distance(transform.position, player.position) <= attackRange;
    }

    void FireAtPlayer()
    {
        if (player == null || isDisabled || !IsPlayerInRange()) return;

        Vector3 dir = (player.position - transform.position).normalized;
        GameObject proj = Instantiate(projectilePrefab,
            transform.position + dir * 0.3f, Quaternion.identity);

        proj.GetComponent<DroneProjectile>()?.Launch(dir);
    }

    void OnTriggerEnter(Collider other)
    {
        if (isDisabled || damageTimer > 0f) return;
        if (!other.CompareTag("Player")) return;

        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        ph?.TakeDamage(damage, transform.position);
        damageTimer = damageCooldown;
    }

    public void OnPoolGet()
    {
        StopAllCoroutines();
        isDisabled = false;
        damageTimer = 0f;
        fireTimer = fireInterval * 0.5f;
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    public void OnPoolRelease()
    {
        StopAllCoroutines();
        isDisabled = false;
        damageTimer = 0f;
    }

    public void Disable(float duration) => StartCoroutine(DisableCoroutine(duration));

    IEnumerator DisableCoroutine(float dur)
    {
        isDisabled = true;
        yield return new WaitForSeconds(dur);
        isDisabled = false;
    }
}
