using UnityEngine;

public class PlayerBullet : MonoBehaviour
{
    public float speed = 15f;
    public float hitRadius = 0.2f;
    public float maxLifetime = 3f;

    private Vector3 direction;
    private int damage;
    private float spawnTime;
    private EnemyManager enemyManager;
    private PlayerWeapons weapons;
    private int splitCount;
    private Vector3 baseScale;

    private float activeSpeed;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    
    public void Launch(Vector3 dir, int dmg, EnemyManager manager, PlayerWeapons owner = null, int bulletsOnDespawn = 0, float scaleMult = 1f, float speedMult = 1f)
    {
        direction = dir.normalized;
        damage = dmg;
        enemyManager = manager;
        weapons = owner;
        splitCount = bulletsOnDespawn;
        spawnTime = Time.time;
        activeSpeed = speed * speedMult;
        transform.localScale = baseScale * scaleMult;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.play) return;

        transform.position += direction * activeSpeed * Time.deltaTime;

        if (Time.time - spawnTime >= maxLifetime)
        {
            DespawnAndSplit();
            return;
        }

        if (enemyManager != null && enemyManager.DamageEnemiesInRadius(transform.position, hitRadius, damage, true) > 0)
        {
            DespawnAndSplit();
        }
    }

    private void DespawnAndSplit()
    {
        if (splitCount > 0 && weapons != null)
        {
            weapons.SpawnSplitBurst(transform.position, splitCount, Mathf.Max(1, damage / 2));
        }

        gameObject.SetActive(false);
    }
}
