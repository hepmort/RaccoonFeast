using UnityEngine;

namespace RaccoonFeast
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class NoiseOnCollision : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private LootItem lootItem;
        [SerializeField] private Carryable carryable;

        [Header("Collision Noise")]
        [SerializeField] private float minRelativeVelocity = 2.5f;
        [SerializeField] private float cooldown = 0.25f;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private float lastNoiseTime;

        private void Reset()
        {
            lootItem = GetComponent<LootItem>();
            carryable = GetComponent<Carryable>();
        }

        private void Awake()
        {
            if (lootItem == null)
                lootItem = GetComponent<LootItem>();

            if (carryable == null)
                carryable = GetComponent<Carryable>();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryMakeCollisionNoise(collision);
        }

        private void TryMakeCollisionNoise(Collision2D collision)
        {
            if (NoiseManager.Instance == null)
                return;

            if (carryable != null && carryable.IsCarried)
                return;

            if (Time.time < lastNoiseTime + cooldown)
                return;

            float relativeVelocity = collision.relativeVelocity.magnitude;

            if (relativeVelocity < minRelativeVelocity)
                return;

            float baseNoise = lootItem != null ? lootItem.NoiseOnHardCollision : 8f;
            float velocityMultiplier = Mathf.InverseLerp(minRelativeVelocity, minRelativeVelocity * 3f, relativeVelocity);
            float finalNoise = Mathf.Lerp(baseNoise * 0.5f, baseNoise, velocityMultiplier);

            lastNoiseTime = Time.time;

            Vector2 noisePosition = transform.position;

            if (collision.contactCount > 0)
                noisePosition = collision.GetContact(0).point;

            NoiseManager.Instance.AddNoise(finalNoise, noisePosition);
            if (debugLogs)
            {
                Debug.Log(
                    $"[NoiseOnCollision] {name} collision noise +{finalNoise:0} | Velocity: {relativeVelocity:0.00}",
                    this
                );
            }
        }
    }
}