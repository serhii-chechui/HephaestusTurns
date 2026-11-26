namespace WTFGames.Hephaestus.Turns
{
    /// <summary>When the turn order is sorted by initiative.</summary>
    public enum TurnOrderMode
    {
        /// <summary>Sorted once when combat begins; participants who join later act at the end of the order.</summary>
        FixedAtStart = 0,

        /// <summary>Sorted again at the start of every round, so initiative changes take effect next round.</summary>
        ResortEveryRound = 1
    }
}
