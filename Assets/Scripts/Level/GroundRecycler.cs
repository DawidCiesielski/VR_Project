using UnityEngine;

namespace EndlessRunner.Level
{
    /// <summary>Moves ground tiles that fell behind the player to the front of the track.</summary>
    public sealed class GroundRecycler : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Transform[] tiles;
        [SerializeField, Min(1f)] private float tileLength = 30f;

        private void Update()
        {
            if (player == null || tiles == null)
                return;

            float recycleZ = player.position.z - tileLength * 1.5f;
            float trackLength = tileLength * tiles.Length;

            foreach (Transform tile in tiles)
            {
                if (tile != null && tile.position.z < recycleZ)
                    tile.position += Vector3.forward * trackLength;
            }
        }
    }
}
