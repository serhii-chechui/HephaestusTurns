namespace WTFGames.Hephaestus.Turns
{
    /// <summary>Why a <see cref="TurnQueue"/> stopped.</summary>
    public enum CombatEndReason
    {
        /// <summary><see cref="TurnQueue.End"/> was called.</summary>
        Manual = 0,

        /// <summary>Only one team (or nobody) has participants left.</summary>
        OneTeamLeft = 1,

        /// <summary>A whole round passed in which no participant could act.</summary>
        NoOneCanAct = 2
    }
}
