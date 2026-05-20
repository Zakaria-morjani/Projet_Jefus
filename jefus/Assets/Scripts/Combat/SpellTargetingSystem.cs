using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CombatHUDManager))]
public class SpellTargetingSystem : MonoBehaviour
{
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private CombatGridView combatGridView;
    [SerializeField] private GameObject heroObject;
    [SerializeField] private MovementSystem movementSystem;
    [SerializeField] private GameObject rangedProjectilePrefab;
    [SerializeField] private float heroProjectileLaunchDelay = 0.4f;

    private readonly int[] spellRanges  = { 2, 3, 1, 4, 2 };
    private readonly int[] spellDamages = { 10, 8, 15, 6, 12 };

    public static bool IsSpellMode { get; private set; }

    private List<Vector2Int> highlightedCells = new List<Vector2Int>();
    private int activeSpellDamage;
    private int activeSpellRange;

    private void Start()
    {
        if (rangedProjectilePrefab == null)
            rangedProjectilePrefab = Resources.Load<GameObject>("AttackDistanceEffect");
        if (rangedProjectilePrefab == null)
            Debug.LogWarning("[SpellTargetingSystem] rangedProjectilePrefab non assigné — assigne-le dans l'Inspector ou place AttackDistanceEffect dans Resources/.");
    }

    private void Update()
    {
        if (!IsSpellMode) return;
        if (Input.GetMouseButtonDown(1)) { CancelSpellMode(); return; }
        if (Input.GetMouseButtonDown(0)) HandleSpellClick();
    }

    public void ActivateSpell(int index, int bonusDamage)
    {
        if (movementSystem != null && movementSystem.IsHeroMoving) return;
        // heroObject peut être null sur les scènes où le héros est importé (DontDestroyOnLoad)
        HeroVisual heroViz = heroObject != null
            ? heroObject.GetComponentInChildren<HeroVisual>()
            : Object.FindFirstObjectByType<HeroVisual>();
        if (heroViz == null || combatGrid == null || combatGridView == null) return;

        IsSpellMode       = true;
        activeSpellDamage = spellDamages[index] + bonusDamage;
        activeSpellRange  = spellRanges[index];
        highlightedCells  = GetCellsInRange(heroViz.currentCell, spellRanges[index]);
        combatGridView.ClearHighlights();
        combatGridView.HighlightCells(highlightedCells, combatGridView.spellHighlightColor);
    }

    public void CancelSpellMode()
    {
        IsSpellMode = false;
        highlightedCells.Clear();
        combatGridView?.ClearHighlights();
        movementSystem?.ReshowHighlights();
    }

    private void HandleSpellClick()
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0f;
        Vector2Int? clicked = combatGrid.WorldToCell(mouseWorld);
        if (clicked == null || !highlightedCells.Contains(clicked.Value)) { CancelSpellMode(); return; }

        ExecuteSpellAtCell(clicked.Value);
        CancelSpellMode();
    }

    private void ExecuteSpellAtCell(Vector2Int targetCell)
    {
        CombatHUDManager.Instance?.OnSpellUsed();

        GameObject activeOpp = GridCombatManager.Instance?.CurrentOppObject;
        OppVisual opp        = activeOpp?.GetComponentInChildren<OppVisual>();
        if (opp == null || opp.currentCell != targetCell) return;

        HeroVisual heroViz = heroObject != null
            ? heroObject.GetComponentInChildren<HeroVisual>()
            : Object.FindFirstObjectByType<HeroVisual>();
        OppAI oppAI        = activeOpp.GetComponent<OppAI>();
        int dist           = heroViz != null
            ? Mathf.Abs(heroViz.currentCell.x - opp.currentCell.x) + Mathf.Abs(heroViz.currentCell.y - opp.currentCell.y)
            : 0;

        bool isRanged = activeSpellRange > 1 && dist > 1 && rangedProjectilePrefab != null && heroViz != null;
        if (isRanged) StartCoroutine(LaunchProjectile(heroViz, opp, oppAI, activeSpellDamage));
        else          ApplyMeleeHit(heroViz, opp, oppAI, activeSpellDamage);
    }

    private void ApplyMeleeHit(HeroVisual heroViz, OppVisual opp, OppAI oppAI, int dmg)
    {
        heroViz?.PlayAttack();
        if (oppAI != null) oppAI.ReactToAttack(dmg);
        else { opp.PlayHit(); opp.TakeDamage(dmg); }
        PlayerStatsManager.Instance?.AddDamageDealt(dmg);
        CombatHUDManager.Instance?.RefreshHUD();
    }

    private IEnumerator LaunchProjectile(HeroVisual heroViz, OppVisual opp, OppAI oppAI, int dmg)
    {
        heroViz.PlayAttack_Sort();
        yield return new WaitForSeconds(heroProjectileLaunchDelay);
        if (heroViz == null || rangedProjectilePrefab == null) yield break;
        SoundManager.Instance?.PlayAttackDistance();
        GameObject proj = Instantiate(rangedProjectilePrefab, heroViz.transform.position, Quaternion.identity);
        proj.GetComponent<RangedProjectile>()?.Init(false, () => ApplyProjectileHit(opp, dmg));
    }

    private void ApplyProjectileHit(OppVisual opp, int dmg)
    {
        if (opp != null) { if (opp.health > dmg) opp.PlayHit(); opp.TakeDamage(dmg); }
        PlayerStatsManager.Instance?.AddDamageDealt(dmg);
        CombatHUDManager.Instance?.RefreshHUD();
    }

    private List<Vector2Int> GetCellsInRange(Vector2Int center, int range)
    {
        var cells = new List<Vector2Int>();
        for (int x = -range; x <= range; x++)
            for (int y = -range; y <= range; y++)
            {
                if (Mathf.Abs(x) + Mathf.Abs(y) > range || (x == 0 && y == 0)) continue;
                Vector2Int candidate = center + new Vector2Int(x, y);
                CombatCell cell = combatGrid.GetCell(candidate);
                if (cell != null && cell.Type != CellType.Obstacle) cells.Add(candidate);
            }
        return cells;
    }
}
