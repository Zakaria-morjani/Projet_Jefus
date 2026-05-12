using System.Collections;
using UnityEngine;

public class RangedProjectile : MonoBehaviour
{
    public float speed = 8f;

    private Transform target;
    private System.Action onHitCallback;
    private ParticleSystem ps;
    private bool hasHit = false;

    // false = projectile du héros → cible l'opp/boss actif
    // true  = projectile de l'opp/boss → cible le héros
    public void Init(bool aimAtHero, System.Action onHit)
    {
        onHitCallback = onHit;

        if (aimAtHero)
        {
            HeroVisual hero = Object.FindFirstObjectByType<HeroVisual>();
            target = hero != null ? hero.transform : null;
        }
        else
        {
            GameObject oppObj = GridCombatManager.Instance?.CurrentOppObject;
            if (oppObj != null)
            {
                OppVisual opp = oppObj.GetComponentInChildren<OppVisual>();
                BossOppVisual boss = oppObj.GetComponentInChildren<BossOppVisual>();
                target = opp != null ? opp.transform : (boss != null ? boss.transform : null);
            }
        }

        if (target == null)
            StartCoroutine(DestroyImmediate());
    }

    void Start()
    {
        ps = GetComponent<ParticleSystem>();
    }

    void Update()
    {
        if (target == null || hasHit) return;

        transform.position = Vector3.MoveTowards(
            transform.position,
            target.position,
            speed * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, target.position) < 0.15f)
            StartCoroutine(OnHit());
    }

    private IEnumerator OnHit()
    {
        hasHit = true;
        onHitCallback?.Invoke();

        if (ps != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            yield return new WaitForSeconds(ps.main.startLifetime.constantMax);
        }

        Destroy(gameObject);
    }

    private IEnumerator DestroyImmediate()
    {
        yield return null;
        Destroy(gameObject);
    }
}
