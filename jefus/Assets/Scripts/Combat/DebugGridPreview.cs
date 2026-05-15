using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Permet de prévisualiser la grille de combat hors combat (touche R).
/// </summary>
public class DebugGridPreview : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private CombatGrid      combatGrid;
    [SerializeField] private CombatGridView  combatGridView;
    [SerializeField] private CameraFollow    cameraFollow;
    [SerializeField] private GameObject      heroObject;
    [SerializeField] private GameObject[]    objectsToHideDuringPreview;

    [Header("Caméra")]
    [SerializeField] private float zoomSize     = 7f;
    [SerializeField] private float yOffset      = -2f;
    [SerializeField] private float animDuration = 0.4f;

    public static bool IsPreviewActive { get; private set; }

    private bool      isGridVisible;
    private Vector3   savedCamPos;
    private float     savedCamZoom;
    private Coroutine currentAnim;

    private void Update()
    {
        if (GridCombatManager.IsInCombat) return;
        if (Input.GetKeyDown(KeyCode.R)) Toggle();
    }

    private void Toggle() { if (isGridVisible) Hide(); else Show(); }

    private void Show()
    {
        if (isGridVisible) return;
        isGridVisible    = true;
        IsPreviewActive  = true;
        FreezeHero();
        HideObjects();
        Camera cam = Camera.main;
        if (currentAnim == null) { savedCamPos = cam.transform.position; savedCamZoom = cam.orthographicSize; }
        cameraFollow.enabled = false;
        StartCameraAnimation(zoomSize, savedCamPos + new Vector3(0, yOffset, 0), OnZoomInDone);
    }

    private void Hide()
    {
        if (!isGridVisible) return;
        isGridVisible   = false;
        IsPreviewActive = false;
        combatGridView.SetVisible(false);
        ShowObjects();
        UnfreezeHero();
        StartCameraAnimation(savedCamZoom, savedCamPos, OnZoomOutDone);
    }

    private void FreezeHero()
    {
        HeroController ctrl = heroObject.GetComponent<HeroController>();
        if (ctrl != null) ctrl.enabled = false;
        heroObject.GetComponentInChildren<HeroVisual>()?.PlayWalk(false);
        Rigidbody2D rb = heroObject.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    private void UnfreezeHero()
    {
        HeroController ctrl = heroObject.GetComponent<HeroController>();
        if (ctrl != null) ctrl.enabled = true;
    }

    private void HideObjects()
    {
        foreach (var obj in objectsToHideDuringPreview)
            if (obj != null) obj.SetActive(false);
    }

    private void ShowObjects()
    {
        foreach (var obj in objectsToHideDuringPreview)
            if (obj != null) obj.SetActive(true);
    }

    private void StartCameraAnimation(float targetZoom, Vector3 targetPos, Action onDone)
    {
        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(AnimateCamera(targetZoom, targetPos, onDone));
    }

    private IEnumerator AnimateCamera(float targetZoom, Vector3 targetPos, Action onDone)
    {
        Camera cam = Camera.main;
        float startZoom = cam.orthographicSize;
        Vector3 startPos = cam.transform.position;
        float elapsed = 0f;
        while (elapsed < animDuration)
        {
            elapsed += Time.deltaTime;
            float smooth = SmoothStep(elapsed / animDuration);
            ApplyCameraState(cam, Mathf.Lerp(startZoom, targetZoom, smooth), Vector3.Lerp(startPos, targetPos, smooth));
            yield return null;
        }
        ApplyCameraState(cam, targetZoom, targetPos);
        currentAnim = null;
        onDone?.Invoke();
    }

    private float SmoothStep(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private void ApplyCameraState(Camera cam, float zoom, Vector3 pos)
    {
        cam.orthographicSize = zoom;
        cam.transform.position = pos;
    }

    private void OnZoomInDone()
    {
        combatGrid.Initialize();
        combatGridView.RebuildView();
        combatGridView.SetVisible(true);
    }

    private void OnZoomOutDone() => cameraFollow.enabled = true;
}
