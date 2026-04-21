using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Responsabilité : gérer le tour de l'OPP.
//   - Phase déplacement : BFS case par case vers le héros (s'arrête à distance 1)
//   - Phase action : attaque corps à corps (dist 1) ou à distance (dist ≤ rangedRange)
//   - ReactToAttack : réaction aux sorts du héros (30 % Défense, 70 % Hit)
// À attacher sur le GameObject Opp, même niveau que OppVisual.
public class OppAI : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private GameObject heroObject;

    [Header("Comportement")]
    [Range(0f, 1f)]
    [SerializeField] private float defenseChance     = 0.3f;
    [SerializeField] private float turnStartDelay    = 1f;
    [SerializeField] private float stepDuration      = 0.4f;
    [SerializeField] private float pauseBeforeAction = 0.3f;

    private OppVisual oppVisual;
    private HeroVisual heroVisual;
    private bool isTakingTurn;

    // ─────────────────────────────────────────
    // INIT
    // ─────────────────────────────────────────

    void Awake()
    {
        oppVisual = GetComponent<OppVisual>() ?? GetComponentInChildren<OppVisual>();
    }

    void Start()
    {
        if (heroObject != null)
        {
            heroVisual = heroObject.GetComponent<HeroVisual>()
                      ?? heroObject.GetComponentInChildren<HeroVisual>();
        }
    }

    // ─────────────────────────────────────────
    // API PUBLIQUE
    // ─────────────────────────────────────────

    // Démarre le tour de l'OPP — appelé par CombatManager.EndPlayerTurn().
    public void StartTurn()
    {
        if (isTakingTurn || oppVisual == null || heroVisual == null) return;
        if (oppVisual.health <= 0) { CombatManager.Instance?.EndEnemyTurn(); return; }
        StartCoroutine(TurnCoroutine());
    }

    // Réaction à un sort du héros.
    // 30 % : Défense → dégâts réduits de moitié.
    // 70 % : Hit    → dégâts normaux.
    // Appelé par CombatHUDManager quand un sort atterrit sur l'OPP.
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
            oppVisual.TakeDamage(damage);
            CombatHUDManager.Instance?.UpdateOppHealthBar();
            if (oppVisual.health > 0)
                oppVisual.PlayHit();
            else
                GridCombatManager.Instance?.TriggerVictory();
            Debug.Log($"[OppAI] Hit ! {damage} dégâts.");
        }
    }

    // ─────────────────────────────────────────
    // COROUTINES
    // ─────────────────────────────────────────

    private IEnumerator TurnCoroutine()
    {
        isTakingTurn = true;

        yield return new WaitForSeconds(turnStartDelay);

        int remainingPM = oppVisual.movePoints;
        int remainingPA = oppVisual.actionPoints;

        // ── Phase déplacement ──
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

        // ── Phase action ──
        if (heroVisual.health > 0)
        {
            FaceHero();
            int dist = ManhattanDist(oppVisual.currentCell, heroVisual.currentCell);

            // Corps à corps
            if (dist == 1 && remainingPA >= oppVisual.meleePACost)
            {
                oppVisual.PlayAttack();
                yield return new WaitForSeconds(0.55f);
                heroVisual.TakeDamage(oppVisual.meleeDamage);
                remainingPA -= oppVisual.meleePACost;
                CombatHUDManager.Instance?.UpdateHeroHealthBar();
                Debug.Log($"[OppAI] Sort CaC ! {oppVisual.meleeDamage} dégâts.");

                if (heroVisual.health <= 0)
                {
                    isTakingTurn = false;
                    GridCombatManager.Instance?.TriggerDefeat();
                    yield break;
                }
            }

            // À distance
            dist = ManhattanDist(oppVisual.currentCell, heroVisual.currentCell);
            if (dist > 1 && dist <= oppVisual.rangedRange && remainingPA >= oppVisual.rangedPACost)
            {
                oppVisual.PlayAttack();
                yield return new WaitForSeconds(0.55f);
                heroVisual.TakeDamage(oppVisual.rangedDamage);
                remainingPA -= oppVisual.rangedPACost;
                CombatHUDManager.Instance?.UpdateHeroHealthBar();
                Debug.Log($"[OppAI] Sort distance ! {oppVisual.rangedDamage} dégâts.");

                if (heroVisual.health <= 0)
                {
                    isTakingTurn = false;
                    GridCombatManager.Instance?.TriggerDefeat();
                    yield break;
                }
            }
        }

        yield return new WaitForSeconds(0.3f);
        isTakingTurn = false;
        CombatManager.Instance?.EndEnemyTurn();
    }

    private IEnumerator StepToCell(Vector2Int target)
    {
        CombatCell oldCell = combatGrid.GetCell(oppVisual.currentCell);
        if (oldCell != null) oldCell.SetOccupied(false);

        Vector2Int dir = target - oppVisual.currentCell;
        SpriteRenderer sr = GetSpriteRenderer();
        if (sr != null && dir.x != 0)
            sr.flipX = dir.x < 0;

        oppVisual.PlayWalk(true);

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

        oppVisual.SetCurrentCell(target);
        CombatCell newCell = combatGrid.GetCell(target);
        if (newCell != null) newCell.SetOccupied(true);
    }

    private IEnumerator ApplyDamageDelayed(int damage)
    {
        yield return new WaitForSeconds(0.35f);
        oppVisual.TakeDamage(damage);
        CombatHUDManager.Instance?.UpdateOppHealthBar();
        if (oppVisual.health <= 0)
            GridCombatManager.Instance?.TriggerVictory();
    }

    // ─────────────────────────────────────────
    // PATHFINDING (BFS vers le héros)
    // ─────────────────────────────────────────

    private Vector2Int? FindNextStep(Vector2Int from, Vector2Int destination)
    {
        var queue   = new Queue<Vector2Int>();
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();

        queue.Enqueue(from);
        cameFrom[from] = from;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            if (current == destination)
            {
                Vector2Int step = current;
                while (cameFrom[step] != from)
                    step = cameFrom[step];
                return step;
            }

            foreach (CombatCell neighbor in combatGrid.GetNeighbors(current))
            {
                if (cameFrom.ContainsKey(neighbor.Coords)) continue;
                bool isDestination = neighbor.Coords == destination;
                if (!neighbor.IsWalkable() && !isDestination) continue;
                cameFrom[neighbor.Coords] = current;
                queue.Enqueue(neighbor.Coords);
            }
        }

        return null;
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
        => oppVisual.GetComponentInChildren<SpriteRenderer>();
}
