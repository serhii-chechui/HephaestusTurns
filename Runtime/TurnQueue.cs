using System;
using System.Collections.Generic;

namespace WTFGames.Hephaestus.Turns
{
    /// <summary>
    /// Runs turn-based combat: orders participants by initiative, hands the turn to one participant at a time and
    /// counts rounds. Whoever controls the current participant (player input, AI) calls <see cref="EndTurn()"/>
    /// when it is done. Calling <see cref="EndTurn()"/> from inside an event handler is safe: the queue advances
    /// iteratively, not recursively.
    /// </summary>
    public sealed class TurnQueue
    {
        private readonly List<ITurnParticipant> _order = new List<ITurnParticipant>();
        private readonly List<ITurnParticipant> _sortBuffer = new List<ITurnParticipant>();
        private readonly HashSet<int> _teams = new HashSet<int>();
        private readonly Comparison<ITurnParticipant> _tieBreaker;

        private int _index = -1;
        private bool _advancePending;
        private bool _advancing;

        /// <param name="settings">Behaviour switches; defaults are used when null.</param>
        /// <param name="tieBreaker">
        /// Orders participants with equal initiative (negative = first argument acts earlier). When null, ties keep
        /// the order in which participants were added.
        /// </param>
        public TurnQueue(TurnQueueSettings settings = null, Comparison<ITurnParticipant> tieBreaker = null)
        {
            Settings = settings ?? new TurnQueueSettings();
            _tieBreaker = tieBreaker;
        }

        /// <summary>Raised by <see cref="Begin"/> before the first turn.</summary>
        public event Action<TurnQueue> CombatStarted;

        /// <summary>Raised when combat stops, with the reason.</summary>
        public event Action<TurnQueue, CombatEndReason> CombatEnded;

        /// <summary>Raised at the start of every round (1, 2, ...), before its first turn.</summary>
        public event Action<TurnQueue, int> RoundStarted;

        /// <summary>Raised when a participant gets the turn.</summary>
        public event Action<TurnQueue, ITurnParticipant> TurnStarted;

        /// <summary>Raised when the current participant's turn ends.</summary>
        public event Action<TurnQueue, ITurnParticipant> TurnEnded;

        /// <summary>
        /// Raised instead of <see cref="TurnStarted"/> for a participant whose <see cref="ITurnParticipant.CanAct"/>
        /// is false, so per-turn effects (a stun counting down) can still tick.
        /// </summary>
        public event Action<TurnQueue, ITurnParticipant> TurnSkipped;

        /// <summary>Raised when participants join, leave or are re-sorted.</summary>
        public event Action<TurnQueue> OrderChanged;

        public TurnQueueSettings Settings { get; }

        public bool IsRunning { get; private set; }

        /// <summary>Current round, starting at 1; 0 before the first round.</summary>
        public int Round { get; private set; }

        /// <summary>The participant whose turn it is, or null.</summary>
        public ITurnParticipant Current { get; private set; }

        /// <summary>Position of <see cref="Current"/> in <see cref="Order"/>, or -1.</summary>
        public int CurrentIndex => Current != null ? _index : -1;

        /// <summary>This round's turn order.</summary>
        public IReadOnlyList<ITurnParticipant> Order => _order;

        /// <summary>Starts combat with <paramref name="participants"/> and gives the turn to the first one.</summary>
        public void Begin(IEnumerable<ITurnParticipant> participants)
        {
            if (IsRunning)
            {
                throw new InvalidOperationException("Combat is already running; call End first.");
            }

            if (participants == null)
            {
                throw new ArgumentNullException(nameof(participants));
            }

            _order.Clear();
            foreach (var participant in participants)
            {
                if (participant != null && !participant.IsDefeated && !_order.Contains(participant))
                {
                    _order.Add(participant);
                }
            }

            SortOrder();
            IsRunning = true;
            Round = 0;
            _index = -1;
            Current = null;

            CombatStarted?.Invoke(this);
            OrderChanged?.Invoke(this);
            if (!IsRunning || CheckEnd())
            {
                return;
            }

            RequestAdvance();
        }

        /// <summary>Adds a participant to a running combat. It acts after everyone already in this round's order.</summary>
        public void Join(ITurnParticipant participant)
        {
            if (!IsRunning || participant == null || participant.IsDefeated || _order.Contains(participant))
            {
                return;
            }

            _order.Add(participant);
            OrderChanged?.Invoke(this);
        }

