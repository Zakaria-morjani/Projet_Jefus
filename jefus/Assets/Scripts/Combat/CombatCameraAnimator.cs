using System.Collections;
using UnityEngine;

[RequireComponent(typeof(GridCombatManager))]
public class CombatCameraAnimator : MonoBehaviour
{
    [SerializeField] private float combatZoomSize    = 7f;
    [SerializeField] private float cameraYOffset     = 1.75f;
    [SerializeField] private float animationDuration = 0.5f;

    private Camera mainCam;
    private float originalZoomSize;

    public void Init(Camera cam)
    {
        mainCam          = cam;
        originalZoomSize = cam.orthographicSize;
    }

    public IEnumerator AnimateEnter()
    {
        Vector3 startPos  = mainCam.transform.position;
        Vector3 targetPos = startPos + new Vector3(0, cameraYOffset, 0);
        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float smooth = SmoothStep(Mathf.Clamp01(elapsed / animationDuration));
            mainCam.orthographicSize   = Mathf.Lerp(originalZoomSize, combatZoomSize, smooth);
            mainCam.transform.position = Vector3.Lerp(startPos, targetPos, smooth);
            yield return null;
        }

        mainCam.orthographicSize   = combatZoomSize;
        mainCam.transform.position = targetPos;
    }

    public void RestoreCamera()
    {
        if (mainCam != null) mainCam.orthographicSize = originalZoomSize;
    }

    private float SmoothStep(float t) => t * t * (3f - 2f * t);
}
