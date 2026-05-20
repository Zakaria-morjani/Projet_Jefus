using UnityEngine;
using TMPro;

public class TitleColorCycle : MonoBehaviour
{
    private Transform tittle;
    private TextMeshProUGUI titleText;
    private float timer = 0f;
    private bool anime = true;
    private float fontSizeDepart = 0f;
    private float fontSizeFin = 117.62f;

    void Start()
    {
        tittle = transform.Find("Tittle");
        titleText = tittle.GetComponentInChildren<TextMeshProUGUI>();
        titleText.fontSize = 0f;
    }

    void Update()
    {
        if (titleText == null) return;

        if (anime)
        {
            timer += Time.deltaTime * 2f;
            titleText.fontSize = Mathf.Lerp(fontSizeDepart, fontSizeFin, timer);
            if (timer >= 1f)
            {
                titleText.fontSize = fontSizeFin;
                anime = false;
            }
        }
    }
}