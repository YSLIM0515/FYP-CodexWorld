using UnityEngine;

public class LevelDefinition : MonoBehaviour
{
    public string levelName = "New Level";
    public string regionTitle = "Sequence Valley";
    public string story = "";
     public string hint = "";
    public bool allowLoops;
    public bool allowConditionals;
    public int optimalTokens = 10;
    public Color cameraBackground = new Color(0.07f, 0.12f, 0.09f);

    static Vector2Int CellOf(Transform t) =>
        new Vector2Int(Mathf.RoundToInt(t.position.x), Mathf.RoundToInt(t.position.z));

    // Builds the logical grid the interpreter runs against by scanning children
    public GridState BuildGridState(out Vector2Int start, out Facing startFacing)
    {
        var state = new GridState();
        start = Vector2Int.zero;
        startFacing = Facing.North;

        // Grid bounds come from the ground tiles 
        var tiles = transform.Find("Tiles");
        var boundsSource = tiles != null ? tiles : transform;
        int maxX = 0, maxY = 0;
        foreach (Transform child in boundsSource)
        {
            var cell = CellOf(child);
            if (cell.x > maxX) maxX = cell.x;
            if (cell.y > maxY) maxY = cell.y;
        }
        state.Width = maxX + 1;
        state.Height = maxY + 1;

        foreach (var marker in GetComponentsInChildren<CellMarker>(true))
        {
            switch (marker.type)
            {
                case CellType.Obstacle:
                    state.Obstacles.Add(marker.Cell);
                    break;
                case CellType.Goal:
                    state.GoalPosition = marker.Cell;
                    break;
                case CellType.Spawn:
                    start = marker.Cell;
                    startFacing = marker.spawnFacing;
                    break;
            }
        }

        state.Position = start;
        state.Facing = startFacing;
        return state;
    }
}
