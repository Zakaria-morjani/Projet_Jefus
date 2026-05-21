using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(SpellTargetingSystem))]
[RequireComponent(typeof(CombatButtonController))]
[RequireComponent(typeof(TurnBannerController))]
public class CombatHUDManager : MonoBehaviour
{
    public static CombatHUDManager Instance { get; private set; }

    [Header("Références")]
    [SerializeField] private GameObject heroObject;
    [SerializeField] private MovementSystem movementSystem;
    [SerializeField] private ParticleSystem paParticles;

    [Header("UI Stats")]
    [SerializeField] private TextMeshProUGUI heroPAText;
    [SerializeField] private TextMeshProUGUI heroPMText;
    [SerializeField] private TextMeshProUGUI heroHealthText;
    [SerializeField] private TextMeshProUGUI oppHealthText;
    [SerializeField] private Slider heroHealthSlider;
    [SerializeField] private Slider oppHealthSlider;

    private SpellTargetingSystem spellSystem;
    private CombatButtonController buttonController;
    private TurnBannerController bannerController;
    private Button quitButton;

    private HeroVisual heroVisual;
    private int heroMaxHealth;
    private int remainingPA;
    private bool isHeroTurn;
    private bool isAutoEndingTurn;
    private int bonusPA;
    private int bonusSpellDamage;
    private int cheatPAOverride;

    public static bool IsSpellMode => SpellTargetingSystem.IsSpellMode;

    void Awake()
    {
        Instance         = this;
        spellSystem      = GetComponent<SpellTargetingSystem>();
        buttonController = GetComponent<CombatButtonController>();
        bannerController = GetComponent<TurnBannerController>() ?? FindFirstObjectByType<TurnBannerController>();
    }

    void Start()
    {
        heroVisual = heroObject != null
            ? heroObject.GetComponentInChildren<HeroVisual>()
            : FindFirstObjectByType<HeroVisual>();

        if (heroVisual != null)
        {
            heroMaxHealth = heroVisual.maxHealth;
            UpdateHeroHealthBar();
        }

        WireAllButtons();
        RefreshButtonsState();
    }

    private void WireAllButtons()
    {
        Button[] btns = buttonController.SpellButtons;
        if (btns.Length > 0) btns[0]?.onClick.AddListener(() => TryActivateSpell(0));
        if (btns.Length > 1) btns[1]?.onClick.AddListener(OnHealButtonClicked);
        if (btns.Length > 2) btns[2]?.onClick.AddListener(OnConvertButtonClicked);
        if (btns.Length > 3) btns[3]?.onClick.AddListener(OnDefenseButtonClicked);
        buttonController.EndTurnButton?.onClick.AddListener(OnEndTurnClicked);
        WireQuitButton();
    }

    private void WireQuitButton()
    {
        Button endBtn = buttonController.EndTurnButton;
        if (endBtn == null) return;
        quitButton = endBtn.transform.parent?.Find("Quit_Button")?.GetComponent<Button>();
        quitButton?.onClick.AddListener(QuitCombat);
    }

    // Quitter est autorisé seulement quand c'est le tour du joueur
    // ET que le héros n'est pas en train de se déplacer (animation en cours).
    private bool CanQuit()
    {
        if (!isHeroTurn) return false;
        if (movementSystem != null && movementSystem.IsHeroMoving) return false;
        return true;
    }

    private void TryActivateSpell(int index)
    {
        if (CombatManager.Instance != null && !CombatManager.PlayerCanAct) return;
        if (remainingPA <= 0 || heroVisual == null) return;
        spellSystem.ActivateSpell(index, bonusSpellDamage);
    }

    private void OnHealButtonClicked()
    {
        if (CombatManager.Instance != null && !CombatManager.PlayerCanAct) return;
        if (heroVisual == null || remainingPA < 2) return;
        remainingPA -= 2;
        heroVisual.Heal(Mathf.RoundToInt(heroMaxHealth * 0.25f));
        UpdatePAText();
        RefreshButtonsState();
        CheckAutoEndTurn();
        SoundManager.Instance?.buton_Health();
    }

