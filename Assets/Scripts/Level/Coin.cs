using System;
using UnityEngine;

namespace EndlessRunner.Level
{
    /// <summary>Collectible picked up through a trigger collider on this object or its children.</summary>
    public sealed class Coin : MonoBehaviour
    {
        [SerializeField, Min(1)] private int value = 10;
        [SerializeField] private float spinSpeed = 180f;

        private Action<Coin> collected;
        private bool isCollected;

        public void Initialize(Action<Coin> onCollected)
        {
            collected = onCollected;
            isCollected = false;
        }

        public bool TryCollect(out int coinValue)
        {
            coinValue = value;
            if (isCollected)
                return false;

            isCollected = true;
            collected?.Invoke(this);
            return true;
        }

        private void Update() => transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }
}