        /// <summary>Removes a participant. If it was its turn, the turn passes on without <see cref="TurnEnded"/>.</summary>
        public void Leave(ITurnParticipant participant)
        {
            var position = _order.IndexOf(participant);
            if (!IsRunning || position < 0)
            {
                return;
            }

            var wasCurrent = participant == Current;
            _order.RemoveAt(position);
            if (position <= _index)
            {
                _index--;
            }

            if (wasCurrent)
            {
                Current = null;
            }

            OrderChanged?.Invoke(this);
            if (CheckEnd())
            {
                return;
            }

            if (wasCurrent)
            {
                RequestAdvance();
            }
        }

        /// <summary>
        /// Removes defeated participants and ends combat if a side has won. Call after anything that can defeat a
        /// participant (an attack); the queue also does this between turns.
        /// </summary>
        public void RemoveDefeated()
        {
            if (!IsRunning)
            {
                return;
            }

            for (var i = _order.Count - 1; i >= 0; i--)
            {
                var participant = _order[i];
                if (participant.IsDefeated && participant != Current)
                {
                    Leave(participant);
                    if (!IsRunning)
                    {
                        return;
                    }
                }
            }

            CheckEnd();
        }

        /// <summary>Ends the current participant's turn and starts the next one.</summary>
        public bool EndTurn()
        {
            if (!IsRunning || Current == null)
            {
                return false;
            }

            RequestAdvance();
            return true;
        }

        /// <summary>Ends the turn only if it belongs to <paramref name="participant"/>.</summary>
        public bool EndTurn(ITurnParticipant participant) => participant != null && participant == Current && EndTurn();

        /// <summary>Stops combat.</summary>
        public void End() => End(CombatEndReason.Manual);

        private void End(CombatEndReason reason)
        {
            if (!IsRunning)
            {
                return;
            }

            IsRunning = false;
            Current = null;
            _index = -1;
            _advancePending = false;
            CombatEnded?.Invoke(this, reason);
        }

        private void RequestAdvance()
        {
            _advancePending = true;
            if (_advancing)
            {
                return;
            }

            _advancing = true;
            try
            {
                while (_advancePending && IsRunning)
                {
                    _advancePending = false;
                    StepToNextTurn();
                }
            }
            finally
            {
                _advancing = false;
            }
        }

        private void StepToNextTurn()
        {
            if (Current != null)
            {
                var finished = Current;
                Current = null;
                TurnEnded?.Invoke(this, finished);
                if (!IsRunning)
                {
                    return;
                }
            }

            RemoveDefeated();
            if (!IsRunning || CheckEnd())
            {
                return;
            }

            var skippedInARow = 0;
            while (IsRunning)
            {
                _index++;
                if (Round == 0 || _index >= _order.Count)
                {
                    StartRound();
                    if (!IsRunning)
                    {
                        return;
                    }
                }

                var participant = _order[_index];
                if (participant.IsDefeated)
                {
                    Leave(participant);
                    continue;
                }

                if (!participant.CanAct)
                {
                    TurnSkipped?.Invoke(this, participant);
                    if (++skippedInARow >= _order.Count)
                    {
                        End(CombatEndReason.NoOneCanAct);
                        return;
                    }

                    continue;
                }

                Current = participant;
                TurnStarted?.Invoke(this, participant);
                return;
            }
        }

        private void StartRound()
        {
            Round++;
            if (Round > 1 && Settings.orderMode == TurnOrderMode.ResortEveryRound)
            {
                SortOrder();
                OrderChanged?.Invoke(this);
            }

            _index = 0;
            RoundStarted?.Invoke(this, Round);
        }

        /// <returns>True when combat was ended.</returns>
        private bool CheckEnd()
        {
            if (!IsRunning)
            {
                return true;
            }

            if (_order.Count == 0)
            {
                End(CombatEndReason.OneTeamLeft);
                return true;
            }

            if (!Settings.endWhenOneTeamLeft)
            {
                return false;
            }

            _teams.Clear();
            foreach (var participant in _order)
            {
                if (!participant.IsDefeated)
                {
                    _teams.Add(participant.TeamId);
                }
            }

            if (_teams.Count > 1)
            {
                return false;
            }

            End(CombatEndReason.OneTeamLeft);
            return true;
        }

        // Stable sort: initiative (descending), then the tie-breaker, then the current order.
        private void SortOrder()
        {
            _sortBuffer.Clear();
            _sortBuffer.AddRange(_order);
            _order.Sort(Compare);

            int Compare(ITurnParticipant a, ITurnParticipant b)
            {
                var byInitiative = b.Initiative.CompareTo(a.Initiative);
                if (byInitiative != 0)
                {
                    return byInitiative;
                }

                var byTieBreaker = _tieBreaker?.Invoke(a, b) ?? 0;
                return byTieBreaker != 0 ? byTieBreaker : _sortBuffer.IndexOf(a).CompareTo(_sortBuffer.IndexOf(b));
            }
        }
    }
}
