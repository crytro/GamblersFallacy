using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;

public class PlayerWeapons : MonoBehaviour
{
    public EnemyManager enemyManager;
    public PlayerBullet bulletPrefab;
    public CinemachineImpulseSource impulseSource;

    [Header("1. Dash Explosion Settings")]
    public bool enableDashExplosion = true;
    public float explosionRadius = 2.5f;
    public int explosionDamage = 2;
    public GameObject explosionVfxPrefab; 

    [Header("2. Auto-Aim Nearest Enemy Gun")]
    public bool enableAutoGun = true;
    public float autoFireRate = 0.4f;
    public float autoRange = 12f;
    public int autoBulletDamage = 1;

    [Header("3. Radial Circle Burst Gun")]
    public bool enableRadialBurst = true;
    public float burstRate = 2f;
    public int bulletsInCircle = 8; 
    public int burstBulletDamage = 1;

    [Header("Crank 8+ Bullet Split")]
    public float splitUnlockCrank = 8f;
    public int splitBulletCount = 4; 

    private List<PlayerBullet> bulletPool = new List<PlayerBullet>();
    private float nextAutoShotTime;
    private float nextBurstTime;

    public PlayerMOVE playerMove; 
    public int killsForDashReset = 3;



    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.play) return;

        float cranks = GameManager.Instance != null ? GameManager.Instance.cranks : 1f;
        float speedMult = 1f + (cranks - 1f) * 0.08f; 

        
        if (enableAutoGun && Time.time >= nextAutoShotTime)
        {
            Transform target = enemyManager.GetNearestEnemy(transform.position, autoRange);
            if (target != null)
            {
                float scaledAutoRate = autoFireRate / (1f + (cranks - 1f) * 0.15f);

                nextAutoShotTime = Time.time + scaledAutoRate;
                SpawnBullet(transform.position, target.position - transform.position, autoBulletDamage, 0, 1f, speedMult);
            }
        }
    }

    public void TriggerDashExplosion(Vector3 position)
    {
        if (!enableDashExplosion || enemyManager == null) return;

        float cranks = GameManager.Instance != null ? GameManager.Instance.cranks : 1f;
        float sizeMultiplier = cranks >= 8f ? 1f + (cranks - 8f) * 0.08f : 1f;
        float scaledRadius = explosionRadius * sizeMultiplier;
        

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.dashExplosionClip, 0.85f, 0.05f, 0.08f);

        
        int kills = enemyManager.DamageEnemiesInRadius(position, scaledRadius, explosionDamage, singleTargetOnly: false, clearProjectiles: true);

        if (kills >= killsForDashReset && playerMove != null)
        {
            playerMove.RefundDash();
        }

        if (explosionVfxPrefab != null)
        {
            GameObject vfx = Instantiate(explosionVfxPrefab, position, Quaternion.identity);
            vfx.transform.localScale *= sizeMultiplier;
        }
    }



    private void FireRadialBurst(int bulletCount, int damage, float speedMult)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.gunShootClip, 0.3f, 0.08f, 0.15f);
        float cranks = GameManager.Instance != null ? GameManager.Instance.cranks : 1f;
        int onDespawnSplits = cranks >= splitUnlockCrank ? splitBulletCount : 0;
        float angleStep = 360f / bulletCount;

        for (int i = 0; i < bulletCount; i++)
        {
            float angleRad = (i * angleStep) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0f);
            SpawnBullet(transform.position, dir, damage, onDespawnSplits, 1f, speedMult);
        }
    }

    public void SpawnSplitBurst(Vector3 origin, int count, int splitDamage)
    {
        float cranks = GameManager.Instance != null ? GameManager.Instance.cranks : 1f;
        float speedMult = 1f + (cranks - 1f) * 0.08f;
        float angleStep = 360f / count;
        float randomOffset = Random.Range(0f, 360f);

        for (int i = 0; i < count; i++)
        {
            float angleRad = (randomOffset + i * angleStep) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0f);
            SpawnBullet(origin, dir, splitDamage, 0, 0.65f, speedMult);
        }
    }

    private void SpawnBullet(Vector3 pos, Vector3 dir, int damage, int bulletsOnDespawn = 0, float scaleMult = 1f, float speedMult = 1f)
    {
        if (bulletPrefab == null) return;

        PlayerBullet bullet = null;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.gunShootClip, 0.3f, 0.08f, 0.15f);

        for (int i = 0; i < bulletPool.Count; i++)
        {
            if (!bulletPool[i].gameObject.activeInHierarchy)
            {
                bullet = bulletPool[i];
                break;
            }
        }

        if (bullet == null)
        {
            bullet = Instantiate(bulletPrefab);
            bulletPool.Add(bullet);
        }

        bullet.transform.position = pos;
        bullet.Launch(dir, damage, enemyManager, this, bulletsOnDespawn, scaleMult, speedMult);
    }

}
