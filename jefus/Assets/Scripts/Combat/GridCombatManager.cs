using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CombatCharacterPlacer))]
[RequireComponent(typeof(CombatCameraAnimator))]
public class GridCombatManager : MonoBehaviour
{
    public static GridCombatManager Instance { get; private set; }
    public static bool IsInCombat => Instance != null && Instance.isInCombat;
    public GameObject CurrentOppObject => oppObject;

    [Header("Références")]
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private CombatGridView combatGridView;
    [SerializeField] private GameObject heroObject;
    [SerializeField] private GameObject[] oppVariants;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private MovementSystem movementSystem;

    [Header("UI")]
    [SerializeField] private GameObject combatHUD;
    [SerializeField] private CombatEndScreen combatEndScreen;
    [SerializeField] private GameObject combatVignette;
    [SerializeField] private GameObject[] objectsToHideDuringCombat;
    [SerializeField] private float combatTriggerDistance = 3f;

    [Header("Démarrage automatique")]
    [Tooltip("Cocher si le combat doit démarrer automatiquement au chargement de la scène (ex: scène boss après portail)")]
    [SerializeField] private bool startCombatOnLoad = false;
    [Tooltip("Le monstre à affronter si startCombatOnLoad est coché")]
    [SerializeField] private GameObject autoStartOpp;

