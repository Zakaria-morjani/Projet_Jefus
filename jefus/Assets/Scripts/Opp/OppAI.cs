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
    private OppTurnDirector turnDirector;

    // ─────────────────────────────────────────
    // INIT
    // ─────────────────────────────────────────

    void Awake()
    {
        oppVisual = GetComponent<OppVisual>();
        if (oppVisual == null)
            oppVisual = GetComponentInChildren<OppVisual>();
        turnDirector = GetComponent<OppTurnDirector>();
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
        turnDirector?.Init(heroVisual);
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

        //pour tester le code de l'enemy agréssif
        yield return new WaitForSeconds(turnStartDelay);

        if (turnDirector != null)
        {
            yield return StartCoroutine(turnDirector.ExecuteTurn());
        }
        else
        {


            yield return new WaitForSeconds(0.3f);

            yield return new WaitForSeconds(turnStartDelay);  // 1s — OPP réagit dans les 2s

            int remainingPM = oppVisual.movePoints;   // 4 PM
            int remainingPA = oppVisual.actionPoints;  // 5 PA

            // ── Phase déplacement ──
            // L'opp essaie TOUJOURS d'atteindre la case adjacente au héros (dist 1).
            // Si les PM s'épuisent avant, il attaquera à distance depuis sa position.
            while (remainingPM > 0)
            {
                int dist = ManhattanDist(oppVisual.currentCell, heroVisual.currentCell);
                if (dist <= 1) break;   // déjà au corps à corps

                Vector2Int? next = FindNextStep(oppVisual.currentCell, heroVisual.currentCell);
                if (next == null) break;

                yield return StartCoroutine(StepToCell(next.Value));
                remainingPM--;
            }

            oppVisual.PlayWalk(false);
            yield return new WaitForSeconds(pauseBeforeAction);

            // ── Phase action : attaque tant qu'il reste des PA et que le héros est vivant ──
            // Chaque attaque coûte 1 PA (CaC ou distance selon la position).
            // 25 % de chance d'utiliser l'attaque à distance même à portée CaC.
            while (remainingPA > 0 && heroVisual.health > 0)
            {
                FaceHero();
                int dist = ManhattanDist(oppVisual.currentCell, heroVisual.currentCell);

                bool atMelee = dist == 1;
                bool atRanged = dist > 1 && dist <= oppVisual.rangedRange;
                bool useRanged = atMelee && Random.value < 0.25f; // 25 % de préférer le tir à distance

                if (atMelee && !useRanged)
                {
                    oppVisual.PlayAttack();
                    yield return new WaitForSeconds(0.55f);
                    heroVisual.ReactToAttack(oppVisual.meleeDamage);
                    remainingPA--;
                    Debug.Log($"[OppAI] CaC ! {oppVisual.meleeDamage} dmg. PA restants : {remainingPA}");
                    yield return new WaitForSeconds(0.8f);
                }
                else if (atRanged || useRanged)
                {
                    oppVisual.PlayAttack();
                    yield return new WaitForSeconds(0.55f);
                    heroVisual.ReactToAttack(oppVisual.rangedDamage);
                    remainingPA--;
                    Debug.Log($"[OppAI] Distance ! {oppVisual.rangedDamage} dmg. PA restants : {remainingPA}");
                    yield return new WaitForSeconds(0.8f);
                }
                else
                {
                    break; // hors de toute portée
                }

                if (heroVisual.health <= 0) break;
            }

        }

        yield return new WaitForSeconds(0.3f);
        isTakingTurn = false;
        if (heroVisual.health > 0)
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