    private void OnConvertButtonClicked()
    {
        if (CombatManager.Instance != null && !CombatManager.PlayerCanAct) return;
        if (movementSystem == null || movementSystem.RemainingPM < 2) return;
        movementSystem.ConsumePM(2);
        AddActionPoints(1);
        if (paParticles != null) paParticles.Play();
        UpdatePMText();
        RefreshButtonsState();
        CheckAutoEndTurn();
        SoundManager.Instance?.button_Convertir();
    }

    private void OnDefenseButtonClicked()
    {
        if (CombatManager.Instance != null && !CombatManager.PlayerCanAct) return;
        if (heroVisual == null || remainingPA < 1 || heroVisual.isDefending) return;
        remainingPA -= 1;
        heroVisual.SetDefensePosture(true);
        heroVisual.PlayDefense();
        RefreshHUD();
        RefreshButtonsState();
        StartCoroutine(AutoEndTurnCoroutine());
    }

    private void OnEndTurnClicked()
    {
        if (!isHeroTurn) return;
        if (movementSystem != null && movementSystem.IsHeroMoving) return;
        spellSystem.CancelSpellMode();
        CombatManager.Instance?.EndPlayerTurn();
    }

    public void OnSpellUsed()
    {
        remainingPA = Mathf.Max(0, remainingPA - 1);
        RefreshHUD();
        CheckAutoEndTurn();
        Debug.Log($"[HUD] Sort utilisé. PA restants : {remainingPA}");
    }

    public void OnPlayerTurn()
    {
        if (heroVisual == null) heroVisual = FindFirstObjectByType<HeroVisual>();
        if (heroVisual != null) heroVisual.SetDefensePosture(false);

        int basePA  = heroVisual != null ? heroVisual.actionPoints : 2;
        remainingPA = basePA + bonusPA;
        if (cheatPAOverride > 0) { remainingPA = cheatPAOverride; cheatPAOverride = 0; }

        isHeroTurn       = true;
        isAutoEndingTurn = false;
        UpdatePAText();
        UpdatePMText();
        RefreshButtonsState();
    }

    public void OnEnemyTurn()
    {
        isHeroTurn = false;
        spellSystem.CancelSpellMode();
        RefreshButtonsState();
    }

    public void OnPlayerMoved(int pmCost)
    {
        UpdatePMText();
        CheckAutoEndTurn();
        RefreshButtonsState();
    }

    public void CheckAutoEndTurn()
    {
        if (!isHeroTurn || isAutoEndingTurn) return;
        bool pmEpuise = movementSystem == null || movementSystem.RemainingPM <= 0;
        if (pmEpuise && remainingPA <= 0) StartCoroutine(AutoEndTurnCoroutine());
    }

    private IEnumerator AutoEndTurnCoroutine()
    {
        isAutoEndingTurn = true;
        yield return new WaitForSeconds(1f);
        if (isHeroTurn) OnEndTurnClicked();
    }

    public void RefreshHUD()
    {
        HeroVisual hero = heroObject != null
            ? heroObject.GetComponentInChildren<HeroVisual>()
            : heroVisual;
        if (hero == null) hero = FindFirstObjectByType<HeroVisual>();
        if (hero != null) UpdateHeroStats(hero);

        UpdateOppHealthBar();
    }

    private void UpdateHeroStats(HeroVisual hero)
    {
        if (heroMaxHealth == 0) heroMaxHealth = hero.maxHealth;
        if (heroHealthSlider != null && hero.maxHealth > 0)
            heroHealthSlider.value = (float)hero.health / hero.maxHealth;
        if (heroHealthText != null) heroHealthText.text = $"Vie : {hero.health}";
        if (heroPAText     != null) heroPAText.text     = $"PA : {remainingPA}";
        if (heroPMText     != null)
            heroPMText.text = $"PM : {(movementSystem != null ? movementSystem.RemainingPM : hero.movePoints)}";
    }

