using System.Collections.Generic;
using UnityEngine;

public class EnemyManager : MonoBehaviour
{
    public static EnemyManager Instance { get; private set; }

    [Header("References")]
    public Transform player;
    public PlayerMOVE playerMove;

    [Header("Enemy & Projectile Prefabs")]
    public EnemyChaser[] enemyPrefabs; 
    public EnemyProjectile projectilePrefab;
    public ShockwaveRing shockwaveRingPrefab;

    [Header("Spawn & Combat Settings")]
    public float spawnRate = 1.5f;
    public float spawnRadius = 12f;
    public Vector2 arenaCenter = Vector2.zero;
    public float playerHitRadius = 0.4f;
    public float meleeCooldown = 1f;
    public int maxActiveTankers = 6;
    public int maxActiveEnemies = 400;

    [Header("Performance Grid")]
    public float cellSize = 3f; 

    private readonly List<List<EnemyChaser>> enemyPools = new();
    private readonly List<EnemyChaser> activeEnemies = new();
    private readonly List<EnemyProjectile> projectilePool = new();
    private readonly List<ShockwaveRing> shockwavePool = new();
    private readonly List<ShockwaveRing> activeShockwaves = new();

    private readonly Dictionary<Vector2Int, List<EnemyChaser>> spatialGrid = new();
    private readonly List<List<EnemyChaser>> cellListPool = new();

