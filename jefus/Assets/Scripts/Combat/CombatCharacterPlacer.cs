using UnityEngine;

[RequireComponent(typeof(GridCombatManager))]
public class CombatCharacterPlacer : MonoBehaviour
{
    private CombatGrid combatGrid;

    public void Init(CombatGrid grid) => combatGrid = grid;

    public void PlaceHero(GameObject heroObject)
    {
        if (!FindHeroCell(out Vector2Int cell)) return;
        PlaceCharacterOnCell(heroObject, combatGrid.CellToWorld(cell));
        heroObject.GetComponentInChildren<HeroVisual>()?.SetCurrentCell(cell);
        combatGrid.GetCell(cell)?.SetOccupied(true);
        Debug.Log($"Héros placé sur la case {cell}");
    }

    public void PlaceOpp(GameObject oppObject)
    {
        if (oppObject == null || !FindOppCell(out Vector2Int cell)) return;
        OppVisual vis    = oppObject.GetComponentInChildren<OppVisual>();
        Vector3 worldPos = combatGrid.CellToWorld(cell);
        if (vis != null) { vis.transform.position = worldPos; vis.SetCurrentCell(cell); }
        else oppObject.transform.position = worldPos;
        combatGrid.GetCell(cell)?.SetOccupied(true);
        Debug.Log($"Opp placé sur la case {cell}");
    }

    private bool FindHeroCell(out Vector2Int result)
    {
        result = Vector2Int.zero;
        for (int dx = 0; dx < combatGrid.Width; dx++)
            for (int dy = 0; dy < combatGrid.Height; dy++)
            {
                CombatCell c = combatGrid.GetCell(new Vector2Int(dx, dy));
                if (c != null && c.IsWalkable()) { result = new Vector2Int(dx, dy); return true; }
            }
        Debug.LogWarning("Aucune case libre pour le héros !");
        return false;
    }

    private bool FindOppCell(out Vector2Int result)
    {
        result = Vector2Int.zero;
        for (int dx = 0; dx <= 4; dx++)
            for (int dy = 0; dy <= 4; dy++)
            {
                Vector2Int c = new Vector2Int(combatGrid.Width - 3 - dx, combatGrid.Height - 3 - dy);
                CombatCell cell = combatGrid.GetCell(c);
                if (cell != null && cell.IsWalkable()) { result = c; return true; }
            }
        Debug.LogWarning("Aucune case libre pour l'opp !");
        return false;
    }

    private void PlaceCharacterOnCell(GameObject character, Vector3 worldPos)
    {
        character.transform.position = worldPos;
        SpriteRenderer sr = character.GetComponentInChildren<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        float pivotX = sr.sprite.pivot.x / sr.sprite.rect.width;
        float pivotY = sr.sprite.pivot.y / sr.sprite.rect.height;
        Vector2 size = sr.bounds.size;
        character.transform.position = worldPos - new Vector3((0.5f - pivotX) * size.x, (0.5f - pivotY) * size.y, 0);
    }
}
