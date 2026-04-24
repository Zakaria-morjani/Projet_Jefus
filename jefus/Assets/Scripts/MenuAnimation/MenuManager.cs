using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    public void JouerClicked()
    {
        SceneManager.LoadScene("Map");
    }

    public void QuitterClicked()
    {
        Application.Quit();
    }
}