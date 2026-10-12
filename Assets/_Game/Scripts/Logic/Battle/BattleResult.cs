using System.Collections.Generic;

namespace Game.Logic
{
    public sealed class BattleResult
    {
        public List<BattleEvent> Events { get; }
        public BattleOutcome Winner { get; }
        public int Turns { get; }
        public IReadOnlyList<BattleUnitSnapshot> StartA { get; }
        public IReadOnlyList<BattleUnitSnapshot> StartB { get; }

        public BattleResult(List<BattleEvent> events, BattleOutcome winner, int turns,
            IReadOnlyList<BattleUnitSnapshot> startA, IReadOnlyList<BattleUnitSnapshot> startB)
        {
            Events = events;
            Winner = winner;
            Turns = turns;
            StartA = startA;
            StartB = startB;
        }
    }
}
