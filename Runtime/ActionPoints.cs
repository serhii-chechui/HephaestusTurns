using System;

namespace WTFGames.Hephaestus.Turns
{
    /// <summary>A per-turn budget (action points, movement points, ...) that is spent during a turn and refilled.</summary>
    public sealed class ActionPoints
    {
        public ActionPoints(int max)
        {
            Max = Math.Max(0, max);
            Current = Max;
        }

        /// <summary>Raised whenever <see cref="Current"/> or <see cref="Max"/> changes.</summary>
        public event Action<ActionPoints> Changed;

        public int Max { get; private set; }

        public int Current { get; private set; }

        public bool CanSpend(int amount) => amount >= 0 && amount <= Current;

        /// <summary>Spends <paramref name="amount"/> if there is enough; otherwise changes nothing.</summary>
        public bool TrySpend(int amount)
        {
            if (!CanSpend(amount))
            {
                return false;
            }

            if (amount > 0)
            {
                Current -= amount;
                Changed?.Invoke(this);
            }

            return true;
        }

        /// <summary>Restores the budget to <see cref="Max"/>, usually at the start of the owner's turn.</summary>
        public void Refill() => Set(Max, Max);

        /// <summary>Sets a new maximum; <see cref="Current"/> is clamped to it.</summary>
        public void SetMax(int max)
        {
            max = Math.Max(0, max);
            Set(max, Math.Min(Current, max));
        }

        private void Set(int max, int current)
        {
            if (max == Max && current == Current)
            {
                return;
            }

            Max = max;
            Current = current;
            Changed?.Invoke(this);
        }
    }
}
