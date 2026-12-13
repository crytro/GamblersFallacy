using UnityEngine;

public class ShockwaveRing : MonoBehaviour
{
    [Header("Shockwave Wavefront Settings")]
    public float maxRadius = 6f;
    public float duration = 0.8f;
    public float ringThickness = 0.6f;     
    public float pushSpeed = 14f;          
    public bool affectPlayer = true;       

    [HideInInspector] public float currentRadius;
    [HideInInspector] public float elapsed;
    [HideInInspector] public Vector2 origin;
    [HideInInspector] public bool hasPushedPlayer;
    [HideInInspector] public float previousRadius;

    private SpriteRenderer spriteRenderer;
    private Color initialColor;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) initialColor = spriteRenderer.color;
    }

    public void Launch(Vector2 spawnPos)
    {
        origin = spawnPos;
        transform.position = spawnPos;
        hasPushedPlayer = false;
        previousRadius = 0.2f;
        currentRadius = 0.2f;
        elapsed = 0f;
        if (spriteRenderer != null) spriteRenderer.color = initialColor;
        gameObject.SetActive(true);
    }

    
    public bool StepWave(float dt)
    {
        elapsed += dt;
        if (elapsed >= duration)
        {
            gameObject.SetActive(false);
            return false; 
        }

        float t = elapsed / duration;
        previousRadius = currentRadius;
        
        currentRadius = Mathf.Lerp(0.2f, maxRadius, 1f - (1f - t) * (1f - t));

        
        transform.localScale = Vector3.one * (currentRadius * 2f);

        
        if (spriteRenderer != null)
        {
            Color c = initialColor;
            c.a = Mathf.Lerp(initialColor.a, 0f, t);
            spriteRenderer.color = c;
        }

        return true; 
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? (Vector3)origin : transform.position;

        
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, maxRadius);

        
        
        float previewRadius = Application.isPlaying ? currentRadius : (maxRadius * 0.5f);
        float innerEdge = Mathf.Max(0f, previewRadius - ringThickness);
        float outerEdge = previewRadius + ringThickness;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, innerEdge);
        Gizmos.DrawWireSphere(center, outerEdge);
    }

}