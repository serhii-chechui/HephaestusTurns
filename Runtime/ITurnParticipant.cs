namespace WTFGames.Hephaestus.Turns
{
    /// <summary>Anything that takes turns in a <see cref="TurnQueue"/>: the player, an enemy, an ally, a trap.</summary>
    public interface ITurnParticipant
    {
        /// <summary>Higher initiative acts earlier. Read when the order is (re)built.</summary>
        int Initiative { get; }

        /// <summary>Participants with the same id are on the same side.</summary>
        int TeamId { get; }

        /// <summary>False skips the participant's turn (stunned, busy, ...), but keeps it in the queue.</summary>
        bool CanAct { get; }

        /// <summary>True removes the participant from the queue (dead, fled, ...).</summary>
        bool IsDefeated { get; }
    }
}
