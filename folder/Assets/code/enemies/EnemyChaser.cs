using UnityEngine;

public class EnemyChaser : MonoBehaviour
{
    public enum EnemyType { Chaser, Flanker, Ranged, Tanker }

    [Header("Enemy Stats")]
    public EnemyType enemyType = EnemyType.Chaser;
    public float moveSpeed = 3.5f;
    public float bodyRadius = 0.4f; 
    public float damage = 1;

    public float maxHealth = 1;
    public float pushResistance = 0.5f; 
    [HideInInspector] public float currentHealth;

    [Header("Shape Settings")]
    public bool isBoxShape = false;
    public Vector2 halfExtents = new(0.8f, 0.8f);



    [Header("Flanker Settings (Scatters Around Player)")]
    public float flankDistance = 3f; 

    [Header("Ranged Settings (Stops & Shoots)")]
    public float stopAndShootRange = 6f;
    public float fireCooldown = 2f;

    [Header("Tanker Jump Shockwave Settings")]
    public float slamCooldown = 3.5f;      
    public float windupDuration = 0.6f;    
    public float shockwaveRadius = 4.5f;   
    public float shockwaveForce = 28f;     
    public GameObject shockwaveVfxPrefab;  

    [HideInInspector] public float nextSlamTime;
    [HideInInspector] public float windupEndTime;
    [HideInInspector] public bool isWindingUp;
    [HideInInspector] public Vector3 baseScale;
    [HideInInspector] public Vector2 knockbackVelocity;

    [HideInInspector] public float nextAttackTime;
    [HideInInspector] public float flankAngleOffset; 
    [HideInInspector] public bool isPushedByWave;


    void Awake()
    {
        baseScale = transform.localScale;

    }

    private void OnEnable()
    {
        float cranks = GameManager.Instance != null ? GameManager.Instance.cranks : 1f;

        currentHealth = maxHealth; 


        nextAttackTime = Time.time + Random.Range(0.2f, 1f);
        flankAngleOffset = Random.Range(0f, 360f);
        knockbackVelocity = Vector2.zero;
        isWindingUp = false;
        nextSlamTime = Time.time + Random.Range(1.5f, slamCooldown);
        if (baseScale != Vector3.zero) transform.localScale = baseScale;
    }


    public void Die()
    {
        GameManager.Instance.score += maxHealth * GameManager.Instance.cranks;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyDeathClip, 0.25f, 0.06f, 0.2f);
        gameObject.SetActive(false);
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        if (isBoxShape)
        {
            Gizmos.DrawWireCube(transform.position, (Vector3)(halfExtents * 2f));
        }
        else
        {
            Gizmos.DrawWireSphere(transform.position, bodyRadius);
        }
    }

}
