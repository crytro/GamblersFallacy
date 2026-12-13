using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;
using System.Collections;
using Unity.VisualScripting;
using UnityEditor;

public class PlayerMOVE : MonoBehaviour
{

    public SpriteRenderer sprite;
    public PlayerWeapons playerWeapons;
    [Header("Arena limits")]
    public float minX;
    public float maxX;
    public float minY;
    public float maxY;


    public float gizmoHeight;

    [Header("player movement")]
    public bool canMove = true;
    public GameObject moveLine;
    public float moveMult = 40f;
    public float moveInput;
    public Vector2 moveAngleVector = new Vector2(1f, 0f);
    public float moveAnglefromXaxis= 0f;


    [Header("Dash Settings")]
    public float dashMult = 30f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 1.25f;
    public float lastMoveDirection = 1f; 
    public bool isDashing;
    public bool canDash = true;

    
    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<float>();

        if (moveInput != 0f)
        {
            lastMoveDirection = Mathf.Sign(moveInput);
        }
    }

    (Vector2 dir, float angle) rando2dir(float maxAngle)
    {
        float moveAngleRad = Random.Range(-maxAngle, maxAngle) * Mathf.Deg2Rad;
        return ( new Vector2 (Mathf.Cos(moveAngleRad), Mathf.Sin(moveAngleRad)), moveAngleRad* Mathf.Rad2Deg);
    }


    

     public void OnDash(InputAction.CallbackContext context)
    {
        if (context.performed && canDash && canMove &&  GameManager.Instance != null && GameManager.Instance.play)
        {
            StartCoroutine(DashCoroutine());
        }
    }

    IEnumerator DashCoroutine()
    {
        canDash = false;
        isDashing = true;
        PlayerFigthing.Instance.GrantIFrames(dashDuration);
        if (playerWeapons != null) playerWeapons.TriggerDashExplosion(transform.position);

        float dashDirection = moveInput != 0f ? Mathf.Sign(moveInput) : lastMoveDirection;
        float elapsed = 0f;
        StartCoroutine(MakeInvinc(dashDuration));

        while (elapsed < dashDuration)
        {
            Vector3 dashStep = (Vector3)(dashDirection * dashMult * Time.deltaTime * moveAngleVector);
            MoveWithoutSliding(dashStep);

            elapsed += Time.deltaTime;
            yield return null;
        }

        isDashing = false;
        (moveAngleVector, moveAnglefromXaxis) = rando2dir(80f);
        moveLine.transform.localRotation = quaternion.identity;
        moveLine.transform.Rotate(0f, 0f, moveAnglefromXaxis);

        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    private void MoveWithoutSliding(Vector3 step)
    {
        Vector3 currentPos = transform.position;
        Vector3 nextPos = currentPos + step;

        bool hitsLeft = nextPos.x < minX && step.x < 0f;
        bool hitsRight = nextPos.x > maxX && step.x > 0f;
        bool hitsBottom = nextPos.y < minY && step.y < 0f;
        bool hitsTop = nextPos.y > maxY && step.y > 0f;

        if (hitsLeft || hitsRight || hitsBottom || hitsTop)
        {
            float t = 1f;
            if (hitsLeft) t = Mathf.Min(t, (minX - currentPos.x) / step.x);
            if (hitsRight) t = Mathf.Min(t, (maxX - currentPos.x) / step.x);
            if (hitsBottom) t = Mathf.Min(t, (minY - currentPos.y) / step.y);
            if (hitsTop) t = Mathf.Min(t, (maxY - currentPos.y) / step.y);

            transform.position = currentPos + step * Mathf.Clamp01(t);
            return;
        }

        transform.position = nextPos;
    }

    IEnumerator MakeInvinc(float duration)
    {
        PlayerFigthing.Instance.canTakeDamage = false;
        sprite.color = Color.blue;
        yield return new WaitForSeconds(duration);
        sprite.color = Color.white;
        PlayerFigthing.Instance.canTakeDamage = true;
    }

    public void RefundDash()
    {
        canDash = true;
    }


    
    void Update()
    {
        if(!GameManager.Instance.play) return;

        if (isDashing)
        {
            canMove = false;
        } else if(!isDashing)
        {
            canMove = true;
        }
        
        if (canMove && moveInput != 0f)
        {
            Vector3 step = (Vector3)(moveAngleVector * (moveInput * moveMult * Time.deltaTime));
            MoveWithoutSliding(step);
        }


    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        Vector3 center = new((minX + maxX) / 2f, (minY + maxY) / 2f, 0f);
        Vector3 size = new(maxX - minX, maxY - minY, 0f);

        Gizmos.DrawWireCube(center, size);
    }
}

