using UnityEngine;

/// <summary>
/// PNJ guide sur la map snow : indique le chemin vers le boss final via le labyrinthe.
/// </summary>
public class NPCGuide : MonoBehaviour
{
    [SerializeField] private GameObject heroObject;
    [SerializeField] private float interactRadius = 2.5f;
    [SerializeField] private string npcName = "Mystérieux Voyageur";

    private static readonly string[] dialoguePages = new string[]
    {
        "Ah, un aventurier courageux !\nTu cherches le boss final ?\nJe connais le chemin...",

        "Descends vers le bas de cette map\net dirige-toi vers la gauche.\nTu verras l'entrée du labyrinthe.",

        "Dans le labyrinthe, reste collé\nau mur de gauche à chaque\ncarrefour — c'est la règle d'or.",

        "Continue ainsi jusqu'au fond.\nUne porte t'attendra.\nDerrière elle... le boss final t'attend.\n\nBonne chance, aventurier !"
    };

    private bool isNear;
    private bool dialogueOpen;
    private int currentPage;

    private void Start()
    {
        if (heroObject == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) heroObject = found;
        }
    }

    private void Update()
    {
        if (heroObject == null) return;
        isNear = Vector2.Distance(transform.position, heroObject.transform.position) <= interactRadius;
        if (!isNear)
        {
            dialogueOpen = false;
            currentPage  = 0;
        }
    }

    private void OnGUI()
    {
        if (!isNear) return;

        if (!dialogueOpen)
        {
            if (GUI.Button(new Rect(10, Screen.height - 60, 150, 40), "Parler"))
            {
                dialogueOpen = true;
                currentPage  = 0;
            }
            return;
        }

        Rect box      = CenteredRect(440f, 230f);
        Rect btnLeft  = new Rect(box.x + 20,              box.y + box.height - 55, 160, 40);
        Rect btnRight = new Rect(box.x + box.width - 180, box.y + box.height - 55, 160, 40);

        GUI.Box(box, npcName);
        GUI.Label(new Rect(box.x + 20, box.y + 40, box.width - 40, box.height - 100),
                  dialoguePages[currentPage]);

        bool isLastPage = currentPage >= dialoguePages.Length - 1;

        if (!isLastPage)
        {
            if (GUI.Button(btnLeft, "Suivant")) currentPage++;
        }

        if (GUI.Button(btnRight, isLastPage ? "Fermer" : "Fermer"))
        {
            dialogueOpen = false;
            currentPage  = 0;
        }
    }

    private Rect CenteredRect(float w, float h) =>
        new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
}
