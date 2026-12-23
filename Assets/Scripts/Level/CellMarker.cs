
using UnityEngine;

public enum CellType { Obstacle, Goal, Spawn }

public class CellMarker : MonoBehaviour
{
    public CellType type = CellType.Obstacle;
    public Facing spawnFacing = Facing.North;

    public Vector2Int Cell =>
        new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.z));
}
