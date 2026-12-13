using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class PlayerFigthing : MonoBehaviour
{


    public float hp;
    public float maxHealth = 100f;
    public bool canTakeDamage = true;
    public Slider slider;
    public static PlayerFigthing Instance { get; private set; }

    [Header("Invincibility Frames")]
    public float hitIFrameDuration = 0.75f; 
    public SpriteRenderer playerSprite;     

    private float invincibleUntil = 0f;
    private int lastHitDamage = 0;

    private int killCount = 0;
    public int killsPerHeal = 20;

    public void Heal(int amount)
    {
        hp = Mathf.Min(maxHealth, hp + amount);
        if (slider != null) slider.value = hp;
    }

    public void RegisterEnemyKill(bool wasTanker)
    {
        killCount++;
        if (wasTanker || killCount % killsPerHeal == 0)
        {
            Heal(1);
        }
    }


    public void TakeDamage(int damageAmount)
    {

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.playerHurtClip, 1f, 0f, 0.05f);

        if (Time.time < invincibleUntil)
        {
            
            if (damageAmount > lastHitDamage)
            {
                int bonusDamage = damageAmount - lastHitDamage;
                lastHitDamage = damageAmount;
                ApplyDamage(bonusDamage);
            }
            return;
        }

        lastHitDamage = damageAmount;
        invincibleUntil = Time.time + hitIFrameDuration;
        StartCoroutine(FlashIFrames(hitIFrameDuration));
        ApplyDamage(damageAmount);
    }

    private void ApplyDamage(int amount)
    {
        hp = Mathf.Max(0, hp - amount);
        if (slider != null) slider.value = hp;

        if (hp <= 0)
        {
            if (GameManager.Instance != null) GameManager.Instance.endRun(1f); 
        }
    }


    private IEnumerator FlashIFrames(float duration)
    {
        if (playerSprite == null) yield break;

        float endTime = Time.time + duration;
        Color originalColor = playerSprite.color;

        while (Time.time < endTime)
        {
            
            playerSprite.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0.3f);
            yield return new WaitForSeconds(0.4f);
            playerSprite.color = originalColor;
            yield return new WaitForSeconds(0.4f);
        }

        playerSprite.color = originalColor;
    }
    public void GrantIFrames(float duration)
    {
        lastHitDamage = 9999999;
        invincibleUntil = Mathf.Max(invincibleUntil, Time.time + duration);
    }



    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            
            Destroy(gameObject);
            return;
        }

        
        Instance = this;
    }
    
    void Start()
    {
        restart();
    }
    public void restart()
    {
        invincibleUntil = 0f;
        canTakeDamage = true;
        hp = maxHealth;

        if (slider != null)
        {
            slider.maxValue = maxHealth;
            slider.value = hp;
        }
        transform.position = EnemyManager.Instance.arenaCenter;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.7f);
    }
}
