using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    public TextMeshProUGUI turnText;

    void Awake()
    {
        Instance = this;
    }

    public void ShowPlayerTurn()
    {
        turnText.text = "TOUR DU JOUEUR";
        turnText.gameObject.SetActive(true);
    }

    public void ShowEnemyTurn()
    {
        turnText.text = "TOUR DU MONSTRE";
        turnText.gameObject.SetActive(true);
    }

    public void HideTurn()
    {
        turnText.gameObject.SetActive(false);
    }
}