using System;
using UnityEngine;

namespace WTFGames.Hephaestus.Turns
{
    /// <summary>Behaviour switches of a <see cref="TurnQueue"/>.</summary>
    [Serializable]
    public sealed class TurnQueueSettings
    {
        [Tooltip("When the order is sorted by initiative.")]
        public TurnOrderMode orderMode = TurnOrderMode.FixedAtStart;

        [Tooltip("End the combat automatically once only one team has participants left.")]
        public bool endWhenOneTeamLeft = true;
    }
}
