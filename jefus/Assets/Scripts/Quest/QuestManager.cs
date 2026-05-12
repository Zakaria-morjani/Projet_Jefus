using UnityEngine;

//   1. Le joueur parle au PNJ → la quête s'active
//   2. Le joueur vainc le monstre cible → récompense +1 PA permanent
//   3. La quête ne peut pas être validée deux fois
public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("Configuration de la quête")]
    // Tag Unity du monstre à vaincre
    [SerializeField] private string targetMonsterTag = "Zombie";
    // Nombre de victoires nécessaires pour compléter la quête
    [SerializeField] private int killsRequired = 3;

    public bool QuestStarted  { get; private set; } = false;
    public bool QuestComplete { get; private set; } = false;

    // Compteur de victoires — affiché dans le dialogue du PNJ
    public int KillCount      { get; private set; } = 0;
    public int KillsRequired  => killsRequired;

    // Bonus PA permanent gagné — lu par GridCombatManager au début de chaque combat
    public int PermanentBonusPA { get; private set; } = 0;

    void Awake()
    {
        // Singleton : une seule instance, survit entre les scènes
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Appelé par NPCInteract quand le joueur clique sur "Interagir"
    public void StartQuest()
    {
        // on ne peut pas démarrer une quête déjà commencée ou terminée
        if (QuestStarted || QuestComplete) return;
        QuestStarted = true;
        Debug.Log($"[QuestManager] Quête démarrée : vaincre le {targetMonsterTag} !");
    }

    // Appelé par GridCombatManager après chaque victoire 
    public void OnMonsterKilled(string monsterTag)
    {
        // Ignorer si : quête pas commencée, déjà terminée, ou mauvais monstre
        if (!QuestStarted || QuestComplete) return;
        if (monsterTag != targetMonsterTag) return;

        KillCount++;
        Debug.Log($"[QuestManager] Monstre vaincu ({KillCount}/{killsRequired}).");

        // Quête complète seulement après killsRequired victoires
        if (KillCount >= killsRequired)
        {
            QuestComplete = true;
            PermanentBonusPA += 1;
            // Le son est joué dans NPCInteract quand le joueur revient voir le PNJ
            Debug.Log("[QuestManager] Quête terminée ! +1 PA permanent débloqué.");
        }
    }

    // Raccourci pour savoir si le monstre est la cible de la quête
    public bool IsTargetMonster(string tag) => tag == targetMonsterTag;
}