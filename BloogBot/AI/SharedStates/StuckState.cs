// Ported from BloogBot/BloogBot/AI/SharedStates/StuckState.cs (.NET Framework 4.8 -> .NET 9). Replica - do not redesign.
using BloogBot.Game;
using BloogBot.Game.Enums;
using BloogBot.Game.Objects;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace BloogBot.AI.SharedStates
{
    public class StuckState : IBotState
    {
        const int StuckTimeoutMs = 5000;

        static readonly Random random = new Random();

        readonly Stopwatch stopwatch = new Stopwatch();
        readonly Stack<IBotState> botStates;
        readonly IDependencyContainer container;
        readonly LocalPlayer player;
        readonly Position startingPosition;
        readonly int startTime = Environment.TickCount;

        State state = State.Stuck;

        public StuckState(Stack<IBotState> botStates, IDependencyContainer container)
        {
            this.botStates = botStates;
            this.container = container;
            player = ObjectManager.Player;
            startingPosition = player.Position;
        }

        public void Update()
        {
#if USE_CUSTOM_CHANGES
            var wpStuckCount = player.WpStuckCount+1;
            var posDistance = wpStuckCount < 5 || (player.InGhostForm && wpStuckCount > 10) ? 3 : random.Next(wpStuckCount, (wpStuckCount*20));
            var currWp = container.GetCurrentHotspot().Waypoints.Where(x => x.ID == player.CurrWpId).FirstOrDefault();
            var wpDistance = currWp == null ? 100 : player.Position.DistanceTo(currWp);

            if (player.Position.DistanceTo(startingPosition) > posDistance || player.IsInCombat 
                || wpDistance < 3
                || Environment.TickCount - startTime > StuckTimeoutMs)
#else
            if (player.Position.DistanceTo(startingPosition) > 3 ||
                Environment.TickCount - startTime > StuckTimeoutMs)
#endif
            {
                StopMovement();
                botStates.Pop();
                return;
            }

            if (state == State.Moving)
            {
#if USE_CUSTOM_CHANGES
                var moveTime = (100 * posDistance) / 3;
                if (stopwatch.ElapsedMilliseconds > moveTime)
#else
                if (stopwatch.ElapsedMilliseconds > 150)
#endif
                    state = State.Stuck;
                return;
            }

            var ran = random.Next(0, 4);
            state = State.Moving;
            stopwatch.Restart();
            StopMovement();

            if (ran == 0)
            {
                player.StartMovement(ControlBits.Front);
                player.StartMovement(ControlBits.StrafeLeft);
                player.Jump();
            }
            if (ran == 1)
            {
                player.StartMovement(ControlBits.Front);
                player.StartMovement(ControlBits.StrafeRight);
                player.Jump();
            }
            if (ran == 2)
            {
                player.StartMovement(ControlBits.Back);
                player.StartMovement(ControlBits.StrafeLeft);
                player.Jump();
            }
            if (ran == 3)
            {
                player.StartMovement(ControlBits.Back);
                player.StartMovement(ControlBits.StrafeRight);
                player.Jump();
            }
        }

        void StopMovement()
        {
            player.StopMovement(ControlBits.Front);
            player.StopMovement(ControlBits.Back);
            player.StopMovement(ControlBits.StrafeLeft);
            player.StopMovement(ControlBits.StrafeRight);
        }

        enum State
        {
            Stuck,
            Moving
        }
    }
}