    private float nextSpawnTime;
    private int activeTankerCount;
    private float nextGlobalSlamTime = 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        nextSpawnTime = Time.time;
        for (int i = 0; i < enemyPrefabs.Length; i++)
        {
            enemyPools.Add(new List<EnemyChaser>());
        }
    }

    private void Update()
    {
        
        if (GameManager.Instance == null || !GameManager.Instance.play || player == null) return;

        float now = Time.time;
        float dt = Time.deltaTime;
        float cranks = GameManager.Instance.cranks;

        
        if (now >= nextSpawnTime)
        {
            float chaos = GameManager.Instance.GetChaosIntensity();
            nextSpawnTime = now + (spawnRate / Mathf.Sqrt(chaos));

            int burstCount = Mathf.Max(1, Mathf.FloorToInt(chaos));
            for (int i = 0; i < burstCount; i++)
            {
                if (activeEnemies.Count >= maxActiveEnemies) break;
                SpawnRandomEnemy(cranks);
            }
        }

        
        UpdateShockwaves(dt);

        
        UpdateEnemies(now, dt, cranks);

        
        ResolveAllSeparations();
    }

    private void UpdateEnemies(float now, float dt, float cranks)
    {
        Vector3 playerPos = player.position;

        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            EnemyChaser enemy = activeEnemies[i];
            if (!enemy.gameObject.activeInHierarchy)
            {
                activeEnemies.RemoveAt(i);
                if (enemy.enemyType == EnemyChaser.EnemyType.Tanker) activeTankerCount = Mathf.Max(0, activeTankerCount - 1);
                continue;
            }

            Vector3 currentPos = enemy.transform.position;
            Vector3 moveTarget = playerPos;
            float sqrDistToPlayer = (playerPos - currentPos).sqrMagnitude;

            switch (enemy.enemyType)
            {
                case EnemyChaser.EnemyType.Flanker:
                    enemy.flankAngleOffset += 60f * dt;
                    float rad = enemy.flankAngleOffset * Mathf.Deg2Rad;
                    moveTarget = playerPos + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * enemy.flankDistance;
                    break;

                case EnemyChaser.EnemyType.Ranged:
                    if (sqrDistToPlayer <= enemy.stopAndShootRange * enemy.stopAndShootRange)
                    {
                        Vector3 toPlayer = (playerPos - currentPos).normalized;
                        Vector3 strafeDir = new Vector3(-toPlayer.y, toPlayer.x, 0f) * (enemy.flankAngleOffset > 180f ? 1f : -1f);
                        moveTarget = currentPos + strafeDir;

                        if (now >= enemy.nextAttackTime)
                        {
                            float scaledCooldown = enemy.fireCooldown / (1f + (cranks - 1f) * 0.08f);
                            enemy.nextAttackTime = now + scaledCooldown;
                            FireProjectile(currentPos, playerPos - currentPos);
                        }
                    }
                    break;

                case EnemyChaser.EnemyType.Tanker:
                    if (!enemy.isWindingUp && now >= enemy.nextSlamTime && now >= nextGlobalSlamTime && sqrDistToPlayer <= 49f)
                    {
                        enemy.isWindingUp = true;
                        enemy.windupEndTime = now + enemy.windupDuration;
                        nextGlobalSlamTime = now + 3f; 
                    }

                    if (enemy.isWindingUp)
                    {
                        moveTarget = currentPos;
                        float progress = 1f - ((enemy.windupEndTime - now) / enemy.windupDuration);
                        enemy.transform.localScale = enemy.baseScale * (1f + Mathf.Sin(progress * Mathf.PI * 0.5f) * 0.35f);

                        if (now >= enemy.windupEndTime)
                        {
                            enemy.isWindingUp = false;
                            enemy.transform.localScale = enemy.baseScale;
                            enemy.nextSlamTime = now + enemy.slamCooldown;
                            TriggerTankerShockwave(enemy);
                        }
                    }
                    break;
            }

            if (!enemy.isPushedByWave && moveTarget != currentPos)
            {
                enemy.transform.position = Vector2.MoveTowards(currentPos, moveTarget, enemy.moveSpeed *dt);
            }


            if (enemy.knockbackVelocity.sqrMagnitude > 0.01f)
            {
                enemy.transform.position += (Vector3)(enemy.knockbackVelocity * dt);
                enemy.knockbackVelocity = Vector2.Lerp(enemy.knockbackVelocity, Vector2.zero, 6f * dt);
            }

            
            bool hitPlayer = enemy.isBoxShape
                ? CheckCircleBoxOverlap(playerPos, playerHitRadius, enemy.transform.position, enemy.halfExtents, out _, out _)
                : sqrDistToPlayer <= (playerHitRadius + enemy.bodyRadius) * (playerHitRadius + enemy.bodyRadius);

            if (hitPlayer && now >= enemy.nextAttackTime)
            {
                enemy.nextAttackTime = now + meleeCooldown;
                if (PlayerFigthing.Instance != null)
                {
                    PlayerFigthing.Instance.TakeDamage(Mathf.RoundToInt(enemy.damage));
                }
            }
        }
    }

    private void UpdateShockwaves(float dt)
    {
        
        for (int i = 0; i < activeEnemies.Count; i++)
        {
            activeEnemies[i].isPushedByWave = false;
        }

        for (int s = activeShockwaves.Count - 1; s >= 0; s--)
        {
            ShockwaveRing ring = activeShockwaves[s];
            if (!ring.StepWave(dt))
            {
                activeShockwaves.RemoveAt(s);
                continue;
            }

            float innerEdge = Mathf.Max(0f, ring.previousRadius - ring.ringThickness);
            float outerEdge = ring.currentRadius + ring.ringThickness;

            
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyChaser enemy = activeEnemies[i];
                if (!enemy.gameObject.activeInHierarchy || enemy.enemyType == EnemyChaser.EnemyType.Tanker) continue;

                Vector2 diff = (Vector2)enemy.transform.position - ring.origin;
                float dist = diff.magnitude;

                if (dist >= innerEdge && dist <= outerEdge)
                {
                    enemy.isPushedByWave = true; 
                    Vector2 pushDir = dist > 0.001f ? (diff / dist) : Random.insideUnitCircle.normalized;

                    
                    Vector3 surfPos = (Vector3)(ring.origin + pushDir * outerEdge);

                    if (playerMove != null)
                    {
                        surfPos.x = Mathf.Clamp(surfPos.x, playerMove.minX - 0.5f, playerMove.maxX + 0.5f);
                        surfPos.y = Mathf.Clamp(surfPos.y, playerMove.minY - 0.5f, playerMove.maxY + 0.5f);
                    }

                    enemy.transform.position = surfPos;
                }
            }

            
            if (ring.affectPlayer && playerMove != null && !playerMove.isDashing)
            {
                Vector2 pDiff = (Vector2)player.position - ring.origin;
                float pDist = pDiff.magnitude;

                if (pDist >= innerEdge && pDist <= outerEdge)
                {
                    Vector2 pushDir = pDist > 0.001f ? (pDiff / pDist) : Vector2.up;

                    
                    Vector3 surfPlayerPos = (Vector3)(ring.origin + pushDir * outerEdge);
                    surfPlayerPos.x = Mathf.Clamp(surfPlayerPos.x, playerMove.minX, playerMove.maxX);
                    surfPlayerPos.y = Mathf.Clamp(surfPlayerPos.y, playerMove.minY, playerMove.maxY);
                    player.position = surfPlayerPos;
                }
            }
        }
    }


    private void ResolveAllSeparations()
    {
        int poolIndex = 0;
        foreach (var list in spatialGrid.Values)
        {
            list.Clear();
            cellListPool.Add(list);
        }
        spatialGrid.Clear();

        for (int i = 0; i < activeEnemies.Count; i++)
        {
            EnemyChaser enemy = activeEnemies[i];
            Vector2Int cell = GetCellCoords(enemy.transform.position);

            if (!spatialGrid.TryGetValue(cell, out List<EnemyChaser> cellList))
            {
                cellList = poolIndex < cellListPool.Count ? cellListPool[poolIndex++] : new List<EnemyChaser>(16);
                spatialGrid[cell] = cellList;
            }
            cellList.Add(enemy);
        }
        cellListPool.Clear();
        for (int pass = 0; pass < 3; pass++)
        {
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyChaser a = activeEnemies[i];
                Vector2Int centerCell = GetCellCoords(a.transform.position);
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        Vector2Int neighborCell = new Vector2Int(centerCell.x + dx, centerCell.y + dy);
                        if (!spatialGrid.TryGetValue(neighborCell, out List<EnemyChaser> neighbors)) continue;
                        for (int j = 0; j < neighbors.Count; j++)
                        {
                            EnemyChaser b = neighbors[j];
                            if (a.GetInstanceID() >= b.GetInstanceID()) continue;
                            ResolvePairSeparation(a, b);
                        }
                    }
                }
            }
        }
    }
    private void ResolvePairSeparation(EnemyChaser a, EnemyChaser b)
    {
        bool isOverlapping = false;
        Vector2 pushDir = Vector2.zero;
        float overlap = 0f;
        if (!a.isBoxShape && !b.isBoxShape)
        {
            float minAllowedDist = a.bodyRadius + b.bodyRadius;
            Vector2 diff = (Vector2)(a.transform.position - b.transform.position);
            float sqrDist = diff.sqrMagnitude;
            if (sqrDist < minAllowedDist * minAllowedDist)
            {
                float dist = Mathf.Sqrt(sqrDist);
                pushDir = dist > 0.0001f ? (diff / dist) : Random.insideUnitCircle.normalized;
                overlap = minAllowedDist - dist;
                isOverlapping = true;
            }
        }
        else if (!a.isBoxShape && b.isBoxShape)
        {
            isOverlapping = CheckCircleBoxOverlap(a.transform.position, a.bodyRadius, b.transform.position, b.halfExtents, out pushDir, out overlap);
        }
        else if (a.isBoxShape && !b.isBoxShape)
        {
            isOverlapping = CheckCircleBoxOverlap(b.transform.position, b.bodyRadius, a.transform.position, a.halfExtents, out pushDir, out overlap);
            pushDir = -pushDir;
        }
        else
        {
            Vector2 diff = (Vector2)(a.transform.position - b.transform.position);
            float overlapX = (a.halfExtents.x + b.halfExtents.x) - Mathf.Abs(diff.x);
            float overlapY = (a.halfExtents.y + b.halfExtents.y) - Mathf.Abs(diff.y);
            if (overlapX > 0f && overlapY > 0f)
            {
                isOverlapping = true;
                if (overlapX < overlapY)
                {
                    overlap = overlapX;
                    pushDir = new Vector2(diff.x >= 0f ? 1f : -1f, 0f);
                }
                else
                {
                    overlap = overlapY;
                    pushDir = new Vector2(0f, diff.y >= 0f ? 1f : -1f);
                }
            }
        }
        if (isOverlapping)
        {
            float halfOverlap = overlap * 0.5f;
            a.transform.position += (Vector3)(pushDir * halfOverlap);
            b.transform.position -= (Vector3)(pushDir * halfOverlap);
        }
    }
    private void SpawnRandomEnemy(float cranks)
    {
        if (enemyPrefabs.Length == 0) return;
        int typeIndex = Mathf.Clamp(GetWeightedEnemyIndex(cranks), 0, enemyPrefabs.Length - 1);
        if (typeIndex == 3 && activeTankerCount >= maxActiveTankers)
        {
            typeIndex = Random.Range(0, Mathf.Min(3, enemyPrefabs.Length));
        }
        if (typeIndex == 3) activeTankerCount++;
        EnemyChaser enemy = GetPooledEnemy(typeIndex);
        float randomAngle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 spawnOffset = new Vector2(Mathf.Cos(randomAngle), Mathf.Sin(randomAngle)) * spawnRadius;
        enemy.transform.SetPositionAndRotation((Vector3)(arenaCenter + spawnOffset), Quaternion.identity);
        enemy.gameObject.SetActive(true);
        activeEnemies.Add(enemy);
    }
    private int GetWeightedEnemyIndex(float cranks)
    {
        float chaserWeight = Mathf.Max(10f, 65f - (cranks - 1f) * 5.5f);
        float flankerWeight = 20f + (cranks - 1f) * 3f;
        float rangedWeight = 15f + (cranks - 1f) * 3.5f;
        float tankerWeight = (cranks >= 6f) ? (12f + (cranks - 6f) * 5f) : 0f;
        float totalWeight = chaserWeight + flankerWeight + rangedWeight + tankerWeight;
        float roll = Random.Range(0f, totalWeight);
        if (roll < chaserWeight) return 0;
        roll -= chaserWeight;
        if (roll < flankerWeight) return 1;
        roll -= flankerWeight;
        if (roll < rangedWeight) return 2;
        return 3;
    }
    private EnemyChaser GetPooledEnemy(int typeIndex)
    {
        List<EnemyChaser> pool = enemyPools[typeIndex];
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].gameObject.activeInHierarchy) return pool[i];
        }
        EnemyChaser newEnemy = Instantiate(enemyPrefabs[typeIndex], transform);
        newEnemy.gameObject.SetActive(false);
        pool.Add(newEnemy);
        return newEnemy;
    }
    private void FireProjectile(Vector3 spawnPos, Vector3 dir)
    {
        if (projectilePrefab == null) return;
        EnemyProjectile proj = null;
        for (int i = 0; i < projectilePool.Count; i++)
        {
            if (!projectilePool[i].gameObject.activeInHierarchy)
            {
                proj = projectilePool[i];
                break;
            }
        }
        if (proj == null)
        {
            proj = Instantiate(projectilePrefab, transform);
            projectilePool.Add(proj);
        }
        proj.transform.position = spawnPos;
        proj.Launch(dir, player);
    }
    private void TriggerTankerShockwave(EnemyChaser tanker)
    {
        if (shockwaveRingPrefab == null) return;
        ShockwaveRing ring = null;
        for (int i = 0; i < shockwavePool.Count; i++)
        {
            if (!shockwavePool[i].gameObject.activeInHierarchy)
            {
                ring = shockwavePool[i];
                break;
            }
        }
        if (ring == null)
        {
            ring = Instantiate(shockwaveRingPrefab, transform);
            shockwavePool.Add(ring);
        }
        ring.Launch(tanker.transform.position);
        activeShockwaves.Add(ring);
    }
    public void ResetEnemies()
    {
        for (int i = 0; i < activeEnemies.Count; i++)
        {
            activeEnemies[i].gameObject.SetActive(false);
        }
        activeEnemies.Clear();
        for (int i = 0; i < projectilePool.Count; i++)
        {
            projectilePool[i].gameObject.SetActive(false);
        }
        for (int i = 0; i < activeShockwaves.Count; i++)
        {
            activeShockwaves[i].gameObject.SetActive(false);
        }
        activeShockwaves.Clear();
        nextSpawnTime = Time.time;
        activeTankerCount = 0;
    }
    public int DamageEnemiesInRadius(Vector2 center, float radius, int damage, bool singleTargetOnly = false, bool clearProjectiles = false)
    {
        int kills = 0;
        float radiusSqr = radius * radius;

        
        if (clearProjectiles)
        {
            for (int p = 0; p < projectilePool.Count; p++)
            {
                EnemyProjectile proj = projectilePool[p];
                if (proj.gameObject.activeInHierarchy && ((Vector2)proj.transform.position - center).sqrMagnitude <= radiusSqr)
                {
                    proj.gameObject.SetActive(false);
                }
            }
        }

        
        int cellRadius = Mathf.CeilToInt((radius + cellSize) / cellSize);
        Vector2Int centerCell = GetCellCoords(center);

        for (int dx = -cellRadius; dx <= cellRadius; dx++)
        {
            for (int dy = -cellRadius; dy <= cellRadius; dy++)
            {
                Vector2Int cell = new Vector2Int(centerCell.x + dx, centerCell.y + dy);
                if (!spatialGrid.TryGetValue(cell, out List<EnemyChaser> list)) continue;

                for (int i = list.Count - 1; i >= 0; i--)
                {
                    EnemyChaser enemy = list[i];
                    if (!enemy.gameObject.activeInHierarchy) continue;

                    bool hit = enemy.isBoxShape
                        ? CheckCircleBoxOverlap(center, radius, enemy.transform.position, enemy.halfExtents, out _, out _)
                        : ((Vector2)enemy.transform.position - center).sqrMagnitude <= (radius + enemy.bodyRadius) * (radius + enemy.bodyRadius);

                    if (hit)
                    {
                        bool wasAlive = enemy.currentHealth > 0;
                        enemy.TakeDamage(damage);

                        if (wasAlive && !enemy.gameObject.activeInHierarchy)
                        {
                            kills++;
                            PlayerFigthing.Instance?.RegisterEnemyKill(enemy.enemyType == EnemyChaser.EnemyType.Tanker);
                        }

                        if (singleTargetOnly) return kills;
                    }
                }
            }
        }
        return kills;
    }

    public Transform GetNearestEnemy(Vector3 fromPos, float maxRange)
    {
        Transform nearest = null;
        float bestSqrDist = maxRange * maxRange;
        for (int i = 0; i < activeEnemies.Count; i++)
        {
            EnemyChaser enemy = activeEnemies[i];
            if (!enemy.gameObject.activeInHierarchy) continue;
            float sqrDist = (enemy.transform.position - fromPos).sqrMagnitude;
            if (sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                nearest = enemy.transform;
            }
        }
        return nearest;
    }
    private bool CheckCircleBoxOverlap(Vector2 circlePos, float circleRadius, Vector2 boxCenter, Vector2 boxHalfExtents, out Vector2 pushDir, out float overlap)
    {
        float closestX = Mathf.Clamp(circlePos.x, boxCenter.x - boxHalfExtents.x, boxCenter.x + boxHalfExtents.x);
        float closestY = Mathf.Clamp(circlePos.y, boxCenter.y - boxHalfExtents.y, boxCenter.y + boxHalfExtents.y);
        Vector2 closestPoint = new Vector2(closestX, closestY);
        Vector2 diff = circlePos - closestPoint;
        float sqrDist = diff.sqrMagnitude;
        if (sqrDist < circleRadius * circleRadius)
        {
            float dist = Mathf.Sqrt(sqrDist);
            if (dist > 0.0001f)
            {
                pushDir = diff / dist;
                overlap = circleRadius - dist;
            }
            else
            {
                pushDir = (circlePos - boxCenter).normalized;
                if (pushDir == Vector2.zero) pushDir = Vector2.up;
                overlap = circleRadius;
            }
            return true;
        }
        pushDir = Vector2.zero;
        overlap = 0f;
        return false;
    }
    private Vector2Int GetCellCoords(Vector3 pos)
    {
        return new Vector2Int(
        Mathf.FloorToInt(pos.x / cellSize),
        Mathf.FloorToInt(pos.y / cellSize)
        );
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(arenaCenter, spawnRadius);
    }
}