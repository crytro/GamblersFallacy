using System;
using UnityEngine;

public class explosionCleanUp : MonoBehaviour
{
    public float effectRadius = 2.5f;
    
    private void Start()
    {
        
        float animLength = GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).length;
        Destroy(gameObject, animLength);
    }

    
    
    public event Action<explosionCleanUp> OnTriggerFrame;

    
    public void TriggerCodeOnFrame()
    {
        OnTriggerFrame?.Invoke(this);
    }

    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, effectRadius);
    }
    
    void Update()
    {
        
    }
}
