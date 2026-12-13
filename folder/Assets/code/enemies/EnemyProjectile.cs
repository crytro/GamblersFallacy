using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    public float speed = 7f;
    public int damage = 1;
    public float hitRadius = 0.25f;
    public float maxLifetime = 4f;

    private Vector3 direction;
    private float spawnTime;
    private Transform player;


    public void Launch(Vector3 dir, Transform targetPlayer)
    {
        direction = dir.normalized;
        player = targetPlayer;

        spawnTime = Time.time;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.play) return;

        transform.position += direction * speed * Time.deltaTime;

        
        if (Time.time - spawnTime >= maxLifetime)
        {
            gameObject.SetActive(false);
            return;
        }

        
        if (player != null && (player.position - transform.position).sqrMagnitude <= hitRadius * hitRadius)
        {
            if (PlayerFigthing.Instance != null) PlayerFigthing.Instance.TakeDamage(damage);
            gameObject.SetActive(false);
        }
    }
    void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
}
