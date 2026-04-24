using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    public void OnEnable()
    {
        Time.timeScale = 0;
    }

    public void JouerClicked()
    {
        SceneManager.LoadScene("Map");
        Time.timeScale = 1f;
    }

    public void QuitterClicked()
    {
        Application.Quit();
    }
}