    public void UpdateHeroHealthBar()
    {
        if (heroVisual == null)
            heroVisual = heroObject != null ? heroObject.GetComponentInChildren<HeroVisual>() : FindFirstObjectByType<HeroVisual>();
        if (heroVisual != null && heroMaxHealth == 0) heroMaxHealth = heroVisual.maxHealth;
        if (heroVisual != null && heroHealthSlider != null && heroMaxHealth > 0)
            heroHealthSlider.value = (float)heroVisual.health / heroMaxHealth;
    }

    public void UpdateOppHealthBar()
    {
        GameObject activeOpp   = GridCombatManager.Instance?.CurrentOppObject;
        OppVisual activeOppViz = activeOpp != null ? activeOpp.GetComponentInChildren<OppVisual>() : null;
        if (activeOppViz == null) return;
        if (oppHealthSlider != null && activeOppViz.maxHealth > 0)
            oppHealthSlider.value = (float)activeOppViz.health / activeOppViz.maxHealth;
        if (oppHealthText != null) oppHealthText.text = $"Vie : {activeOppViz.health}";
    }

    public void UpdateHealthBars()
    {
        UpdateHeroHealthBar();
        UpdateOppHealthBar();
    }

    public void ForceRefreshHUD()
    {
        // Priorité : GetComponentInChildren (trouve même les enfants inactifs),
        // contrairement à FindFirstObjectByType qui ignore les objets inactifs.
        if (heroVisual == null)
            heroVisual = heroObject != null
                ? heroObject.GetComponentInChildren<HeroVisual>()
                : FindFirstObjectByType<HeroVisual>();
        if (heroVisual != null)
        {
            heroMaxHealth = heroVisual.maxHealth;
            remainingPA   = heroVisual.actionPoints + bonusPA;
        }
        isHeroTurn       = false;
        isAutoEndingTurn = false;
        UpdatePAText();
        UpdatePMText();
        // RefreshHUD met à jour slider + texte PV via UpdateHeroStats,
        // contrairement à UpdateHealthBars qui ne touche pas au texte.
        RefreshHUD();
        RefreshButtonsState();
    }

    public void RefreshButtonsState()
    {
        // Mettre à jour le bouton Quitter indépendamment des autres boutons
        if (quitButton != null)
            quitButton.interactable = CanQuit();

        if (!isHeroTurn) { buttonController.DisableAll(); return; }
        int pm = movementSystem != null ? movementSystem.RemainingPM : 0;
        buttonController.RefreshButtons(remainingPA, pm, heroVisual, heroMaxHealth);

        // Bloquer "Fin de tour" pendant que le héros se déplace
        bool heroMoving = movementSystem != null && movementSystem.IsHeroMoving;
        if (heroMoving && buttonController.EndTurnButton != null)
            buttonController.EndTurnButton.interactable = false;
    }

    public void AddActionPoints(int value)
    {
        bonusPA     += value;
        remainingPA  = Mathf.Max(0, remainingPA + value);
        RefreshHUD();
        Debug.Log($"[HUD] Bonus PA +{value}. Bonus total : {bonusPA}. PA restants : {remainingPA}");
    }

    public void CheatSetPA(int target)
    {
        if (!CombatManager.PlayerCanAct) cheatPAOverride = target;
        remainingPA = target;
        RefreshHUD();
        Debug.Log($"[HUD] Cheat PA → {target}. PA restants : {remainingPA}");
    }

    public void AddBonusDamage(int value) => bonusSpellDamage += value;

    public void QuitCombat()
    {
        if (!CanQuit()) return;
        GridCombatManager.Instance?.ExitCombat();
    }

    public void ResetCombatBonuses()
    {
        bonusSpellDamage = 0;
        bonusPA          = 0;
        Debug.Log("[HUD] Bonus de combat réinitialisés.");
    }

    public void ShowPlayerTurn() => bannerController?.ShowPlayerTurn();
    public void ShowEnemyTurn()  => bannerController?.ShowEnemyTurn();
    public void HideBannerImmediate() => bannerController?.HideBannerImmediate();

    private void UpdatePAText() { if (heroPAText != null) heroPAText.text = "PA : " + remainingPA; }
    private void UpdatePMText()
    {
        if (heroPMText != null)
            heroPMText.text = "PM : " + (movementSystem != null ? movementSystem.RemainingPM : 0);
    }
}