    private CombatCharacterPlacer characterPlacer;
    private CombatCameraAnimator cameraAnimator;
    private GameObject oppObject;
    private bool isInCombat;
    private Vector3 preCombatHeroPosition;
    private Vector3 preCombatOppPosition;
    private bool[] oppVariantsInitialActive;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance         = this;
        characterPlacer  = GetComponent<CombatCharacterPlacer>();
        cameraAnimator   = GetComponent<CombatCameraAnimator>();
    }

    private void Start()
    {
        SetGridVisible(false);
        if (combatHUD != null) combatHUD.SetActive(false);

        if (oppVariants != null)
        {
            oppVariantsInitialActive = new bool[oppVariants.Length];
            for (int i = 0; i < oppVariants.Length; i++)
                oppVariantsInitialActive[i] = oppVariants[i] != null && oppVariants[i].activeSelf;
        }

        if (heroObject == null)
        {
            heroObject = GameObject.FindWithTag("Player");
            if (heroObject == null) Debug.LogWarning("[GridCombatManager] Hero introuvable ! Vérifie le tag 'Player'.");
        }

        // Démarrage automatique du combat (ex : scène boss après portail)
        if (startCombatOnLoad && autoStartOpp != null)
            StartCoroutine(AutoStartCombatRoutine());
    }

    // Attend une frame pour que tous les Start() s'exécutent avant de lancer le combat
    private IEnumerator AutoStartCombatRoutine()
    {
        yield return null;
        StartCombatWithMonster(autoStartOpp);
    }

    private GameObject GetNearbyOpp()
    {
        if (oppVariants == null) return null;
        foreach (GameObject opp in oppVariants)
        {
            if (opp == null || !opp.activeSelf) continue;
            if (Vector2.Distance(heroObject.transform.position, opp.transform.position) <= combatTriggerDistance)
                return opp;
        }
        return null;
    }

    public void EnterCombat()
    {
        if (isInCombat) return;
        isInCombat = true;

        HideOtherOpponents();
        preCombatHeroPosition = heroObject.transform.position;
        if (oppObject != null) preCombatOppPosition = oppObject.transform.position;

        oppObject?.GetComponent<OppAI>()?.InitHero(heroObject);
        if (combatVignette != null) combatVignette.SetActive(true);
        SetSceneObjectsVisible(false);
        DisableHeroForCombat();
        DisableOppForCombat();

        if (cameraFollow != null) { cameraFollow.SnapToTarget(); cameraFollow.enabled = false; }
        cameraAnimator.Init(Camera.main);
        characterPlacer.Init(combatGrid);
        StartCoroutine(EnterCombatAnimation());
    }

    private void HideOtherOpponents()
    {
        if (oppVariants == null) return;
        foreach (GameObject opp in oppVariants)
            if (opp != null && opp != oppObject) opp.SetActive(false);
    }

    private IEnumerator EnterCombatAnimation()
    {
        ResetOppStats();
        combatGrid.Initialize();
        combatGridView.RebuildView();
        SetGridVisible(false);

        yield return StartCoroutine(cameraAnimator.AnimateEnter());

        combatGrid.Initialize();
        combatGridView.RebuildView();
        SetGridVisible(true);
        characterPlacer.PlaceHero(heroObject);
        characterPlacer.PlaceOpp(oppObject);
        yield return new WaitForSeconds(0.15f);

        ActivateCombatHUD();
        InitializeCombatState();
        Debug.Log("Mode combat activé !");
    }

    private void ResetOppStats()
    {
        if (oppObject == null) return;
        oppObject.GetComponentInChildren<OppVisual>()?.ResetStats();
        oppObject.GetComponent<OppAI>()?.ResetForCombat();
    }

    private void ActivateCombatHUD()
    {
        if (combatHUD != null) combatHUD.SetActive(true);
        CombatHUDManager hudManager = FindFirstObjectByType<CombatHUDManager>(FindObjectsInactive.Include);
        if (hudManager != null) hudManager.gameObject.SetActive(true);
    }

    private void InitializeCombatState()
    {
        ApplyQuestBonuses();
        movementSystem?.ResetBonusPM();
        SetupFacingTargets();
        // StartCombatActions en premier pour que StartMovementPhase initialise
        // RemainingPM avant que ForceRefreshHUD le lise — sinon le HUD affiche
        // l'ancienne valeur PM du combat précédent.
        StartCombatActions();
        CombatHUDManager.Instance?.ForceRefreshHUD();
    }

    private void ApplyQuestBonuses()
    {
        CombatHUDManager.Instance?.ResetCombatBonuses();
        if (QuestManager.Instance?.PermanentBonusPA > 0)
            CombatHUDManager.Instance?.AddActionPoints(QuestManager.Instance.PermanentBonusPA);
        if (QuestManager.Instance?.PermanentBonusDamage > 0)
            CombatHUDManager.Instance?.AddBonusDamage(QuestManager.Instance.PermanentBonusDamage);
    }

    private void SetupFacingTargets()
    {
        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        OppVisual  oppVisual  = oppObject != null ? oppObject.GetComponentInChildren<OppVisual>() : null;
        heroVisual?.SetFaceTarget(oppVisual?.transform);
        oppVisual?.SetFaceTarget(heroVisual?.transform);
    }

    private void StartCombatActions()
    {
        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        if (heroVisual != null) movementSystem?.StartMovementPhase(heroVisual);
        CombatManager.Instance?.StartPlayerTurn();
    }

    public void ExitCombat()
    {
        if (!isInCombat) return;
        isInCombat = false;
        RestoreOtherOpponents();
        StopCombatSystems();
        HideCombatUI();
        EnableHeroAfterCombat();
        EnableOppAfterCombat();
        RestoreCameraAfterCombat();
        Debug.Log("Mode combat terminé !");
    }

    private void StopCombatSystems()
    {
        SetGridVisible(false);
        movementSystem?.StopMovementPhase();
        CombatHUDManager.Instance?.HideBannerImmediate();
        CombatManager.Instance?.StopAllCoroutines();
    }

    private void HideCombatUI()
    {
        combatEndScreen?.Hide();
        Time.timeScale = 1f;
        if (combatHUD != null) combatHUD.SetActive(false);
        if (combatVignette != null) combatVignette.SetActive(false);
        SetSceneObjectsVisible(true);
    }

    private void RestoreCameraAfterCombat()
    {
        if (cameraFollow == null) return;
        cameraFollow.enabled = true;
        cameraAnimator.RestoreCamera();
    }

    private void RestoreOtherOpponents()
    {
        if (oppVariants == null) return;
        for (int i = 0; i < oppVariants.Length; i++)
        {
            bool wasActive = oppVariantsInitialActive != null && oppVariantsInitialActive[i];
            if (oppVariants[i] != null && oppVariants[i] != oppObject && wasActive)
                oppVariants[i].SetActive(true);
        }
    }

    public void TriggerVictory()
    {
        PlayerStatsManager.Instance?.RegisterKill();
        movementSystem?.StopMovementPhase();
        StartCoroutine(VictorySequence());
        Debug.Log("[GridCombatManager] Victoire !");
    }

    private IEnumerator VictorySequence()
    {
        heroObject.GetComponentInChildren<HeroVisual>()?.PlayWin();
        SoundManager.Instance?.PlayVictory();
        yield return new WaitForSeconds(1.0f);
        CombatHUDManager.Instance?.HideBannerImmediate();
        if (combatHUD != null) combatHUD.SetActive(false);
        if (combatVignette != null) combatVignette.SetActive(false);
        combatEndScreen?.ShowVictory();
    }

    public void TriggerDefeat()
    {
        PlayerStatsManager.Instance?.RegisterDeath();
        movementSystem?.StopMovementPhase();
        CombatHUDManager.Instance?.HideBannerImmediate();
        if (combatHUD != null) combatHUD.SetActive(false);
        if (combatVignette != null) combatVignette.SetActive(false);
        combatEndScreen?.ShowDefeat();
        Debug.Log("[GridCombatManager] Défaite !");
    }

    public void RestartCombat()
    {
        if (combatHUD != null) combatHUD.SetActive(true);
        ResetCombatants();
        characterPlacer.PlaceHero(heroObject);
        characterPlacer.PlaceOpp(oppObject);
        SetupFacingTargets();
        ResetHUDForRestart();
        CombatManager.Instance?.StartPlayerTurn();
    }

    private void ResetCombatants()
    {
        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        OppVisual  oppVisual  = oppObject != null ? oppObject.GetComponentInChildren<OppVisual>() : null;
        FreeOccupiedCells(heroVisual, oppVisual);
        heroVisual?.ResetStats();
        oppVisual?.ResetStats();
        oppObject?.GetComponent<OppAI>()?.ResetForCombat();
    }

    private void ResetHUDForRestart()
    {
        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        CombatHUDManager.Instance?.ForceRefreshHUD();
        CombatHUDManager.Instance?.ResetCombatBonuses();
        movementSystem?.ResetBonusPM();
        CombatHUDManager.Instance?.UpdateHealthBars();
        if (heroVisual != null) movementSystem?.StartMovementPhase(heroVisual);
    }

    private void FreeOccupiedCells(HeroVisual heroVisual, OppVisual oppVisual)
    {
        if (heroVisual != null) combatGrid.GetCell(heroVisual.currentCell)?.SetOccupied(false);
        if (oppVisual  != null) combatGrid.GetCell(oppVisual.currentCell)?.SetOccupied(false);
    }

    public void StartCombatWithMonster(GameObject monster)
    {
        if (isInCombat || monster == null) return;
        monster.SetActive(true);
        oppObject = monster;
        EnterCombat();
    }

    public void ExitCombatVictory()
    {
        if (combatHUD != null) combatHUD.SetActive(true);
        QuestManager.Instance?.OnMonsterKilled(oppObject?.tag);
        if (oppObject != null && oppObject.CompareTag("ZombieKing"))
            QuestManager.Instance?.ForceCompleteQuest3();

        ExitCombat();

        bool neverRespawn = oppObject != null &&
                            (oppObject.CompareTag("BossOpp") || oppObject.CompareTag("ZombieKing"));
        if (neverRespawn)
        {
            oppObject.SetActive(false);
            if (oppObject.CompareTag("BossOpp"))
            {
                SoundManager.Instance?.StopMusic();
                CreditsScreen.Show();
            }
        }
        else StartCoroutine(RespawnOppCoroutine());
    }

    private IEnumerator RespawnOppCoroutine()
    {
        if (oppObject == null) yield break;
        oppObject.SetActive(false);
        yield return new WaitForSeconds(5f);
        if (isInCombat) yield break;
        oppObject.transform.position = preCombatOppPosition;
        oppObject.GetComponentInChildren<OppVisual>()?.ResetStats();
        oppObject.SetActive(true);
        Debug.Log("[GridCombatManager] OPP réapparu à sa position de départ.");
    }

    private void SetGridVisible(bool visible) => combatGridView.SetVisible(visible);

    private void SetSceneObjectsVisible(bool visible)
    {
        if (objectsToHideDuringCombat == null) return;
        foreach (GameObject obj in objectsToHideDuringCombat)
            if (obj != null) obj.SetActive(visible);
    }

    private void DisableHeroForCombat()
    {
        HeroController ctrl = heroObject.GetComponent<HeroController>();
        if (ctrl == null) return;
        ctrl.enabled = false;
        Rigidbody2D rb = heroObject.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.linearVelocity = Vector2.zero; rb.constraints = RigidbodyConstraints2D.FreezeAll; }
    }

    private void DisableOppForCombat()
    {
        if (oppObject == null) return;
        OppController ctrl = oppObject.GetComponent<OppController>();
        if (ctrl != null) { ctrl.StopRoaming(); ctrl.enabled = false; }
        Rigidbody2D rb = oppObject.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.linearVelocity = Vector2.zero; rb.constraints = RigidbodyConstraints2D.FreezeAll; }
    }

    private void EnableHeroAfterCombat()
    {
        HeroVisual visual = heroObject.GetComponentInChildren<HeroVisual>();
        visual?.SetFaceTarget(null);
        visual?.ResetStats();

        // Réinitialiser le scale X du héros — MovementSystem utilise localScale.x
        // pour flipper le sprite en combat, HeroController utilise spriteRenderer.flipX
        // en overworld. Si le scale reste négatif après le combat, les deux systèmes
        // se contredisent et les directions sont inversées.
        Transform heroTransform = visual != null ? visual.transform : heroObject.transform;
        Vector3 scale = heroTransform.localScale;
        scale.x = Mathf.Abs(scale.x);
        heroTransform.localScale = scale;

        HeroController heroCtrl = heroObject.GetComponent<HeroController>();
        if (heroCtrl != null) heroCtrl.enabled = true;
        heroObject.transform.position = preCombatHeroPosition;
        Rigidbody2D rb = heroObject.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.constraints = RigidbodyConstraints2D.FreezeRotation; rb.linearVelocity = Vector2.zero; }
    }

    private void EnableOppAfterCombat()
    {
        if (oppObject == null) return;
        oppObject.GetComponent<OppAI>()?.ResetForCombat();
        oppObject.GetComponent<BossOppAI>()?.RestartPatrol();
        oppObject.GetComponentInChildren<OppVisual>()?.SetFaceTarget(null);
        OppController ctrl = oppObject.GetComponent<OppController>();
        if (ctrl != null) ctrl.enabled = true;
        oppObject.transform.position = preCombatOppPosition;
        Rigidbody2D rb = oppObject.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.constraints = RigidbodyConstraints2D.FreezeRotation; rb.linearVelocity = Vector2.zero; }
        oppObject.GetComponentInChildren<OppVisual>()?.PlayPause();
    }

    private void OnGUI()
    {
        if (isInCombat || DebugGridPreview.IsPreviewActive) return;
        GameObject nearby = GetNearbyOpp();
        if (nearby == null) return;
        if (GUI.Button(new Rect(10, 10, 150, 40), "Lancer le combat"))
        {
            oppObject = nearby;
            EnterCombat();
        }
    }
}
