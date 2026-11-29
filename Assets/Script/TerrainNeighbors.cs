using UnityEngine;
using UnityEngine.TerrainUtils;

namespace WarThunderClone
{
    internal sealed class TerrainNeighbors : MonoBehaviour
    {
        private void Start() => TerrainUtility.AutoConnect();
    }
}