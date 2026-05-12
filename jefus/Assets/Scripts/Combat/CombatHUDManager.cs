using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Responsabilités :
//   1. HUD combat (PA, PM, barres de vie, boutons sorts / fin de tour)
//   2. Mode sort : surlignage des cases, détection du clic, application des dégâts via OppAI
//   3. Bannière de tour
//   4. Passage automatique de tour quand PA = 0 ou PM = 0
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

    [Header("UI Textes - Stats")]
    [SerializeField] private TextMeshProUGUI heroPAText;
    [SerializeField] private TextMeshProUGUI heroPMText;
    [SerializeField] private TextMeshProUGUI heroHealthText;   // nombre de PV héros (ex : "Vie : 25")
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

    // Bonus dégâts de sort accumulés depuis le début du combat (cases bonus dorées).
    // Remis à zéro quand le combat commence ou recommence.
    private int bonusSpellDamage = 0;

    // Bonus PA accumulés via les cases dorées — persisté d'un tour à l'autre.
    // Remis à zéro seulement quand le combat commence ou recommence.
    private int bonusPA = 0;

    // ─── Bannière ────────────────────────────────────────────────────────────
    private static readonly Color playerBgColor  = new Color(0.10f, 0.35f, 0.10f, 0.85f);
    private static readonly Color playerTextColor = new Color(0.60f, 1.00f, 0.60f, 1f);
    private static readonly Color enemyBgColor   = new Color(0.40f, 0.05f, 0.05f, 0.85f);
    private static readonly Color enemyTextColor  = new Color(1.00f, 0.40f, 0.40f, 1f);

    private Image bannerBg;
    private TextMeshProUGUI bannerText;
    public static bool IsBannerShowing { get; private set; }

    // ─────────────────────────────────────────────────────────────────────────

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
        rangedProjectilePrefab = Resources.Load<GameObject>("AttackDistanceEffect");
        if(rangedProjectilePrefab == null)
        {
            throw new Exception("CombatHUDManager : Incapable de retrouver AttackDistanceEffect");
        }
       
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

        for (int i = 0; i < spellButtons.Length; i++)
        {
            int index = i;
            if (spellButtons[i] != null) { spellButtons[i] = null; }
            {
                spellButtons[i].onClick.AddListener(() => OnSpellButtonClicked(index));
                if (i > 0) spellButtons[i].interactable = false;
            }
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

        SetButtonsInteractable(false);
    }

    // ─── Sorts ───────────────────────────────────────────────────────────────
    void Update()
    {
        if (!IsSpellMode) return;

        // Clic droit : annuler
        if (Input.GetMouseButtonDown(1))
        {
            CancelSpellMode();
            return;
        }

        // Clic gauche : tenter une attaque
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

                    bool isRanged = activeSpellRange > 1 && rangedProjectilePrefab != null && heroViz != null;
                    if (isRanged)
                    {
                        StartCoroutine(LaunchHeroProjectile(heroViz, opp, activeOppAI, activeSpellDamage));
                    }
                    else
                    {
                        if (activeOppAI != null)
                            activeOppAI.ReactToAttack(activeSpellDamage);
                        else
                        {
                            opp.PlayHit();
                            opp.TakeDamage(activeSpellDamage);
                        }
                        PlayerStatsManager.Instance?.AddDamageDealt(activeSpellDamage);
                        UpdateHealthBar();
                    }

                    CheckAutoEndTurn();
                    Debug.Log($"[HUD] Attaque ! PA restants : {remainingPA}");
                }
                else
                {
                    Debug.Log($"[HUD] Sort dans le vide. PA restants : {remainingPA}");
                }

                UpdateHealthBar();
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
            CombatHUDManager.Instance?.UpdateHealthBar();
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
        if (activeSpellRange == 1)
            heroVisual.PlayAttack();
        highlightedCells = GetCellsInRange(heroVisual.currentCell, spellRanges[index]);
        // Effacer les cases bleues PM avant d'afficher les cases de portée du sort
        combatGridView.ClearHighlights();
        combatGridView.HighlightCells(highlightedCells, combatGridView.spellHighlightColor);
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

    // ─── Gestion des tours ───────────────────────────────────────────────────

    // Appelé par CombatManager au début du tour joueur.
    public void OnPlayerTurn()
    {
        if (heroVisual == null)
            heroVisual = FindFirstObjectByType<HeroVisual>();
        int basePA  = heroVisual != null ? heroVisual.actionPoints : 2;
        currentPA   = basePA + bonusPA;   // base + bonus ramassés sur les cases dorées
        remainingPA = currentPA;
        int basePM = heroVisual != null ? heroVisual.movePoints : 3;
        currentPM  = basePM + (movementSystem != null ? movementSystem.BonusPM : 0);
        isHeroTurn = true;
        isAutoEndingTurn = false;
        UpdatePAText();
        UpdatePMText();
        SetButtonsInteractable(true);
    }

    // Appelé par CombatManager au début du tour ennemi.
    public void OnEnemyTurn()
    {
        isHeroTurn = false;
        CancelSpellMode();
        SetButtonsInteractable(false);
    }

    void OnEndTurnClicked()
    {
        if (!isHeroTurn) return;
        CancelSpellMode();
        CombatManager.Instance?.EndPlayerTurn();
    }

    // Appelé par MovementSystem après chaque déplacement (pmCost = cases parcourues).
    public void OnPlayerMoved(int pmCost)
    {
        currentPM = movementSystem != null ? movementSystem.RemainingPM : Mathf.Max(0, currentPM - pmCost);
        UpdatePMText();
        CheckAutoEndTurn();
    }

    // ─── Passage automatique de tour ─────────────────────────────────────────

    // Déclenche un passage automatique seulement si PA = 0 ET PM = 0.
    // (Si PM = 0 mais PA > 0, le joueur peut encore lancer des sorts.)
    public void CheckAutoEndTurn()
    {
        if (!isHeroTurn || isAutoEndingTurn) return;

        bool pmEpuise = movementSystem == null || movementSystem.RemainingPM <= 0;
        bool paEpuise = remainingPA <= 0;

        if (pmEpuise && paEpuise) // AND : les DEUX doivent être épuisés
            StartCoroutine(AutoEndTurnCoroutine());
    }

    private IEnumerator AutoEndTurnCoroutine()
    {
        isAutoEndingTurn = true;
        string raison = remainingPA <= 0 ? "PA épuisés" : "PM épuisés";
        yield return new WaitForSeconds(1f);
        if (isHeroTurn)
            OnEndTurnClicked();
    }

    // ─── Barres de vie ───────────────────────────────────────────────────────

    public void UpdateHeroHealthBar()
    {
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
    void UpdatePMText()
    {
        if (heroPMText == null) return;
        heroPMText.text = "PM : " + currentPM;
    }

    /// <summary>
    /// Remet à jour immédiatement tous les indicateurs du HUD (PA, PM, vies).
    /// À appeler dès qu'une partie commence ou redémarre, peu importe le tour en cours.
    /// </summary>
    public void ForceRefreshHUD()
    {
        if (heroVisual == null)
            heroVisual = FindFirstObjectByType<HeroVisual>();
        if (heroVisual != null)
        {
            remainingPA = heroVisual.actionPoints + bonusPA;
            currentPM   = heroVisual.movePoints + (movementSystem != null ? movementSystem.BonusPM : 0);
        }
        isHeroTurn       = false;
        isAutoEndingTurn = false;
        UpdatePAText();
        UpdatePMText();
        UpdateHealthBars();
        SetButtonsInteractable(false); // les boutons seront activés par OnPlayerTurn
    }

    public void SetButtonsInteractable(bool interactable)
    {
        for (int i = 0; i < spellButtons.Length; i++)
        {
            if (spellButtons[i] == null) continue;
            spellButtons[i].interactable = interactable && i == 0;
        }
        if (endTurnButton != null)
            endTurnButton.interactable = interactable;
    }

    // ─── Bonus ramassés sur les cases dorées ────────────────────────────────

    // Appelé par MovementSystem quand le héros marche sur une case bonus PA.
    public void AddActionPoints(int value)
    {
        bonusPA    += value;                              // mémorisé pour tous les tours suivants
        remainingPA = Mathf.Max(0, remainingPA + value);
        currentPA   = Mathf.Max(0, currentPA   + value);
        UpdateHealthBar();
        Debug.Log($"[HUD] ✦ Bonus PA +{value}. Bonus total : {bonusPA}. PA restants : {remainingPA}");
    }

    // Appelé par MovementSystem quand le héros marche sur une case bonus dégâts.
    // Le bonus s'applique à tous les sorts lancés ce combat.
    public void AddBonusDamage(int value)
    {
        bonusSpellDamage += value;
        Debug.Log($"[HUD] ✦ Bonus dégâts de sort +{value} → bonus total : {bonusSpellDamage}");
    }

    // Appelé par GridCombatManager au début (ou redémarrage) du combat
    // pour remettre à zéro les bonus accumulés sur les cases.
    public void ResetCombatBonuses()
    {
        bonusSpellDamage = 0;
        bonusPA          = 0;
        Debug.Log("[HUD] Bonus de combat réinitialisés.");
    }

    public void QuitCombat()
    {
        GridCombatManager.Instance?.ExitCombat();
    }

    // ─── Bannière de tour ────────────────────────────────────────────────────

    public void ShowPlayerTurn() => ShowBanner("C'est ton tour !",  playerBgColor, playerTextColor);
    public void ShowEnemyTurn()  => ShowBanner("Tour du monstre !", enemyBgColor,  enemyTextColor);

    // Masque immédiatement la bannière (sans attendre la fin du fondu).
    // Appelé par GridCombatManager quand le combat se termine,
    // pour éviter qu'une bannière "Tour du monstre" reste à l'écran.
    public void HideBannerImmediate()
    {
        StopAllCoroutines();
        if (bannerBg != null) bannerBg.gameObject.SetActive(false);
        IsBannerShowing = false;
    }

    void CreateBanner()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        Transform parent = canvas != null ? canvas.transform : transform;

        GameObject bgObj = new GameObject("TurnBanner");
        bgObj.transform.SetParent(parent, false);
        bannerBg = bgObj.AddComponent<Image>();
        bannerBg.color = playerBgColor;

        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin        = new Vector2(0.5f, 1f);
        bgRt.anchorMax        = new Vector2(0.5f, 1f);
        bgRt.pivot            = new Vector2(0.5f, 1f);
        bgRt.anchoredPosition = new Vector2(0f, -40f);
        bgRt.sizeDelta        = new Vector2(520f, 70f);

        GameObject textObj = new GameObject("TurnText");
        textObj.transform.SetParent(bgObj.transform, false);
        bannerText = textObj.AddComponent<TextMeshProUGUI>();
        bannerText.fontSize  = 38;
        bannerText.fontStyle = FontStyles.Bold;
        bannerText.alignment = TextAlignmentOptions.Center;
        bannerText.color     = playerTextColor;

        RectTransform textRt = textObj.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(12f, 6f);
        textRt.offsetMax = new Vector2(-12f, -6f);

        bgObj.SetActive(false);
    }

    void ShowBanner(string message, Color bgColor, Color textColor)
    {
        StopAllCoroutines();
        StartCoroutine(BannerRoutine(message, bgColor, textColor));
    }

    IEnumerator BannerRoutine(string message, Color bgColor, Color textColor)
    {
        IsBannerShowing = true;
        bannerText.text = message;
        bannerBg.gameObject.SetActive(true);

        yield return Fade(0f, 1f, 0.2f, bgColor, textColor);
        yield return new WaitForSeconds(1.4f);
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
            bannerBg.color   = new Color(bgColor.r,  bgColor.g,  bgColor.b,  bgColor.a  * a);
            bannerText.color = new Color(txtColor.r, txtColor.g, txtColor.b, txtColor.a * a);
            elapsed += Time.deltaTime;
            yield return null;
        }
        bannerBg.color   = new Color(bgColor.r,  bgColor.g,  bgColor.b,  bgColor.a  * to);
        bannerText.color = new Color(txtColor.r, txtColor.g, txtColor.b, txtColor.a * to);
    }

    public void StartHeroTurn()
    {
        isAutoEndingTurn = false;

        // Reset PA pour le nouveau tour (base + bonus persistants)
        HeroVisual hero = heroObject != null ? heroObject.GetComponentInChildren<HeroVisual>() : null;
        if (hero != null) remainingPA = hero.actionPoints + bonusPA;

        SetButtonsInteractable(true);
        isHeroTurn = true;

        // Relancer la phase mouvement (remet les PM a leur valeur de base)
        if (hero != null && movementSystem != null)
            movementSystem.StartMovementPhase(hero);

        UpdateHealthBar();
        Debug.Log("[HUD] Tour du heros commence !");
    }

    public void UpdateHealthBar()
    {
        // ── HEROS (gauche) ──
        if (heroObject != null)
        {
            HeroVisual hero = heroObject.GetComponentInChildren<HeroVisual>();
            if (hero != null)
            {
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
