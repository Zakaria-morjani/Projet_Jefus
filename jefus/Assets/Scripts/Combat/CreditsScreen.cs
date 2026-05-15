using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class CreditsScreen : MonoBehaviour
{
    public static void Show()
    {
        GameObject go = new GameObject("CreditsScreen");
        DontDestroyOnLoad(go);
        go.AddComponent<CreditsScreen>().StartCoroutine(
            go.GetComponent<CreditsScreen>().Run()
        );
    }

    private IEnumerator Run()
    {
        // ── Canvas plein écran par-dessus tout ───────────────────────────────
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // ── Fond noir plein écran ────────────────────────────────────────────
        GameObject bg = NewRect("BG", transform);
        bg.AddComponent<Image>().color = Color.black;
        Stretch(bg);

        // ── Musique (AudioSource indépendant de SoundManager) ───────────────
        AudioClip music = Resources.Load<AudioClip>("credit");
        if (music != null)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.clip = music;
            src.loop = true;
            src.volume = 0.75f;
            src.Play();
        }

        // ── Texte du générique ───────────────────────────────────────────────
        string txt =
            "\n\n\n\n\n\n\n\n" +

            "<size=110><color=#FFD700><b>✦  JEFUS  ✦</b></color></size>\n\n\n" +

            "<size=72><color=white><b>Félicitations !</b></color></size>\n\n" +
            "<size=44>Vous avez terminé\n" +
            "la démo de <b>Jefus</b>.</size>\n\n\n" +
            "<size=36><color=#AAAAAA><i>La suite arrive bientôt…</i></color></size>\n\n\n\n\n" +

            "<size=36><color=#333333>────────────────────────────────</color></size>\n\n\n" +

            "<size=40><color=#FFD700>UNE RÉALISATION DE</color></size>\n\n\n" +

            "<size=58><b>Fabrice Kouakou</b></size>\n\n" +
            "<size=58><b>Jeff Jean-François</b></size>\n\n" +
            "<size=58><b>Haitam Oudah</b></size>\n\n" +
            "<size=58><b>Joël Pavily</b></size>\n\n" +
            "<size=58><b>Zakaria Morjani</b></size>\n\n\n\n\n" +

            "<size=36><color=#333333>────────────────────────────────</color></size>\n\n\n" +

            "<size=36><color=#FFD700>CONCEPTION & GAME DESIGN</color></size>\n\n" +
            "<size=46>L'équipe Jefus</size>\n\n\n\n" +

            "<size=36><color=#FFD700>DÉVELOPPEMENT</color></size>\n\n" +
            "<size=46>L'équipe Jefus</size>\n\n\n\n" +

            "<size=36><color=#FFD700>ART & DIRECTION ARTISTIQUE</color></size>\n\n" +
            "<size=46>L'équipe Jefus</size>\n\n\n\n\n" +

            "<size=36><color=#333333>────────────────────────────────</color></size>\n\n\n" +

            "<size=40><color=white>Un grand merci à tous ceux\n" +
            "qui ont joué à cette démo.</color></size>\n\n\n" +
            "<size=36><color=#AAAAAA>Votre soutien nous motive\n" +
            "à continuer l'aventure.</color></size>\n\n\n\n\n" +

            "<size=64><color=white><b>Merci d'avoir joué !</b></color></size>\n\n\n\n" +

            "<size=30><color=#666666>© 2025 – Équipe Jefus\n" +
            "Tous droits réservés.</color></size>\n\n\n\n\n\n\n\n\n\n";

        float textHeight = 4200f;
        float scrollDuration = 35f;

        GameObject textObj = NewRect("Credits", bg.transform);
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = txt;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 44;
        tmp.color = Color.white;
        tmp.richText = true;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.1f, 0f);
        textRect.anchorMax = new Vector2(0.9f, 0f);
        textRect.pivot = new Vector2(0.5f, 0f);
        textRect.sizeDelta = new Vector2(0, textHeight);

        // ── Bouton "Passer" fixe en bas d'écran ─────────────────────────────
        GameObject btnGo = NewRect("BtnPasser", bg.transform);
        Image btnImg = btnGo.AddComponent<Image>();
        btnImg.color = new Color(0.08f, 0.08f, 0.08f, 0.9f);
        Button btn = btnGo.AddComponent<Button>();

        RectTransform btnRect = btnGo.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.5f, 0f);
        btnRect.anchorMax = new Vector2(0.5f, 0f);
        btnRect.pivot = new Vector2(0.5f, 0f);
        btnRect.sizeDelta = new Vector2(240, 65);
        btnRect.anchoredPosition = new Vector2(0, 40);

        GameObject lblGo = NewRect("Lbl", btnGo.transform);
        TextMeshProUGUI lbl = lblGo.AddComponent<TextMeshProUGUI>();
        lbl.text = "Passer";
        lbl.alignment = TextAlignmentOptions.Center;
        lbl.fontSize = 32;
        lbl.color = new Color(0.85f, 0.85f, 0.85f, 1f);
        Stretch(lblGo);

        bool skip = false;
        btn.onClick.AddListener(() => skip = true);

        // ── Défilement du bas vers le haut ──────────────────────────────────
        float startY = -(textHeight + 80f);
        float endY = 1150f;
        float elapsed = 0f;

        textRect.anchoredPosition = new Vector2(0f, startY);

        while (elapsed < scrollDuration && !skip)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / scrollDuration;
            textRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, endY, t));
            yield return null;
        }

        // ── Fondu final puis destruction ─────────────────────────────────────
        GameObject fadeGo = NewRect("Fade", bg.transform);
        Image fadeImg = fadeGo.AddComponent<Image>();
        fadeImg.color = new Color(0f, 0f, 0f, 0f);
        Stretch(fadeGo);
        fadeGo.transform.SetAsLastSibling();

        for (float f = 0f; f < 1f; f += Time.unscaledDeltaTime)
        {
            fadeImg.color = new Color(0f, 0f, 0f, f);
            yield return null;
        }

        // Détruire tous les objets DontDestroyOnLoad (singletons persistants)
        // pour repartir d'un état vraiment vierge
        var temp = new GameObject();
        DontDestroyOnLoad(temp);
        var ddolScene = temp.scene;
        Destroy(temp);
        foreach (var root in ddolScene.GetRootGameObjects())
            Destroy(root);

        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static GameObject NewRect(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        return go;
    }

    private static void Stretch(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
