using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    public TextMeshProUGUI turnTextPlayer;
    public TextMeshProUGUI turnTextEnemy;

    void Awake()
    {
        Instance = this;
        turnTextPlayer.gameObject.SetActive(false);
        turnTextEnemy.gameObject.SetActive(false);
    }

    public void ShowPlayerTurn()
    {
        turnTextEnemy.gameObject.SetActive(false);
        turnTextPlayer.gameObject.SetActive(true);
    }

    public void ShowEnemyTurn()
    {
        turnTextPlayer.gameObject.SetActive(false);
        turnTextEnemy.gameObject.SetActive(true);
    }

    public void HideTurn()
    {
        turnTextPlayer.gameObject.SetActive(false);
        turnTextEnemy.gameObject.SetActive(false);
    }
}