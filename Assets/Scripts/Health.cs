using System;
using UnityEngine;

namespace Yonkers
{
    public class Health : MonoBehaviour
    {
        public float max = 100f;
        public float current = 100f;
        public event Action Died;
        public event Action Damaged;
        bool dead;

        public float Fraction { get { return max <= 0f ? 0f : current / max; } }

        public void Init(float amount)
        {
            max = amount;
            current = amount;
            dead = false;
        }

        public void Damage(float amount)
        {
            if (dead || amount <= 0f) return;
            current -= amount;
            if (Damaged != null) Damaged();
            if (current > 0f) return;
            current = 0f;
            dead = true;
            if (Died != null) Died();
        }

        public void Heal(float amount)
        {
            if (dead || amount <= 0f) return;
            current = Mathf.Min(max, current + amount);
        }
    }
}
