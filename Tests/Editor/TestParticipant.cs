namespace WTFGames.Hephaestus.Turns.Tests
{
    internal sealed class TestParticipant : ITurnParticipant
    {
        public TestParticipant(string name, int initiative, int teamId)
        {
            Name = name;
            Initiative = initiative;
            TeamId = teamId;
        }

        public string Name { get; }

        public int Initiative { get; set; }

        public int TeamId { get; }

        public bool CanAct { get; set; } = true;

        public bool IsDefeated { get; set; }

        public override string ToString() => Name;
    }
}
