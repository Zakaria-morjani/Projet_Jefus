using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CombatHUDManager : MonoBehaviour
{
    public static CombatHUDManager Instance;

    [Header("Boutons sorts (Button1 a Button5)")]
    [SerializeField] private Button[] spellButtons;

    [Header("Bouton fin de tour")]
    [SerializeField] private Button endTurnButton;

    [Header("References combat")]
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private CombatGridView combatGridView;
    [SerializeField] private GameObject oppObject;
    [SerializeField] private GameObject heroObject; // Ajouté pour éviter les FindObjectOfType
    [SerializeField] private GridCombatManager gridCombatManager; // Pour pouvoir quitter proprement

    [Header("UI Textes - Stats")]
    [SerializeField] private TMPro.TextMeshProUGUI heroPAText;
    [SerializeField] private TMPro.TextMeshProUGUI heroPMText;
    [SerializeField] private TMPro.TextMeshProUGUI oppHealthText;
    [SerializeField] private Slider heroHealthSlider;
    [SerializeField] private Slider oppHealthSlider;

    private int[] spellRanges = { 2, 3, 1, 4, 2 };
    private int[] spellDamages = { 10, 8, 15, 6, 12 };

    public static bool IsSpellMode { get; private set; }
    private List<Vector2Int> highlightedCells = new List<Vector2Int>();
    private int activeSpellDamage = 0;
    private int oppMaxHealth = 0;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // 1. Branchement du bouton du premier sort
        if (spellButtons.Length > 0 && spellButtons[0] != null)
        {
            spellButtons[0].onClick.AddListener(() => OnSpellButtonClicked(0));
        }

        // Désactiver les autres boutons pour l'instant
        for (int i = 1; i < spellButtons.Length; i++)
        {
            if (spellButtons[i] != null) spellButtons[i].interactable = false;
        }

        // 2. Branchement "Passer le tour"
        if (endTurnButton != null)
            endTurnButton.onClick.AddListener(OnEndTurnClicked);

        // 3. Initialisation de la vie max du monstre
        if (oppObject != null)
        {
            OppVisual opp = oppObject.GetComponentInChildren<OppVisual>();
            if (opp != null) oppMaxHealth = opp.health;
        }

        // 4. Initialisation du bouton quitter (X)
        Transform rightPanel = transform.Find("RightControls_Panel");
        if (rightPanel != null)
        {
            Button quitBtn = rightPanel.Find("Quit_Button")?.GetComponent<Button>();
            if (quitBtn != null) quitBtn.onClick.AddListener(QuitCombat);
        }

        SetButtonsInteractable(true); // On l'active pour tester
        UpdateHealthBar();
    }

    void Update()
    {
        if (!IsSpellMode) return;

        // Clic droit : Annuler le mode attaque (Ancien Input System)
        if (Input.GetMouseButtonDown(1))
        {
            CancelSpellMode();
            return;
        }

        // Clic gauche : Tenter une attaque (Ancien Input System)
        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = 0f; // Important en 2D !
            Vector2Int? clickedCellNullable = combatGrid.WorldToCell(mouseWorld);

            if (clickedCellNullable != null)
            {
                Vector2Int clickedCell = clickedCellNullable.Value;

                if (highlightedCells.Contains(clickedCell))
                {
                    OppVisual opp = oppObject != null ? oppObject.GetComponentInChildren<OppVisual>() : null;

                    // Si on clique sur la case où se trouve l'ennemi
                    if (opp != null && opp.currentCell == clickedCell)
                    {
                        opp.TakeDamage(activeSpellDamage);
                        opp.PlayHit();
                        UpdateHealthBar();
                        Debug.Log("Cible touchée !");
                    }
                    else
                    {

                        Debug.Log("Attaque lancée dans le vide.");
                    }

                    CancelSpellMode();
                }
                else
                {
                    // Clic hors portée -> Annuler
                    CancelSpellMode();
                }
            }
        }
    }

    void OnSpellButtonClicked(int index)
    {
        HeroVisual hero = heroObject.GetComponentInChildren<HeroVisual>();
        if (hero == null) return;

        IsSpellMode = true;
        activeSpellDamage = spellDamages[index];

        // Calcul et affichage de la zone rouge
        highlightedCells = GetCellsInRange(hero.currentCell, spellRanges[index]);
        combatGridView.HighlightCells(highlightedCells, combatGridView.spellHighlightColor);
    }

    void OnEndTurnClicked()
    {
        CancelSpellMode();
        Debug.Log("Fin du tour cliquée");
        // Plus tard, on appellera la logique pour passer au tour de l'ennemi
    }

    List<Vector2Int> GetCellsInRange(Vector2Int center, int range)
    {
        List<Vector2Int> cells = new List<Vector2Int>();
        for (int x = -range; x <= range; x++)
        {
            for (int y = -range; y <= range; y++)
            {
                // Distance en losange (Manhattan)
                if (Mathf.Abs(x) + Mathf.Abs(y) <= range)
                {
                    Vector2Int candidate = center + new Vector2Int(x, y);
                    CombatCell cell = combatGrid.GetCell(candidate);

                    // On peut attaquer sur la case du monstre, mais on exclut sa propre case (x=0 et y=0)
                    if (cell != null && cell.Type != CellType.Obstacle && !(x == 0 && y == 0))
                    {
                        cells.Add(candidate);
                    }
                }
            }
        }
        return cells;
    }

    void CancelSpellMode()
    {
        IsSpellMode = false;
        highlightedCells.Clear();
        // On demande à la vue de remettre les couleurs normales
        combatGridView.ClearHighlights();
    }

    public void UpdateHealthBar()
    {
        // On récupère le héros via la référence assignée, c'est plus performant
        if (heroObject != null)
        {
            HeroVisual hero = heroObject.GetComponentInChildren<HeroVisual>();
            // Assure-toi que maxHealth existe dans ton script HeroVisual
            // Si non, on l'ajoute ou on le simule ici
            if (hero != null && heroHealthSlider != null)
                heroHealthSlider.value = (float)hero.health / 100f; // J'ai mis 100 en dur si maxHealth n'existe pas encore

            if (heroPAText != null) heroPAText.text = $"PA : {hero.actionPoints}";
            if (heroPMText != null) heroPMText.text = $"PM : {hero.movePoints}";
        }

        // --- MISE À JOUR MONSTRE (Droite) ---
        OppVisual opp = oppObject != null ? oppObject.GetComponentInChildren<OppVisual>() : null;
        if (opp != null && oppHealthSlider != null && oppMaxHealth > 0)
        {
            oppHealthSlider.value = (float)opp.health / oppMaxHealth;
            if (oppHealthText != null) oppHealthText.text = $"Vie : {opp.health}";
        }
    }

    public void SetButtonsInteractable(bool interactable)
    {
        // On active/désactive seulement le bouton 1 pour l'instant
        if (spellButtons.Length > 0 && spellButtons[0] != null)
            spellButtons[0].interactable = interactable;

        if (endTurnButton != null)
            endTurnButton.interactable = interactable;
    }

    public void QuitCombat()
    {
        // On utilise la logique existante pour quitter !
        if (gridCombatManager != null)
        {
            gridCombatManager.ExitCombat();
        }
    }
}