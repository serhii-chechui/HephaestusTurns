using System.Collections.Generic;
using NUnit.Framework;

namespace WTFGames.Hephaestus.Turns.Tests
{
    public sealed class TurnQueueTests
    {
        private TestParticipant _player;
        private TestParticipant _rat;
        private TestParticipant _dog;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _player = new TestParticipant("player", 5, 0);
            _rat = new TestParticipant("rat", 8, 1);
            _dog = new TestParticipant("dog", 5, 1);
            _log = new List<string>();
        }

        private TurnQueue CreateQueue(TurnQueueSettings settings = null)
        {
            var queue = new TurnQueue(settings);
            queue.TurnStarted += OnTurnStarted;
            queue.TurnSkipped += OnTurnSkipped;
            queue.RoundStarted += OnRoundStarted;
            queue.CombatEnded += OnCombatEnded;
            return queue;
        }

        private void OnTurnStarted(TurnQueue queue, ITurnParticipant participant) => _log.Add(participant.ToString());

        private void OnTurnSkipped(TurnQueue queue, ITurnParticipant participant) => _log.Add("skip " + participant);

        private void OnRoundStarted(TurnQueue queue, int round) => _log.Add("round " + round);

        private void OnCombatEnded(TurnQueue queue, CombatEndReason reason) => _log.Add("end " + reason);

        [Test]
        public void Begin_OrdersByInitiative_TiesKeepJoinOrder()
        {
            var queue = CreateQueue();
            queue.Begin(new ITurnParticipant[] { _player, _rat, _dog });

            CollectionAssert.AreEqual(new ITurnParticipant[] { _rat, _player, _dog }, queue.Order);
            Assert.AreSame(_rat, queue.Current);
            Assert.AreEqual(1, queue.Round);
        }

        [Test]
        public void EndTurn_CyclesThroughRounds()
        {
            var queue = CreateQueue();
            queue.Begin(new ITurnParticipant[] { _player, _rat, _dog });
            queue.EndTurn();
            queue.EndTurn();
            queue.EndTurn();

            CollectionAssert.AreEqual(new[] { "round 1", "rat", "player", "dog", "round 2", "rat" }, _log);
        }

        [Test]
        public void EndTurn_ForAnotherParticipant_IsIgnored()
        {
            var queue = CreateQueue();
            queue.Begin(new ITurnParticipant[] { _player, _rat });

            Assert.IsFalse(queue.EndTurn(_player));
            Assert.AreSame(_rat, queue.Current);
        }

        [Test]
        public void ParticipantThatCannotAct_IsSkipped()
        {
            _player.CanAct = false;
            var queue = CreateQueue();
            queue.Begin(new ITurnParticipant[] { _player, _rat, _dog });
            queue.EndTurn();

            CollectionAssert.AreEqual(new[] { "round 1", "rat", "skip player", "dog" }, _log);
        }

        [Test]
        public void DefeatingLastEnemy_EndsCombat()
        {
            var queue = CreateQueue();
            queue.Begin(new ITurnParticipant[] { _player, _rat });
            queue.EndTurn();

            _rat.IsDefeated = true;
            queue.RemoveDefeated();

            Assert.IsFalse(queue.IsRunning);
            Assert.AreEqual("end OneTeamLeft", _log[_log.Count - 1]);
        }

        [Test]
        public void DefeatedParticipant_IsRemovedBetweenTurns()
        {
            var queue = CreateQueue();
            queue.Begin(new ITurnParticipant[] { _player, _rat, _dog });
            _dog.IsDefeated = true;
            queue.EndTurn();
            queue.EndTurn();

            CollectionAssert.AreEqual(new[] { "round 1", "rat", "player", "round 2", "rat" }, _log);
            Assert.AreEqual(2, queue.Order.Count);
        }

        [Test]
        public void EndTurn_FromTurnStartedHandler_DoesNotRecurse()
        {
            var queue = CreateQueue();
            queue.TurnStarted += EndEnemyTurnsImmediately;
            queue.Begin(new ITurnParticipant[] { _player, _rat, _dog });

            // Rat (AI) passes at once; the player gets the turn.
            Assert.AreSame(_player, queue.Current);
            queue.EndTurn();

            // Dog passes, round 2, rat passes, player again.
            Assert.AreSame(_player, queue.Current);
            Assert.AreEqual(2, queue.Round);
        }

        private void EndEnemyTurnsImmediately(TurnQueue queue, ITurnParticipant participant)
        {
            if (participant.TeamId == 1)
            {
                queue.EndTurn();
            }
        }

        [Test]
        public void NobodyCanAct_EndsCombat()
        {
            _player.CanAct = false;
            _rat.CanAct = false;
            var queue = CreateQueue();
            queue.Begin(new ITurnParticipant[] { _player, _rat });

            Assert.IsFalse(queue.IsRunning);
            Assert.AreEqual("end NoOneCanAct", _log[_log.Count - 1]);
        }

        [Test]
        public void Join_ActsAtTheEndOfTheRound()
        {
            var queue = CreateQueue();
            queue.Begin(new ITurnParticipant[] { _player, _rat });
            var ally = new TestParticipant("ally", 100, 0);
            queue.Join(ally);
            queue.EndTurn();
            queue.EndTurn();

            CollectionAssert.AreEqual(new[] { "round 1", "rat", "player", "ally" }, _log);
        }

        [Test]
        public void ResortEveryRound_AppliesNewInitiative()
        {
            var queue = CreateQueue(new TurnQueueSettings { orderMode = TurnOrderMode.ResortEveryRound });
            queue.Begin(new ITurnParticipant[] { _player, _rat });
            _player.Initiative = 20;
            queue.EndTurn();
            queue.EndTurn();

            Assert.AreSame(_player, queue.Current);
            Assert.AreEqual(2, queue.Round);
        }

        [Test]
        public void Leave_CurrentParticipant_PassesTheTurn()
        {
            var queue = CreateQueue();
            queue.Begin(new ITurnParticipant[] { _player, _rat, _dog });
            queue.Leave(_rat);

            Assert.AreSame(_player, queue.Current);
        }

        [Test]
        public void ActionPoints_SpendAndRefill()
        {
            var points = new ActionPoints(10);

            Assert.IsTrue(points.TrySpend(4));
            Assert.IsFalse(points.TrySpend(7));
            Assert.AreEqual(6, points.Current);

            points.Refill();
            Assert.AreEqual(10, points.Current);

            points.SetMax(3);
            Assert.AreEqual(3, points.Current);
        }
    }
}
