using System.Collections;
using UnityEngine;

public class Enemy : Entity
{
    private SpriteRenderer spriteRenderer;
    private Vector3 startPosition;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        startPosition = transform.position;
    }

    public override void StartTurn()
    {
        print("Tour du monstre");
        StartCoroutine(EnemyAction());
    }

    IEnumerator EnemyAction()
    {
        // 1. Flash en rouge pour signaler que l'ennemi agit
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.3f);
        spriteRenderer.color = Color.white;
        yield return new WaitForSeconds(0.3f);

        // 2. Se déplace d'une case vers la gauche
        Vector3 targetPos = transform.position + new Vector3(-1f, 0f, 0f);
        float elapsed = 0f;
        float duration = 0.5f;
        Vector3 origin = transform.position;

        while (elapsed < duration)
        {
            transform.position = Vector3.Lerp(origin, targetPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = targetPos;

        yield return new WaitForSeconds(0.3f);

        // 3. Tour terminé → repasse la main au joueur
        CombatManager.Instance.EndEnemyTurn();
    }
}