using UnityEngine;

namespace Boscis
{
    /// <summary>Something on show, that turns.</summary>
    public class Turning : MonoBehaviour { void Update() { transform.Rotate(0, Time.deltaTime * 40f, 0, Space.World); } }
}
