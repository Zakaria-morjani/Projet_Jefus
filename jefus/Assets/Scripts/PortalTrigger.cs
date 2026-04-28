using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PortalTrigger : MonoBehaviour
{
    [SerializeField] private string targetScene = "Map 2";

    // On garde une référence du compte à rebours pour pouvoir l'annuler
    private Coroutine teleportCoroutine;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Si le joueur entre dans la zone
        if (other.CompareTag("Player"))
        {
            // On lance le compte à rebours d'1 seconde
            teleportCoroutine = StartCoroutine(TeleportAfterDelay());
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        // Si le joueur sort de la zone avant la fin du temps
        if (other.CompareTag("Player"))
        {
            // On annule la téléportation
            if (teleportCoroutine != null)
            {
                StopCoroutine(teleportCoroutine);
            }
        }
    }

    // La Coroutine qui gère le minuteur
    private IEnumerator TeleportAfterDelay()
    {
        // 1. On attend 1 seconde exactement
        yield return new WaitForSeconds(1f);

        // 2. Le temps est écoulé, on charge la nouvelle scène
        SceneManager.LoadScene(targetScene);
    }
}