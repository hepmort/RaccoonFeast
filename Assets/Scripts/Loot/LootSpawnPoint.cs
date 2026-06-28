using UnityEngine;

namespace RaccoonFeast
{
    public class LootSpawnPoint : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool allowRequiredLoot = true;
        [SerializeField] private bool allowExtraLoot = true;

        public bool AllowRequiredLoot => allowRequiredLoot;
        public bool AllowExtraLoot => allowExtraLoot;

        private void OnDrawGizmos()
        {
            Gizmos.color = allowRequiredLoot ? Color.green : Color.gray;
            Gizmos.DrawWireSphere(transform.position, 0.18f);

            Gizmos.color = allowExtraLoot ? Color.yellow : Color.gray;
            Gizmos.DrawWireCube(transform.position, Vector3.one * 0.25f);
        }
    }
}