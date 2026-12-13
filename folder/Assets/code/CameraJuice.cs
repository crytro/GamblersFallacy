using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class CameraJuice : MonoBehaviour
{
    [Header("Zoom Settings")]
    public CinemachineCamera cineCam;
    public float baseOrthoSize = 8f;
    public float zoomOutPerCrank = 0.35f;
    public float zoomSmoothSpeed = 3f;

    [Header("Post-Processing Juice")]
    public Volume globalVolume;
    private ChromaticAberration chromAb;
    private Vignette vignette;

    private void Awake()
    {
        if (cineCam == null) cineCam = GetComponent<CinemachineCamera>();
        if (cineCam != null) baseOrthoSize = cineCam.Lens.OrthographicSize;

        if (globalVolume != null && globalVolume.profile != null)
        {
            globalVolume.profile.TryGet(out chromAb);
            globalVolume.profile.TryGet(out vignette);
        }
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

        float overdriveT = (GameManager.Instance.play && GameManager.Instance.cranks >= 8f)
    ? Mathf.Clamp01((GameManager.Instance.cranks - 8f) / 3f) // 0.0 at Crank 8 -> 1.0 at Crank 11
    : 0f;

        if (chromAb != null)
        {
            chromAb.intensity.value = Mathf.Lerp(chromAb.intensity.value, overdriveT * 0.3f, Time.deltaTime * 4f);
        }
        if (vignette != null)
        {
            vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, 0.25f + overdriveT * 0.15f, Time.deltaTime * 4f);
        }
    }
    private void OnDisable()
    {
        if (cineCam != null)
        {
            LensSettings lens = cineCam.Lens;
            lens.OrthographicSize = baseOrthoSize;
            cineCam.Lens = lens;
            chromAb.intensity.value = 0f;
            vignette.intensity.value = 0.25f;
        }
    }

}
