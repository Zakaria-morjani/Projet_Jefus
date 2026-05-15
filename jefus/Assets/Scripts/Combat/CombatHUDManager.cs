using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CombatHUDManager : MonoBehaviour
{
    public static CombatHUDManager Instance { get; private set; }

    [Header("Boutons sorts")]
    [SerializeField] private Button[] spellButtons;
    [SerializeField] private Button endTurnButton;
    [SerializeField] private GameObject rangedProjectilePrefab;
    [SerializeField] private float heroProjectileLaunchDelay = 0.4f;

    [Header("Références combat")]
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private CombatGridView combatGridView;
    [SerializeField] private GameObject oppObject;
    [SerializeField] private GameObject heroObject;
    [SerializeField] private MovementSystem movementSystem;

    [Header("Effets Visuels")]
    public ParticleSystem paParticles;

    [Header("UI Textes - Stats")]
    [SerializeField] private TextMeshProUGUI heroPAText;
    [SerializeField] private TextMeshProUGUI heroPMText;
    [SerializeField] private TextMeshProUGUI heroHealthText;
    [SerializeField] private TextMeshProUGUI oppHealthText;
    [SerializeField] private Slider heroHealthSlider;
    [SerializeField] private Slider oppHealthSlider;

    private HeroVisual heroVisual;
    private OppVisual oppVisual;
    private OppAI oppAI;

    // Retourne toujours le monstre actif du combat en cours.
    // Priorité à GridCombatManager (runtime), sinon repli sur l'Inspector.
    private GameObject ActiveOppObject =>
        GridCombatManager.Instance != null
            ? GridCombatManager.Instance.CurrentOppObject
            : oppObject;

    private readonly int[] spellRanges  = { 2, 3, 1, 4, 2 };
    private readonly int[] spellDamages = { 10, 8, 15, 6, 12 };

    public static bool IsSpellMode { get; private set; }
    private List<Vector2Int> highlightedCells = new List<Vector2Int>();
    private int activeSpellDamage;
    private int activeSpellRange;

    private int heroMaxHealth;
    private int oppMaxHealth;

    private int currentPM;
    private int currentPA;

    private int remainingPA = 0;
    private bool isHeroTurn = false;
    private bool isAutoEndingTurn = false;

    private int bonusSpellDamage = 0;

    // Bonus PA accumulés via les cases dorées — persisté d'un tour à l'autre.
    private int bonusPA = 0;
    // Valeur cheat à appliquer après la réinitialisation de OnPlayerTurn (0 = aucun)
    private int cheatPAOverride = 0;

    // ─── Bannière ────────────────────────────────────────────────────────────
    private static readonly Color playerBgColor = new Color(0.10f, 0.35f, 0.10f, 0.85f);
    private static readonly Color playerTextColor = new Color(0.60f, 1.00f, 0.60f, 1f);
    private static readonly Color enemyBgColor = new Color(0.40f, 0.05f, 0.05f, 0.85f);
    private static readonly Color enemyTextColor = new Color(1.00f, 0.40f, 0.40f, 1f);

    private Image bannerBg;
    private TextMeshProUGUI bannerText;
    private MonoBehaviour bannerRunner;
    public static bool IsBannerShowing { get; private set; }

    void Awake()
    {
        Instance = this;
        CreateBanner();
    }

    void Start()
    {
        heroVisual = heroObject != null ? heroObject.GetComponentInChildren<HeroVisual>()
                                        : FindFirstObjectByType<HeroVisual>();
        oppVisual  = oppObject  != null ? oppObject.GetComponent<OppVisual>()
                                        : FindFirstObjectByType<OppVisual>();
        oppAI      = oppObject  != null ? oppObject.GetComponent<OppAI>()
                                        : FindFirstObjectByType<OppAI>();
        if (rangedProjectilePrefab == null)
            rangedProjectilePrefab = Resources.Load<GameObject>("AttackDistanceEffect");
        if (rangedProjectilePrefab == null)
            Debug.LogWarning("[CombatHUDManager] rangedProjectilePrefab non assigné — assigne-le dans l'Inspector ou place AttackDistanceEffect dans Resources/.");

        if (heroVisual != null)
        {
            heroMaxHealth = heroVisual.maxHealth;
            UpdateHeroHealthBar();
        }
        if (oppVisual != null)
        {
            oppMaxHealth = oppVisual.maxHealth;
            UpdateOppHealthBar();
        }

        // 1. Branchement des boutons
        for (int i = 0; i < spellButtons.Length; i++)
        {
            int index = i;
            if (spellButtons[i] == null) continue;

            // Bouton 0 : Attaque (sort)
            if (index == 0) spellButtons[i].onClick.AddListener(() => OnSpellButtonClicked(index));
            // Bouton 1 : Soin
            else if (index == 1) spellButtons[i].onClick.AddListener(OnHealButtonClicked);
            // Bouton 2 : Conversion PM -> PA
            else if (index == 2) spellButtons[i].onClick.AddListener(OnConvertButtonClicked);
            // NOUVEAU - Bouton 4 : Défense
            else if (index == 3) spellButtons[i].onClick.AddListener(OnDefenseButtonClicked);
            // Autres : sorts supplémentaires
            else spellButtons[i].onClick.AddListener(() => OnSpellButtonClicked(index));

            if (i > 0) spellButtons[i].interactable = false;
        }

        if (endTurnButton != null)
            endTurnButton.onClick.AddListener(OnEndTurnClicked);

        // Câblage du bouton Quitter dans RightControls_Panel
        if (endTurnButton != null)
        {
            Transform rightPanel = endTurnButton.transform.parent;
            if (rightPanel != null)
            {
                Button quitBtn = rightPanel.Find("Quit_Button")?.GetComponent<Button>();
                if (quitBtn != null) quitBtn.onClick.AddListener(QuitCombat);
            }
        }

        RefreshButtonsState();
    }

    void Update()
    {
        if (!IsSpellMode) return;

        if (Input.GetMouseButtonDown(1))
        {
            CancelSpellMode();
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = 0f;
            Vector2Int? clickedCellNullable = combatGrid.WorldToCell(mouseWorld);
            if (clickedCellNullable == null) return;

            Vector2Int clickedCell = clickedCellNullable.Value;

            if (highlightedCells.Contains(clickedCell))
            {
                // Utiliser le monstre ACTIF du combat (zombie ou goblin selon le combat en cours)
                GameObject activeOpp = ActiveOppObject;
                OppVisual opp = activeOpp != null ? activeOpp.GetComponentInChildren<OppVisual>() : null;

                // Déduire 1 PA quelle que soit la cible (monstre ou case vide)
                remainingPA = Mathf.Max(0, remainingPA - 1);

                if (opp != null && opp.currentCell == clickedCell)
                {
                    HeroVisual heroViz = heroObject != null
                        ? heroObject.GetComponentInChildren<HeroVisual>()
                        : FindFirstObjectByType<HeroVisual>();
                    OppAI activeOppAI = activeOpp != null ? activeOpp.GetComponent<OppAI>() : null;

                    int distToOpp = heroViz != null
                        ? Mathf.Abs(heroViz.currentCell.x - opp.currentCell.x)
                          + Mathf.Abs(heroViz.currentCell.y - opp.currentCell.y)
                        : 0;
                    bool isRanged = activeSpellRange > 1 && distToOpp > 1 && rangedProjectilePrefab != null && heroViz != null;
                    if (isRanged)
                    {
                        StartCoroutine(LaunchHeroProjectile(heroViz, opp, activeOppAI, activeSpellDamage));
                    }
                    else
                    {
                        heroViz?.PlayAttack();
                        if (activeOppAI != null)
                            activeOppAI.ReactToAttack(activeSpellDamage);
                        else
                        {
                            opp.PlayHit();
                            opp.TakeDamage(activeSpellDamage);
                        }
                        PlayerStatsManager.Instance?.AddDamageDealt(activeSpellDamage);
                        RefreshHUD();
                    }

                    Debug.Log($"[HUD] Attaque ! PA restants : {remainingPA}");
                }
                else
                {
                    Debug.Log($"[HUD] Sort dans le vide. PA restants : {remainingPA}");
                }

                RefreshHUD();
                CheckAutoEndTurn();
                CancelSpellMode();
            }
            else
            {
                CancelSpellMode();
            }
        }
    }

    private IEnumerator LaunchHeroProjectile(HeroVisual heroViz, OppVisual opp, OppAI oppAI, int dmg)
    {
        heroViz.PlayAttack_Sort();
        yield return new WaitForSeconds(heroProjectileLaunchDelay);

        if (heroViz == null) yield break;
        SoundManager.Instance?.PlayAttackDistance();
        Vector3 spawnPos = heroViz.transform.position;
        GameObject proj = Instantiate(rangedProjectilePrefab, spawnPos, Quaternion.identity);
        RangedProjectile rp = proj.GetComponent<RangedProjectile>();
        rp?.Init(false, () =>
        {
            if (opp != null)
            {
                if (opp.health > dmg)
                    opp.PlayHit();
                opp.TakeDamage(dmg);
            }
            PlayerStatsManager.Instance?.AddDamageDealt(dmg);
            CombatHUDManager.Instance?.RefreshHUD();
        });
    }

    void OnSpellButtonClicked(int index)
    {
        // Bloquer le sort si le héros est en train de marcher
        if (movementSystem != null && movementSystem.IsHeroMoving) return;
        if (remainingPA <= 0) return;
        if (heroVisual == null) return;
        if (combatGrid == null || combatGridView == null) return;

        IsSpellMode = true;
        activeSpellDamage = spellDamages[index] + bonusSpellDamage;
        activeSpellRange  = spellRanges[index];
        highlightedCells = GetCellsInRange(heroVisual.currentCell, spellRanges[index]);
        // Effacer les cases bleues PM avant d'afficher les cases de portée du sort
        combatGridView.ClearHighlights();
        combatGridView.HighlightCells(highlightedCells, combatGridView.spellHighlightColor);
    }

    // ─── NOUVEAU : Logique du Soin (Bouton 2) ───────────────────────────────
    void OnHealButtonClicked()
    {
        if (CombatManager.Instance != null && !CombatManager.PlayerCanAct) return;

        if (heroVisual == null) return;
        int cost = 2;
        if (remainingPA < cost) return;

        remainingPA -= cost;
        int healAmount = Mathf.RoundToInt(heroMaxHealth * 0.25f);
        heroVisual.Heal(healAmount);

        UpdatePAText();
        RefreshButtonsState();
        CheckAutoEndTurn();
        SoundManager.Instance?.buton_Health();
    }

    // ─── NOUVEAU : Logique de Conversion (Bouton 3) ─────────────────────────
    void OnConvertButtonClicked()
    {
        if (CombatManager.Instance != null && !CombatManager.PlayerCanAct) return;
        if (movementSystem == null || movementSystem.RemainingPM < 2) return;

        movementSystem.ConsumePM(2);
        currentPM = movementSystem.RemainingPM;

        AddActionPoints(1);

        if (paParticles != null) paParticles.Play();

        UpdatePMText();

        RefreshButtonsState();

        CheckAutoEndTurn();
        SoundManager.Instance?.button_Convertir();
    }

    // ─── NOUVEAU : Logique de Défense (Bouton 4) ─────────────────────────
    void OnDefenseButtonClicked()
    {
        if (CombatManager.Instance != null && !CombatManager.PlayerCanAct) return;
        if (heroVisual == null) return;

        int cost = 1; // Coût de la défense en PA
        if (remainingPA < cost || heroVisual.isDefending) return;

        remainingPA -= cost;
        heroVisual.SetDefensePosture(true);

        // Lance l'animation de défense
        heroVisual.PlayDefense();

        RefreshHUD();
        RefreshButtonsState();

        // --- NOUVEAU : On passe le tour automatiquement avec un petit délai de 1 seconde ---
        // (Le délai permet de voir l'animation du bouclier avant que le monstre n'attaque)
        StartCoroutine(AutoEndTurnCoroutine());
    }
    List<Vector2Int> GetCellsInRange(Vector2Int center, int range)
    {
        var cells = new List<Vector2Int>();
        for (int x = -range; x <= range; x++)
            for (int y = -range; y <= range; y++)
                if (Mathf.Abs(x) + Mathf.Abs(y) <= range && (x != 0 || y != 0))
                {
                    Vector2Int candidate = center + new Vector2Int(x, y);
                    CombatCell cell = combatGrid.GetCell(candidate);
                    if (cell != null && cell.Type != CellType.Obstacle)
                        cells.Add(candidate);
                }
        return cells;
    }

    void CancelSpellMode()
    {
        IsSpellMode = false;
        highlightedCells.Clear();
        combatGridView?.ClearHighlights();
        // Réafficher les cases bleues de déplacement si le joueur a encore des PM
        movementSystem?.ReshowHighlights();
    }

    public void OnPlayerTurn()
    {
        if (heroVisual == null)
            heroVisual = FindFirstObjectByType<HeroVisual>();

        // --- NOUVEAU : On désactive le bouclier au début du tour ---
        if (heroVisual != null) heroVisual.SetDefensePosture(false);

        int basePA  = heroVisual != null ? heroVisual.actionPoints : 2;
        currentPA   = basePA + bonusPA;   // base + bonus ramassés sur les cases dorées
        remainingPA = currentPA;
        // Appliquer le cheat PA si F2 a été pressé pendant la bannière
        if (cheatPAOverride > 0)
        {
            remainingPA = cheatPAOverride;
            currentPA   = Mathf.Max(currentPA, cheatPAOverride);
            cheatPAOverride = 0;
        }
        int basePM = heroVisual != null ? heroVisual.movePoints : 3;
        currentPM  = basePM + (movementSystem != null ? movementSystem.BonusPM : 0);
        isHeroTurn = true;
        isAutoEndingTurn = false;
        UpdatePAText();
        UpdatePMText();
        RefreshButtonsState();
    }

    public void OnEnemyTurn()
    {
        isHeroTurn = false;
        CancelSpellMode();
        RefreshButtonsState();
    }

    void OnEndTurnClicked()
    {
        if (!isHeroTurn) return;
        CancelSpellMode();
        CombatManager.Instance?.EndPlayerTurn();
    }

    public void OnPlayerMoved(int pmCost)
    {
        currentPM = movementSystem != null ? movementSystem.RemainingPM : Mathf.Max(0, currentPM - pmCost);
        UpdatePMText();
        CheckAutoEndTurn();
        RefreshButtonsState();
    }

    public void CheckAutoEndTurn()
    {
        if (!isHeroTurn || isAutoEndingTurn) return;
        bool pmEpuise = movementSystem == null || movementSystem.RemainingPM <= 0;
        bool paEpuise = remainingPA <= 0;
        if (pmEpuise && paEpuise) StartCoroutine(AutoEndTurnCoroutine());
    }

    private IEnumerator AutoEndTurnCoroutine()
    {
        isAutoEndingTurn = true;
        yield return new WaitForSeconds(1f);
        if (isHeroTurn) OnEndTurnClicked();
    }

    public void UpdateHeroHealthBar()
    {
        if (heroVisual == null)
            heroVisual = heroObject != null ? heroObject.GetComponentInChildren<HeroVisual>()
                                            : FindFirstObjectByType<HeroVisual>();
        if (heroVisual != null && heroMaxHealth == 0)
            heroMaxHealth = heroVisual.maxHealth;
        if (heroVisual != null && heroHealthSlider != null && heroMaxHealth > 0)
            heroHealthSlider.value = (float)heroVisual.health / heroMaxHealth;
    }

    public void UpdateOppHealthBar()
    {
        // Toujours lire la vie du monstre actif
        GameObject activeOpp = ActiveOppObject;
        OppVisual activeOppVisual = activeOpp != null ? activeOpp.GetComponentInChildren<OppVisual>() : oppVisual;
        if (activeOppVisual != null && oppHealthSlider != null && activeOppVisual.maxHealth > 0)
            oppHealthSlider.value = (float)activeOppVisual.health / activeOppVisual.maxHealth;
        if (activeOppVisual != null && oppHealthText != null)
            oppHealthText.text = $"Vie : {activeOppVisual.health}";
    }

    public void UpdateHealthBars()
    {
        UpdateHeroHealthBar();
        UpdateOppHealthBar();
    }

    void UpdatePAText() { if (heroPAText != null) heroPAText.text = "PA : " + remainingPA; }
    void UpdatePMText() { if (heroPMText != null) heroPMText.text = "PM : " + currentPM; }

    public void ForceRefreshHUD()
    {
        if (heroVisual == null)
            heroVisual = FindFirstObjectByType<HeroVisual>();
        if (heroVisual != null)
        {
            remainingPA = heroVisual.actionPoints + bonusPA;
            currentPM   = heroVisual.movePoints + (movementSystem != null ? movementSystem.BonusPM : 0);
        }
        isHeroTurn = false;
        isAutoEndingTurn = false;
        UpdatePAText();
        UpdatePMText();
        UpdateHealthBars();
        RefreshButtonsState();
    }

    // ─── NOUVEAU : Gestion de l'état des boutons ────────────────────────────
    public void RefreshButtonsState()
    {
        if (!isHeroTurn)
        {
            foreach (Button btn in spellButtons)
                if (btn != null) btn.interactable = false;

            if (endTurnButton != null) endTurnButton.interactable = false;
            return;
        }

        if (endTurnButton != null) endTurnButton.interactable = true;

        if (spellButtons.Length > 0 && spellButtons[0] != null)
            spellButtons[0].interactable = (remainingPA >= 1);

        if (spellButtons.Length > 1 && spellButtons[1] != null)
        {
            if (heroVisual != null)
                spellButtons[1].interactable = (remainingPA >= 2 && heroVisual.health < heroMaxHealth);
            else
                spellButtons[1].interactable = false;
        }

        // Bouton 3 (Index 2) : Conversion PM -> PA
        if (spellButtons.Length > 2 && spellButtons[2] != null)
        {
            int pmDispo = movementSystem != null ? movementSystem.RemainingPM : currentPM;
            spellButtons[2].interactable = (pmDispo >= 3);
        }
        // NOUVEAU - Bouton 4 (Index 3) : Défense
        if (spellButtons.Length > 3 && spellButtons[3] != null)
        {
            // Le bouton est cliquable seulement si on a assez de PA 
            // et qu'on n'est pas déjà en train de se défendre
            spellButtons[3].interactable = (remainingPA >= 1 && heroVisual != null && !heroVisual.isDefending);
        }

        if (spellButtons.Length > 4 && spellButtons[4] != null) spellButtons[4].interactable = false;

    }

    public void AddActionPoints(int value)
    {
        bonusPA    += value;                              // mémorisé pour tous les tours suivants
        remainingPA = Mathf.Max(0, remainingPA + value);
        currentPA   = Mathf.Max(0, currentPA   + value);
        RefreshHUD();
        Debug.Log($"[HUD] ✦ Bonus PA +{value}. Bonus total : {bonusPA}. PA restants : {remainingPA}");
    }

    public void CheatSetPA(int target)
    {
        // Override seulement si la bannière est encore affichée (OnPlayerTurn va écraser sinon)
        if (!CombatManager.PlayerCanAct) cheatPAOverride = target;
        remainingPA = target;
        currentPA   = Mathf.Max(currentPA, target);
        RefreshHUD();
        Debug.Log($"[HUD] ✦ Cheat PA → {target}. PA restants : {remainingPA}");
    }

    public void AddBonusDamage(int value) { bonusSpellDamage += value; }

    public void QuitCombat() { GridCombatManager.Instance?.ExitCombat(); }

    // Appelé par GridCombatManager au début (ou redémarrage) du combat
    // pour remettre à zéro les bonus accumulés sur les cases.
    public void ResetCombatBonuses()
    {
        bonusSpellDamage = 0;
        bonusPA          = 0;
        Debug.Log("[HUD] Bonus de combat réinitialisés.");
    }

    public void ShowPlayerTurn() => ShowBanner("C'est ton tour !", playerBgColor, playerTextColor);
    public void ShowEnemyTurn() => ShowBanner("Tour du monstre !", enemyBgColor, enemyTextColor);

    public void HideBannerImmediate()
    {
        bannerRunner?.StopAllCoroutines();
        StopAllCoroutines();
        if (bannerBg != null) bannerBg.gameObject.SetActive(false);
        IsBannerShowing = false;
    }

    void CreateBanner()
    {
        if (bannerBg != null) return;

        // Canvas dédié, indépendant du combatHUD — jamais désactivé entre les combats.
        GameObject canvasGo = new GameObject("TurnBannerCanvas");
        DontDestroyOnLoad(canvasGo);
        Canvas c = canvasGo.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 999;
        canvasGo.AddComponent<CanvasScaler>();
        canvasGo.AddComponent<GraphicRaycaster>();
        bannerRunner = canvasGo.AddComponent<BannerRunner>();

        GameObject bgObj = new GameObject("TurnBanner");
        bgObj.transform.SetParent(canvasGo.transform, false);
        bannerBg = bgObj.AddComponent<Image>();
        bannerBg.color = playerBgColor;

        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0.5f, 1f);
        bgRt.anchorMax = new Vector2(0.5f, 1f);
        bgRt.pivot = new Vector2(0.5f, 1f);
        bgRt.anchoredPosition = new Vector2(0f, -40f);
        bgRt.sizeDelta = new Vector2(520f, 70f);

        GameObject textObj = new GameObject("TurnText");
        textObj.transform.SetParent(bgObj.transform, false);
        bannerText = textObj.AddComponent<TextMeshProUGUI>();
        bannerText.fontSize = 38;
        bannerText.fontStyle = FontStyles.Bold;
        bannerText.alignment = TextAlignmentOptions.Center;
        bannerText.color = playerTextColor;

        RectTransform textRt = textObj.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(12f, 6f);
        textRt.offsetMax = new Vector2(-12f, -6f);

        bgObj.SetActive(false);
    }

    void ShowBanner(string message, Color bgColor, Color textColor)
    {
        if (bannerBg == null) CreateBanner();
        bannerRunner.StopAllCoroutines();
        bannerRunner.StartCoroutine(BannerRoutine(message, bgColor, textColor));
    }

    IEnumerator BannerRoutine(string message, Color bgColor, Color textColor)
    {
        IsBannerShowing = true;
        bannerText.text = message;
        bannerBg.gameObject.SetActive(true);

        yield return Fade(0f, 1f, 0.2f, bgColor, textColor);
        yield return new WaitForSecondsRealtime(1.4f);
        yield return Fade(1f, 0f, 0.4f, bgColor, textColor);

        bannerBg.gameObject.SetActive(false);
        IsBannerShowing = false;
    }

    IEnumerator Fade(float from, float to, float duration, Color bgColor, Color txtColor)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float a = Mathf.Lerp(from, to, elapsed / duration);
            bannerBg.color = new Color(bgColor.r, bgColor.g, bgColor.b, bgColor.a * a);
            bannerText.color = new Color(txtColor.r, txtColor.g, txtColor.b, txtColor.a * a);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        bannerBg.color = new Color(bgColor.r, bgColor.g, bgColor.b, bgColor.a * to);
        bannerText.color = new Color(txtColor.r, txtColor.g, txtColor.b, txtColor.a * to);
    }

    public void RefreshHUD()
    {
        // Fallback : si heroObject n'est pas assigné dans l'Inspector (héros arrivé
        // par DontDestroyOnLoad sur la map snow par ex.), on utilise le cache heroVisual.
        HeroVisual hero = heroObject != null
            ? heroObject.GetComponentInChildren<HeroVisual>()
            : heroVisual;
        if (hero == null) hero = FindFirstObjectByType<HeroVisual>();

        if (hero != null)
        {
            if (heroMaxHealth == 0) heroMaxHealth = hero.maxHealth;
            if (heroHealthSlider != null)
                heroHealthSlider.value = hero.maxHealth > 0
                    ? (float)hero.health / hero.maxHealth
                    : 0f;

            if (heroHealthText != null)
                heroHealthText.text = $"Vie : {hero.health}";

            if (heroPAText != null)
                heroPAText.text = $"PA : {remainingPA}";

            if (heroPMText != null)
                heroPMText.text = $"PM : {(movementSystem != null ? movementSystem.RemainingPM : hero.movePoints)}";
        }

        // ── OPP (droite) — toujours utiliser le monstre actif ──
        GameObject activeOpp = ActiveOppObject;
        OppVisual opp = activeOpp != null ? activeOpp.GetComponentInChildren<OppVisual>() : null;
        if (opp != null)
        {
            int maxHp = opp.maxHealth > 0 ? opp.maxHealth : oppMaxHealth;
            if (oppHealthSlider != null && maxHp > 0)
                oppHealthSlider.value = (float)opp.health / maxHp;
            if (oppHealthText != null)
                oppHealthText.text = $"Vie : {opp.health}";
        }
    }
}

// MonoBehaviour dédié sur le canvas de la bannière (DontDestroyOnLoad).
// Les coroutines tournent ici — indépendant du cycle de vie du combatHUD.
public class BannerRunner : MonoBehaviour { }
