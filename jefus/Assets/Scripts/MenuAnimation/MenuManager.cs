using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject panelOptions;

    [Header("Audio")]
    public AudioSource musiqueMenu;
    public Slider volumeSlider;

    public void OnEnable()
    {
        Time.timeScale = 0;
    }

    void Start()
    {
        if (panelOptions != null) panelOptions.SetActive(false);
        if (musiqueMenu != null && volumeSlider != null)
        {
            volumeSlider.value = musiqueMenu.volume;
            volumeSlider.onValueChanged.AddListener(delegate { SetVolume(); });
        }
    }

    public void SetVolume()
    {
        if (musiqueMenu != null && volumeSlider != null)
            musiqueMenu.volume = volumeSlider.value;
    }

    public void JouerClicked()
    {
        if (musiqueMenu != null) musiqueMenu.Stop();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Map");
    }

    public void OuvrirOptions()
    {
        if (panelOptions != null) panelOptions.SetActive(true);
    }

    public void FermerOptions()
    {
        if (panelOptions != null) panelOptions.SetActive(false);
    }

    public void QuitterClicked()
    {
        Application.Quit();
    }
}