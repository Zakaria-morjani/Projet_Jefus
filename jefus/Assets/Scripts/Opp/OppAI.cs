using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gère le tour de l'OPP :
///   - 4 PM : marche case par case vers le héros
///   - 5 PA : attaque corps à corps (dist 1, 15 dmg, 3 PA) ou à distance (dist ≤ 5, 6 dmg, 2 PA)
///   - Réagit aux attaques du héros : Defense (30%) ou Hit (70%)
/// À attacher sur le GameObject Opp (même niveau que OppVisual).
/// </summary>
public class OppAI : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private GameObject heroObject;

    [Header("Comportement")]
    [Range(0f, 1f)]
    [SerializeField] private float defenseChance      = 0.3f;
    [SerializeField] private float turnStartDelay     = 1f;    // délai après "Passer le tour" (max 2s)
    [SerializeField] private float stepDuration       = 0.4f;  // durée d'un pas
    [SerializeField] private float pauseBeforeAction  = 0.3f;

    private OppVisual oppVisual;
    private HeroVisual heroVisual;
    private bool isTakingTurn = false;

    // ─────────────────────────────────────────
    // INIT
    // ─────────────────────────────────────────

    void Awake()
    {
        oppVisual = GetComponent<OppVisual>();
        if (oppVisual == null)
            oppVisual = GetComponentInChildren<OppVisual>();
    }

    void Start()
    {
        if (heroObject != null)
        {
            heroVisual = heroObject.GetComponent<HeroVisual>()
                      ?? heroObject.GetComponentInChildren<HeroVisual>(true);
        }
        if (heroVisual == null)
            Debug.LogError("[OppAI] HeroVisual introuvable ! Assigner Hero Object dans l'Inspector.");
    }

    // ─────────────────────────────────────────
    // API PUBLIQUE
    // ─────────────────────────────────────────

    /// <summary>Démarre le tour de l'OPP — appelé par CombatManager.EnemyTurnRoutine().</summary>
    public void StartTurn()
    {
        if (isTakingTurn) return;
        if (oppVisual == null || heroVisual == null || oppVisual.health <= 0)
        {
            CombatManager.Instance?.EndEnemyTurn();
            return;
        }
        StartCoroutine(TurnCoroutine());
    }

    /// <summary>Réinitialise l'IA pour un nouveau combat — appelé par GridCombatManager.</summary>
    public void ResetForCombat()
    {
        StopAllCoroutines();
        isTakingTurn = false;
        oppVisual?.PlayPause();
    }

    /// <summary>
    /// Réaction à une attaque du héros.
    /// 30 % : joue Defense + dégâts réduits de moitié.
    /// 70 % : joue Hit + dégâts normaux.
    /// Appelé par CombatHUDManager à la place du ancien opp.PlayHit() + TakeDamage().
    /// </summary>
    public void ReactToAttack(int damage)
    {
        if (oppVisual == null || oppVisual.health <= 0) return;

        if (Random.value < defenseChance)
        {
            int reduced = Mathf.Max(1, damage / 2);
            oppVisual.PlayDefense();
            StartCoroutine(ApplyDamageDelayed(reduced));
            Debug.Log($"[OppAI] Défense ! {damage} → {reduced} dégâts.");
        }
        else
        {
            oppVisual.PlayHit();
            oppVisual.TakeDamage(damage);
            CombatHUDManager.Instance?.UpdateHealthBars();
            Debug.Log($"[OppAI] Hit ! {damage} dégâts.");
        }
    }

    // ─────────────────────────────────────────
    // COROUTINES
    // ─────────────────────────────────────────

    private IEnumerator TurnCoroutine()
    {
        isTakingTurn = true;
        CombatHUDManager.Instance?.SetButtonsInteractable(false);

        yield return new WaitForSeconds(turnStartDelay);  // 1s — OPP réagit dans les 2s

        int remainingPM = oppVisual.movePoints;   // 4 PM
        int remainingPA = oppVisual.actionPoints;  // 5 PA

        // ── Phase déplacement (jusqu'à 4 PM) ──
        // S'arrête à distance 1 (corps à corps) pour éviter de marcher sur le héros.
        while (remainingPM > 0)
        {
            int dist = ManhattanDist(oppVisual.currentCell, heroVisual.currentCell);
            if (dist <= 1) break;

            Vector2Int? next = FindNextStep(oppVisual.currentCell, heroVisual.currentCell);
            if (next == null) break;

            yield return StartCoroutine(StepToCell(next.Value));
            remainingPM--;
        }

        oppVisual.PlayWalk(false);
        yield return new WaitForSeconds(pauseBeforeAction);

        // ── Phase action (sort corps à corps puis sort distance si PA restants) ──
        if (heroVisual.health > 0)
        {
            FaceHero();
            int dist = ManhattanDist(oppVisual.currentCell, heroVisual.currentCell);

            // Sort corps à corps — distance 1, coûte 3 PA, 15 dégâts
            if (dist == 1 && remainingPA >= oppVisual.meleePACost)
            {
                oppVisual.PlayAttack();
                yield return new WaitForSeconds(0.55f);
                heroVisual.TakeDamage(oppVisual.meleeDamage);
                remainingPA -= oppVisual.meleePACost;
                CombatHUDManager.Instance?.UpdateHealthBars();
                Debug.Log($"[OppAI] Sort CaC ! {oppVisual.meleeDamage} dégâts. PA restants : {remainingPA}");
            }

            // Sort à distance — distance ≤ 5, coûte 2 PA, 6 dégâts
            // (animation sort à venir — pour l'instant on utilise PlayAttack en attendant)
            dist = ManhattanDist(oppVisual.currentCell, heroVisual.currentCell);
            if (dist > 1 && dist <= oppVisual.rangedRange && remainingPA >= oppVisual.rangedPACost)
            {
                oppVisual.PlayAttack();
                yield return new WaitForSeconds(0.55f);
                heroVisual.TakeDamage(oppVisual.rangedDamage);
                remainingPA -= oppVisual.rangedPACost;
                CombatHUDManager.Instance?.UpdateHealthBars();
                Debug.Log($"[OppAI] Sort distance ! {oppVisual.rangedDamage} dégâts. PA restants : {remainingPA}");
            }
        }

        yield return new WaitForSeconds(0.3f);
        isTakingTurn = false;
        CombatManager.Instance?.EndEnemyTurn();
    }

    private IEnumerator StepToCell(Vector2Int target)
    {
        // Libérer l'ancienne case
        CombatCell oldCell = combatGrid.GetCell(oppVisual.currentCell);
        if (oldCell != null) oldCell.SetOccupied(false);

        // Orienter le sprite selon la direction horizontale
        Vector2Int dir = target - oppVisual.currentCell;
        SpriteRenderer sr = GetSpriteRenderer();
        if (sr != null && dir.x != 0)
            sr.flipX = dir.x < 0;

        oppVisual.PlayWalk(true);

        // Interpolation visuelle case → case
        Vector3 startPos = oppVisual.transform.position;
        Vector3 endPos   = combatGrid.CellToWorld(target);
        float   elapsed  = 0f;

        while (elapsed < stepDuration)
        {
            oppVisual.transform.position = Vector3.Lerp(startPos, endPos, elapsed / stepDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        oppVisual.transform.position = endPos;

        // Mettre à jour la case logique
        oppVisual.SetCurrentCell(target);
        CombatCell newCell = combatGrid.GetCell(target);
        if (newCell != null) newCell.SetOccupied(true);
    }

    private IEnumerator ApplyDamageDelayed(int damage)
    {
        yield return new WaitForSeconds(0.35f);  // laisser l'anim Defense se lancer
        oppVisual.TakeDamage(damage);
        CombatHUDManager.Instance?.UpdateHealthBars();
    }

    // ─────────────────────────────────────────
    // PATHFINDING (BFS vers le héros)
    // ─────────────────────────────────────────

    private Vector2Int? FindNextStep(Vector2Int from, Vector2Int destination)
    {
        Queue<Vector2Int>              queue    = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();

        queue.Enqueue(from);
        cameFrom[from] = from;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            if (current == destination)
            {
                // Remonter le chemin pour trouver le premier pas depuis from
                Vector2Int step = current;
                while (cameFrom[step] != from)
                    step = cameFrom[step];
                return step;
            }

            foreach (CombatCell neighbor in combatGrid.GetNeighbors(current))
            {
                if (cameFrom.ContainsKey(neighbor.Coords)) continue;

                bool isDestination = neighbor.Coords == destination;
                // Autorise la case du héros même si occupée (pour s'en approcher)
                if (!neighbor.IsWalkable() && !isDestination) continue;

                cameFrom[neighbor.Coords] = current;
                queue.Enqueue(neighbor.Coords);
            }
        }

        return null;  // aucun chemin trouvé
    }

    // ─────────────────────────────────────────
    // UTILITAIRES
    // ─────────────────────────────────────────

    private int ManhattanDist(Vector2Int a, Vector2Int b)
        => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    private void FaceHero()
    {
        SpriteRenderer sr = GetSpriteRenderer();
        if (sr == null) return;
        int dx = heroVisual.currentCell.x - oppVisual.currentCell.x;
        if (dx != 0) sr.flipX = dx < 0;
    }

    private SpriteRenderer GetSpriteRenderer()
    {
        SpriteRenderer sr = oppVisual.GetComponentInChildren<SpriteRenderer>();
        return sr;
    }
}
