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
//   3. Bannière de tour (absorbée depuis l'ancien UIManager)
public class CombatHUDManager : MonoBehaviour
{
    public static CombatHUDManager Instance { get; private set; }

    [Header("Boutons sorts")]
    [SerializeField] private Button[] spellButtons;
    [SerializeField] private Button endTurnButton;

    [Header("Références combat")]
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private CombatGridView combatGridView;
    [SerializeField] private GameObject oppObject;

    [Header("Barres de vie")]
    [SerializeField] private Slider heroHealthSlider;
    [SerializeField] private Slider oppHealthSlider;

    [Header("Textes PA et PM")]
    [SerializeField] private TextMeshProUGUI paText;
    [SerializeField] private TextMeshProUGUI pmText;

    private HeroVisual heroVisual;
    private OppVisual oppVisual;
    private OppAI oppAI;

    private readonly int[] spellRanges  = { 2, 3, 1, 4, 2 };
    private readonly int[] spellDamages = { 10, 8, 15, 6, 12 };

    public static bool IsSpellMode { get; private set; }
    private List<Vector2Int> highlightedCells = new List<Vector2Int>();
    private int activeSpellDamage;

    private int heroMaxHealth;
    private int oppMaxHealth;

    private int currentPA;
    private int currentPM;

    // ─── Bannière ────────────────────────────────────────────────────────────
    private static readonly Color playerBgColor   = new Color(0.10f, 0.35f, 0.10f, 0.85f);
    private static readonly Color playerTextColor  = new Color(0.60f, 1.00f, 0.60f, 1f);
    private static readonly Color enemyBgColor    = new Color(0.40f, 0.05f, 0.05f, 0.85f);
    private static readonly Color enemyTextColor   = new Color(1.00f, 0.40f, 0.40f, 1f);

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
        heroVisual = FindFirstObjectByType<HeroVisual>();
        oppVisual  = oppObject != null ? oppObject.GetComponent<OppVisual>()
                                       : FindFirstObjectByType<OppVisual>();
        oppAI      = oppObject != null ? oppObject.GetComponent<OppAI>()
                                       : FindFirstObjectByType<OppAI>();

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
            if (spellButtons[i] != null)
                spellButtons[i].onClick.AddListener(() => OnSpellButtonClicked(index));
        }

        if (endTurnButton != null)
            endTurnButton.onClick.AddListener(OnEndTurnClicked);

        SetButtonsInteractable(false);
    }

    void Update()
    {
        if (!IsSpellMode) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;
        if (EventSystem.current.IsPointerOverGameObject()) return;

        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2Int? clickedCell = combatGrid.WorldToCell(mouseWorld);
        if (clickedCell == null) return;

        if (highlightedCells.Contains(clickedCell.Value))
        {
            if (oppVisual != null && oppVisual.currentCell == clickedCell.Value)
            {
                if (oppAI != null)
                    oppAI.ReactToAttack(activeSpellDamage);
                else
                {
                    oppVisual.TakeDamage(activeSpellDamage);
                    UpdateOppHealthBar();
                    if (oppVisual.health > 0)
                        oppVisual.PlayHit();
                    else
                        GridCombatManager.Instance?.TriggerVictory();
                }
                currentPA = Mathf.Max(0, currentPA - 1);
                UpdatePAText();
            }
            CancelSpellMode();
        }
        else
        {
            CancelSpellMode();
        }
    }

    // ─── Sorts ───────────────────────────────────────────────────────────────

    void OnSpellButtonClicked(int index)
    {
        if (currentPA <= 0) return;
        if (heroVisual == null) return;

        IsSpellMode = true;
        activeSpellDamage = spellDamages[index];
        heroVisual.PlayAttack_Sort();
        if (combatGrid == null || combatGridView == null) return;
        highlightedCells = GetCellsInRange(heroVisual.currentCell, spellRanges[index]);
        combatGridView.HighlightCells(highlightedCells, combatGridView.spellHighlightColor);
    }

    void OnEndTurnClicked()
    {
        CancelSpellMode();
        CombatManager.Instance?.EndPlayerTurn();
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
    }

    // ─── Gestion des tours ───────────────────────────────────────────────────

    public void OnPlayerTurn()
    {
        currentPA = heroVisual != null ? heroVisual.actionPoints : 2;
        currentPM = heroVisual != null ? heroVisual.movePoints   : 3;
        UpdatePAText();
        UpdatePMText();
        SetButtonsInteractable(true);
    }

    public void OnEnemyTurn()
    {
        CancelSpellMode();
        SetButtonsInteractable(false);
    }

    // Appelé par MovementSystem après chaque déplacement (pmCost = cases parcourues).
    public void OnPlayerMoved(int pmCost)
    {
        currentPM = Mathf.Max(0, currentPM - pmCost);
        UpdatePMText();
    }

    public void SetButtonsInteractable(bool interactable)
    {
        foreach (Button b in spellButtons)
            if (b != null) b.interactable = interactable;
        if (endTurnButton != null)
            endTurnButton.interactable = interactable;
    }

    // ─── Barres de vie ───────────────────────────────────────────────────────

    public void UpdateHeroHealthBar()
    {
        if (heroVisual != null && heroHealthSlider != null && heroMaxHealth > 0)
            heroHealthSlider.value = (float)heroVisual.health / heroMaxHealth;
    }

    public void UpdateOppHealthBar()
    {
        if (oppVisual != null && oppHealthSlider != null && oppMaxHealth > 0)
            oppHealthSlider.value = (float)oppVisual.health / oppMaxHealth;
    }

    public void UpdateHealthBars()
    {
        UpdateHeroHealthBar();
        UpdateOppHealthBar();
    }

    void UpdatePAText() { if (paText != null) paText.text = "PA : " + currentPA; }
    void UpdatePMText() { if (pmText != null) pmText.text = "PM : " + currentPM; }

    // ─── Bannière de tour ────────────────────────────────────────────────────

    public void ShowPlayerTurn() => ShowBanner("C'est ton tour !",   playerBgColor, playerTextColor);
    public void ShowEnemyTurn()  => ShowBanner("Tour du monstre !",  enemyBgColor,  enemyTextColor);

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
}
