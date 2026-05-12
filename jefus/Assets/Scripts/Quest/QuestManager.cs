using UnityEngine;

//   Quête 1 : vaincre le Zombie 3 fois → +1 PA permanent
//   Quête 2 : vaincre le Gobelin 1 fois → +5 dégâts permanent
//   Chaque quête ne peut pas être validée deux fois
public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("Quête 1 — Zombie")]
    [SerializeField] private string targetMonsterTag = "Zombie";
    [SerializeField] private int killsRequired = 1;

    [Header("Quête 2 — Gobelin")]
    [SerializeField] private string quest2MonsterTag = "Goblin";
    [SerializeField] private int quest2KillsRequired = 1;

    [Header("Quête 3 — Roi des Zombies")]
    [SerializeField] private string quest3MonsterTag = "ZombieKing";

    // ── Quête 1 ──────────────────────────────────────────────────────────────
    public bool QuestStarted  { get; private set; } = false;
    public bool QuestComplete { get; private set; } = false;
    public int  KillCount     { get; private set; } = 0;
    public int  KillsRequired => killsRequired;
    // Bonus PA permanent — lu par GridCombatManager au début de chaque combat
    public int PermanentBonusPA { get; private set; } = 0;

    // ── Quête 2 ──────────────────────────────────────────────────────────────
    public bool Quest2Started  { get; private set; } = false;
    public bool Quest2Complete { get; private set; } = false;
    public int  Quest2KillCount    { get; private set; } = 0;
    public int  Quest2KillsRequired => quest2KillsRequired;
    // Bonus dégâts permanent — lu par GridCombatManager au début de chaque combat
    public int PermanentBonusDamage { get; private set; } = 0;

    // ── Quête 3 ──────────────────────────────────────────────────────────────

    public bool Quest3Accepted { get; private set; } = false;
    // Le joueur a accepté la quête (cliqué "Accepter") mais n'a pas encore combattu

    public bool Quest3Complete { get; private set; } = false;
    // Le Roi des Zombies a été vaincu

    public int PermanentBonusPA3 { get; private set; } = 0;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Démarrage des quêtes ─────────────────────────────────────────────────

    public void StartQuest()
    {
        if (QuestStarted || QuestComplete) return;
        QuestStarted = true;
        Debug.Log($"[QuestManager] Quête 1 démarrée : vaincre le {targetMonsterTag} {killsRequired} fois !");
    }

    // Peut être appelé uniquement une fois la quête 1 terminée
    public void StartQuest2()
    {
        if (!QuestComplete) return;
        if (Quest2Started || Quest2Complete) return;
        Quest2Started = true;
        Debug.Log($"[QuestManager] Quête 2 démarrée : vaincre le {quest2MonsterTag} !");
    }
    public void AcceptQuest3()
    {
        if (!Quest2Complete) return;
        // Bloque si la quête 2 n'est pas finie — ordre obligatoire

        if (Quest3Accepted || Quest3Complete) return;
        // Empêche d'accepter deux fois

        Quest3Accepted = true;
    }

    // ── Notification de victoire ─────────────────────────────────────────────

    public void OnMonsterKilled(string monsterTag)
    {
        // Quête 1
        if (QuestStarted && !QuestComplete && monsterTag == targetMonsterTag)
        {
            KillCount++;
            Debug.Log($"[QuestManager] Q1 : {KillCount}/{killsRequired}");
            if (KillCount >= killsRequired)
            {
                QuestComplete    = true;
                PermanentBonusPA += 1;
                Debug.Log("[QuestManager] Quête 1 terminée ! +1 PA permanent.");
            }
        }

        // Quête 2
        if (Quest2Started && !Quest2Complete && monsterTag == quest2MonsterTag)
        {
            Quest2KillCount++;
            Debug.Log($"[QuestManager] Q2 : {Quest2KillCount}/{quest2KillsRequired}");
            if (Quest2KillCount >= quest2KillsRequired)
            {
                Quest2Complete       = true;
                PermanentBonusDamage += 5;
                Debug.Log("[QuestManager] Quête 2 terminée ! +5 dégâts permanent.");
            }
        }

        // Quête 3
        if (Quest3Accepted && !Quest3Complete && monsterTag == quest3MonsterTag)
        {
            Quest3Complete = true;
            PermanentBonusPA3 += 1;
            // +1 PA permanent comme récompense
            Debug.Log("[QuestManager] Quête 3 terminée ! +1 PA permanent.");
        }
    }

    public bool IsTargetMonster(string tag) => tag == targetMonsterTag;
}