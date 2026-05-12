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
    [SerializeField] protected GameObject heroObject;
    [SerializeField] private GameObject rangedProjectilePrefab;

    [Header("Comportement")]
    [Range(0f, 1f)]
    [SerializeField] private float defenseChance      = 0.3f;
    [SerializeField] private float turnStartDelay        = 1f;
    [SerializeField] private float stepDuration          = 0.4f;
    [SerializeField] private float pauseBeforeAction     = 0.3f;
    [SerializeField] private float rangedProjectileDelay = 0.6f;

    private OppVisual oppVisual;
    protected HeroVisual heroVisual;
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

    /// <summary>
    /// Assigne le héros depuis l'extérieur (ex: GridCombatManager quand le héros
    /// arrive par téléportation et n'est pas assigné dans l'Inspector).
    /// </summary>
    public void InitHero(GameObject hero)
    {
        if (hero == null) return;
        heroObject = hero;
        heroVisual = hero.GetComponent<HeroVisual>()
                  ?? hero.GetComponentInChildren<HeroVisual>(true);
    }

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

            bool atMelee  = dist == 1;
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
                oppVisual.PlayAttackRanged();
                yield return new WaitForSeconds(rangedProjectileDelay);

                if (rangedProjectilePrefab != null)
                {
                    bool hit = false;
                    HeroVisual heroCapture = heroVisual;
                    int dmg = oppVisual.rangedDamage;

                    SoundManager.Instance?.PlayAttackDistance();
                    GameObject proj = Instantiate(rangedProjectilePrefab, oppVisual.transform.position, Quaternion.identity);
                    RangedProjectile rp = proj.GetComponent<RangedProjectile>();
                    rp?.Init(true, () =>
                    {
                        if (heroCapture.health > dmg)
                            heroCapture.PlayHit();
                        heroCapture.TakeDamage(dmg);
                        hit = true;
                    });
                    yield return new WaitUntil(() => hit || proj == null);
                }
                else
                {
                    heroVisual.ReactToAttack(oppVisual.rangedDamage);
                }

                remainingPA--;
                Debug.Log($"[OppAI] Distance ! {oppVisual.rangedDamage} dmg. PA restants : {remainingPA}");
                yield return new WaitForSeconds(0.3f);
            }
            else
            {
                break; // hors de toute portée
            }

            if (heroVisual.health <= 0) break;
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
    // PATHFINDING (A* vers le héros)
    // ─────────────────────────────────────────

    protected Vector2Int? FindNextStep(Vector2Int from, Vector2Int destination)
    {
        // L'OpenSet contient les cases à évaluer. 
        List<Vector2Int> openSet = new List<Vector2Int> { from };

        // Dictionnaire pour se souvenir d'où l'on vient et reconstruire le chemin
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();

        // gScore : Le coût exact pour aller du départ jusqu'à cette case (distance parcourue)
        Dictionary<Vector2Int, int> gScore = new Dictionary<Vector2Int, int>();
        gScore[from] = 0;

        // fScore : Le coût total estimé (gScore + heuristique de Manhattan vers la destination)
        Dictionary<Vector2Int, int> fScore = new Dictionary<Vector2Int, int>();
        fScore[from] = ManhattanDist(from, destination);

        while (openSet.Count > 0)
        {
            // 1. Trouver le nœud dans l'openSet avec le plus petit fScore (le plus prometteur)
            Vector2Int current = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                if (fScore.ContainsKey(openSet[i]) && fScore[openSet[i]] < fScore[current])
                {
                    current = openSet[i];
                }
            }

            // 2. Si on a atteint la destination, on remonte l'historique pour trouver le premier pas
            if (current == destination)
            {
                Vector2Int step = current;
                while (cameFrom.ContainsKey(step) && cameFrom[step] != from)
                {
                    step = cameFrom[step];
                }
                return step; // On retourne la case immédiatement adjacente à la position de départ
            }

            // 3. On a évalué ce nœud, on le retire de la liste
            openSet.Remove(current);

            // 4. On analyse tous les voisins
            foreach (CombatCell neighbor in combatGrid.GetNeighbors(current))
            {
                Vector2Int neighborCoords = neighbor.Coords;
                bool isDestination = neighborCoords == destination;

                // Autorise la case du héros même si elle n'est pas "walkable" pour pouvoir s'en approcher au CaC
                if (!neighbor.IsWalkable() && !isDestination) continue;

                // Le coût pour se déplacer d'une case sur la grille est toujours de 1
                int tentative_gScore = gScore[current] + 1;

                // Si ce chemin est meilleur que celui précédemment trouvé vers ce voisin, on le met à jour
                if (!gScore.ContainsKey(neighborCoords) || tentative_gScore < gScore[neighborCoords])
                {
                    cameFrom[neighborCoords] = current;
                    gScore[neighborCoords] = tentative_gScore;

                    // On calcule le fScore avec l'heuristique de Manhattan
                    fScore[neighborCoords] = tentative_gScore + ManhattanDist(neighborCoords, destination);

                    if (!openSet.Contains(neighborCoords))
                    {
                        openSet.Add(neighborCoords);
                    }
                }
            }
        }

        return null;  // Aucun chemin trouvé (héros bloqué par des obstacles de tous les côtés)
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
