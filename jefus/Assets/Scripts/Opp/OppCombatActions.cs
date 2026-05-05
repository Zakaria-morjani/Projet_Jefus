using System.Collections;
using UnityEngine;

/// <summary>Gère uniquement les attaques du monstre.</summary>
public class OppCombatActions : MonoBehaviour
{
    private OppVisual oppVisual;
    private HeroVisual heroVisual;
    private OppGridHelper gridHelper;

    void Awake()
    {
        oppVisual = GetComponent<OppVisual>() ?? GetComponentInChildren<OppVisual>();
        gridHelper = GetComponent<OppGridHelper>();
    }

    public void Init(HeroVisual hero) => heroVisual = hero;

    /// <summary>Attaque CAC tant qu'il reste des PA.</summary>
    public IEnumerator AttaquerCAC(int pa)
    {
        while (pa > 0 && heroVisual.health > 0)
        {
            if (!gridHelper.IsAtMelee(oppVisual.currentCell, heroVisual.currentCell)) break;
            oppVisual.PlayAttack();
            yield return new WaitForSeconds(0.55f);
            heroVisual.ReactToAttack(oppVisual.meleeDamage);
            pa--;
            yield return new WaitForSeconds(0.8f);
        }
    }

    /// <summary>Attaque à distance si le héros est à portée.</summary>
    public IEnumerator AttaquerDistance(int pa)
    {
        while (pa > 0 && heroVisual.health > 0)
        {
            if (!gridHelper.IsAtRange(oppVisual.currentCell,
                heroVisual.currentCell, oppVisual.rangedRange)) break;
            oppVisual.PlayAttack();
            yield return new WaitForSeconds(0.55f);
            heroVisual.ReactToAttack(oppVisual.rangedDamage);
            pa--;
            yield return new WaitForSeconds(0.8f);
        }
    }
}