using UnityEngine;

namespace SporeSlop.Player
{
    [DisallowMultipleComponent]
    public class CreatureVitals : MonoBehaviour
    {
        [SerializeField, Min(1f)] float maxHealth = 100f;
        [SerializeField, Min(1f)] float maxSatiety = 100f;
        [SerializeField, Range(0f, 1f)] float startingSatietyFraction = 1f;
        [SerializeField, Min(0f)] float hungerPerSecond = 1f;
        [SerializeField, Min(0f)] float starvationDamagePerSecond = 5f;

        public float MaxHealth => maxHealth;
        public float MaxSatiety => maxSatiety;
        public float Health { get; private set; }
        public float Satiety { get; private set; }

        void Awake()
        {
            Health = maxHealth;
            Satiety = maxSatiety * startingSatietyFraction;
        }

        internal void ApplyDamage(float amount)
        {
            if (amount > 0f) Health = Mathf.Max(0f, Health - amount);
        }

        public void AdjustSatiety(float amount)
        {
            Satiety = Mathf.Clamp(Satiety + amount, 0f, maxSatiety);
        }

        void Update()
        {
            float seconds = Time.deltaTime;
            if (Satiety > 0f)
            {
                if (hungerPerSecond <= 0f)
                    return;

                float secondsUntilEmpty = Satiety / hungerPerSecond;
                AdjustSatiety(-hungerPerSecond * seconds);
                seconds -= secondsUntilEmpty;
                if (seconds <= 0f)
                    return;
            }

            ApplyDamage(starvationDamagePerSecond * seconds);
        }
    }
}
