using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class DroneProjectile : MonoBehaviour
{
    [Header("Physics Constants (student-written)")]
    [Tooltip("Horizontal launch speed in m/s.")]
    public float launchSpeed = 10f;

    [Tooltip("Gravity applied to the projectile (m/s²). Negative = downward.")]
    public float gravity = -18f;

    [Tooltip("Projectile lifetime before auto-destroy.")]
    public float lifetime = 2.5f;

    [Tooltip("Damage dealt to CIPHER on hit.")]
    public int damage = 15;

    private Vector3 velocity;
    private float verticalVel;
    private float age;
    private bool hasHit;
    private SphereCollider sphereCollider;

    private void Awake()
    {
        sphereCollider = GetComponent<SphereCollider>();
    }

    public void Launch(Vector3 direction, float upAngle = 5f)
    {
        direction.y = Mathf.Tan(upAngle * Mathf.Deg2Rad);
        direction = direction.normalized;

        velocity = direction * launchSpeed;
        verticalVel = velocity.y;
        velocity.y = 0f;
        hasHit = false;
        age = 0f;
    }

    void Update()
    {
        if (hasHit) return;

        age += Time.deltaTime;
        if (age >= lifetime) { Destroy(gameObject); return; }

        verticalVel += gravity * Time.deltaTime;
        Vector3 displacement = velocity * Time.deltaTime + new Vector3(0f, verticalVel * Time.deltaTime, 0f);
        float distance = displacement.magnitude;
        Vector3 start = transform.position;

        if (distance > 0.0001f)
        {
            float radius = sphereCollider != null ? sphereCollider.radius * Mathf.Max(transform.lossyScale.x, 0.01f) : 0.1f;
            RaycastHit[] hits = Physics.SphereCastAll(start, radius, displacement.normalized, distance);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null || hit.collider.CompareTag("Projectile") || hit.collider.CompareTag("Enemy"))
                    continue;
                if (hit.collider.isTrigger && !hit.collider.CompareTag("Player"))
                    continue;

                hasHit = true;
                transform.position = start + displacement.normalized * Mathf.Max(0f, hit.distance);
                if (hit.collider.CompareTag("Player"))
                {
                    hit.collider.GetComponent<PlayerHealth>()?.TakeDamage(damage, transform.position);
                }
                Destroy(gameObject);
                return;
            }
        }

        transform.position = start + displacement;
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;
        if (other.CompareTag("Projectile") || other.CompareTag("Enemy")) return;

        hasHit = true;
        if (other.CompareTag("Player"))
            other.GetComponent<PlayerHealth>()?.TakeDamage(damage, transform.position);
        Destroy(gameObject);
    }
}
