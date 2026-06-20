using UnityEngine;

public class Mesa : MonoBehaviour
{
    // Intermediate points to walk through on the way from the entrance to this table.
    // Order matters: first element is the closest to the entrance, last is the closest to the table.
    // Leave empty if the table is reachable in a straight line from the entrance.
    public Transform[] waypoints;
}
