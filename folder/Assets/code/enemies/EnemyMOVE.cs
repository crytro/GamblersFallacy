using UnityEngine;
using UnityEngine.UIElements.Experimental;

public class EnemyMOVE : MonoBehaviour
{
    
    [Header("Movement & Attack Settings")]
    public float moveMult = 3.5f;
    public float hitRadius = 0.6f;
    public int damageMult = 1;
    public float attackCooldown = 1f;
    public float value = 1f;

    
    private static Transform cachedPlayer;
    private static PlayerFigthing playerScript; 

    public float hitRadiusSqr;
    public float nextAttackTime;

    private void Awake()
    {
        hitRadiusSqr = hitRadius * hitRadius;

        
        if (cachedPlayer == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                cachedPlayer = playerObj.transform;
                playerScript = playerObj.GetComponent<PlayerFigthing>();
            }
            else
            {
                Debug.Log("player ot found");
            }
        }

    }

    private void OnEnable()
    {
        
        nextAttackTime = 0f;
    }


    public void Die()
    {
        
        gameObject.SetActive(false);
        GameManager.Instance.score += value;
    }

}