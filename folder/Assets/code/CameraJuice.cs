using Unity.Cinemachine;
using UnityEngine;

public class CameraJuice : MonoBehaviour
{
    [Header("Zoom Settings")]
    public CinemachineCamera cineCam;
    public float baseOrthoSize = 8f;       
    public float zoomOutPerCrank = 0.35f;  
    public float zoomSmoothSpeed = 3f;     

    private void Awake()
    {
        if (cineCam == null) cineCam = GetComponent<CinemachineCamera>();
        if (cineCam != null) baseOrthoSize = cineCam.Lens.OrthographicSize;
    }

    private void Update()
    {
        if (cineCam == null || GameManager.Instance == null) return;

        float targetSize = baseOrthoSize;

        
        
        if (GameManager.Instance.play && GameManager.Instance.cranks >= 8f)
        {
            targetSize = baseOrthoSize + (GameManager.Instance.cranks - 8f) * zoomOutPerCrank;
        }

        
        LensSettings lens = cineCam.Lens;
        lens.OrthographicSize = Mathf.Lerp(lens.OrthographicSize, targetSize, Time.deltaTime * zoomSmoothSpeed);
        cineCam.Lens = lens;
    }
    private void OnDisable()
    {
        if (cineCam != null)
        {
            LensSettings lens = cineCam.Lens;
            lens.OrthographicSize = baseOrthoSize;
            cineCam.Lens = lens;
        }
    }

}
