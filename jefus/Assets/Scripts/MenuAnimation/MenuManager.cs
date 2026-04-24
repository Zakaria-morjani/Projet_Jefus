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
        FindObjectOfType<AudioSource>().Stop();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Map");
    }

    public void QuitterClicked()
    {
        Application.Quit();
    }
}