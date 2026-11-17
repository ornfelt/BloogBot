// Ported from BloogBot/BloogBot/AI/SharedStates/MoveToCorpseState.cs (.NET Framework 4.8 -> .NET 9). Replica - do not redesign.
using BloogBot.Game;
using BloogBot.Game.Objects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BloogBot.AI.SharedStates
{
    public class MoveToCorpseState : IBotState
    {
        const int resDistance = 30;

        readonly Stack<IBotState> botStates;
        readonly IDependencyContainer container;
        readonly LocalPlayer player;
        readonly StuckHelper stuckHelper;

        int stuckCount;

        bool initialized;
#if USE_CUSTOM_CHANGES
        private static bool s_HasReachedWpCloseToCorpse;

        int noPathCount;

        static readonly Random random = new Random();
#else
        Position startingPosition;
#endif
        Position spiritHealerPosition;

        public MoveToCorpseState(Stack<IBotState> botStates, IDependencyContainer container)
        {
            this.botStates = botStates;
            this.container = container;
            player = ObjectManager.Player;
            stuckHelper = new StuckHelper(botStates, container);
#if USE_CUSTOM_CHANGES
            s_HasReachedWpCloseToCorpse = false;
            stuckCount = 0;
            noPathCount = 0;
#endif
        }

        public void Update()
        {
            if (!player.InGhostForm)
            {
                if (player.IsAlive)
                {
                    player.StopAllMovement();
                    botStates.Pop();
                }
                return;
            }

            if (!initialized)
            {
                container.DisableTeleportChecker = false;
#if !USE_CUSTOM_CHANGES
                startingPosition = player.Position;
#endif
                spiritHealerPosition = ObjectManager.Units.FirstOrDefault(u => u.Name == "Spirit Healer")?.Position;
                initialized = true;
            }

#if USE_CUSTOM_CHANGES
            if (stuckHelper.CheckIfStuck())
                Console.WriteLine("stuckCount in MovetoCorpseState: " + stuckCount++);

            if (player.Position.DistanceTo2D(player.CorpsePosition) < 3 || !player.InGhostForm)
            {
                player.ForcedWpPath = new List<int>();
                player.StopAllMovement();
                botStates.Pop();
                return;
            }

            if (!s_HasReachedWpCloseToCorpse)
            {
                s_HasReachedWpCloseToCorpse = HasReachedWpCloseToCorpse();
                if (s_HasReachedWpCloseToCorpse)
                    Console.WriteLine("HasReachedWpCloseToCorpse!");
            }

            if (s_HasReachedWpCloseToCorpse)
            {
                var path = Navigation.CalculatePath(ObjectManager.MapId, player.Position, player.CorpsePosition, false);
                Position nextWaypoint;
                if (path.Length <= 1)
                {
                    // No path to the corpse. This fires constantly while swimming or falling, so
                    // only treat it as unreachable once it keeps failing - e.g. we fell into the
                    // void. The stuckCount teleport below cannot cover that case on its own:
                    // StuckHelper only counts ticks where we barely moved, and a bot that keeps
                    // drifting never advances it. Head for the corpse meanwhile, as before.
                    if (++noPathCount > 20)
                        TeleportToCorpse();

                    nextWaypoint = player.CorpsePosition;
                }
                else
                {
                    noPathCount = 0;
                    nextWaypoint = path[1];
                }

                player.MoveToward(nextWaypoint);
            }

            // Force teleport to corpse pos
            if (stuckCount > 40)
                TeleportToCorpse();
#else
            if (stuckCount == 10)
            {
                if (TryResurrectFromGraveyard())
                {
                    return;
                }

                player.StopAllMovement();
                DiscordClientWrapper.SendMessage($"{player.Name} is stuck in the MoveToCorpseState. Stopping.");

                while (botStates.Count > 0)
                {
                    botStates.Pop();
                }

                return;
            }

            if (stuckHelper.CheckIfStuck())
                stuckCount++;

            if (player.Position.DistanceTo2D(player.CorpsePosition) < 3)
            {
                player.StopAllMovement();
                botStates.Pop();
                return;
            }

            var path = Navigation.CalculatePath(ObjectManager.MapId, player.Position, player.CorpsePosition, false);
            Position nextWaypoint;
            if (path.Length <= 1)
            {
                if (player.Position.DistanceTo2D(startingPosition) < 10)
                {
                    // We can't reach the corpse. E.g. we fell into the void. Try using the spirit
                    // healer.
                    if (TryResurrectFromGraveyard())
                    {
                        return;
                    }
                }

                // We're likely temporarily stuck. Just proceed as normal.
                Logger.Log($"Problem building path for mapId \"{ObjectManager.MapId}\". Make sure the \"mmaps\" directory contains the required mmap and tile-files. Returning destination as next waypoint...");
                nextWaypoint = player.CorpsePosition;
            }
            else
            {
                var pathEnd = path[path.Length - 1];
                if (pathEnd.DistanceTo(player.CorpsePosition) > resDistance)
                {
                    // Partial path ends out of resurrection range; use the spirit healer instead.
                    if (TryResurrectFromGraveyard())
                    {
                        return;
                    }
                }

                // If the corpse is slightly off-mesh (3-30 yards from pathEnd, e.g. shallow water or
                // a ledge), DistanceTo2D(CorpsePosition) < 3 can never be reached; pop once at pathEnd
                // since we are already within RetrieveCorpseState's resurrection range.
                if (player.Position.DistanceTo2D(pathEnd) < 3 &&
                    player.Position.DistanceTo(player.CorpsePosition) <= resDistance)
                {
                    player.StopAllMovement();
                    botStates.Pop();
                    return;
                }

                nextWaypoint = path[1];
            }

            player.MoveToward(nextWaypoint);
#endif
        }

        bool TryResurrectFromGraveyard()
        {
            if (ObjectManager.Units.Any(u => u.Name == "Spirit Healer"))
            {
                player.StopAllMovement();
                botStates.Pop();
                botStates.Push(new ResurrectFromGraveyardState(botStates, container));
                return true;
            }

            if (spiritHealerPosition != null)
            {
                var returnPath = Navigation.CalculatePath(ObjectManager.MapId, player.Position, spiritHealerPosition, false);
                if (returnPath.Length > 1 && returnPath[returnPath.Length - 1].DistanceTo(spiritHealerPosition) <= resDistance)
                {
                    player.StopAllMovement();
                    botStates.Pop();
                    botStates.Push(new ResurrectFromGraveyardState(botStates, container));
                    botStates.Push(new MoveToPositionState(
                        botStates,
                        container,
                        spiritHealerPosition,
                        ignoreThreats: true,
                        deadline: Environment.TickCount + 5 * 60 * 1000));
                    return true;
                }
            }

            return false;
        }

#if USE_CUSTOM_CHANGES
        private void TeleportToCorpse()
        {
            player.LuaCall($"SendChatMessage('.go xyz {player.CorpsePosition.X.ToString().Replace(',', '.')}" +
                $" {player.CorpsePosition.Y.ToString().Replace(',', '.')}" +
                $" {player.CorpsePosition.Z.ToString().Replace(',', '.')}', 'GUILD', nil)");
        }

        // Try to move to corpse with a path based on WPs
        public bool HasReachedWpCloseToCorpse()
        {
            var hotspot = container.GetCurrentHotspot();
            var nearestWps = hotspot.Waypoints.OrderBy(w => player.Position.DistanceTo(w));
            var wpCloseToCorpse = hotspot.Waypoints.OrderBy(w => player.CorpsePosition.DistanceTo(w)).FirstOrDefault();
            var waypoint = nearestWps.FirstOrDefault();
            var currWp = player.CurrWpId == 0 ? waypoint : hotspot.Waypoints.Where(x => x.ID == player.CurrWpId).FirstOrDefault();

            // This should return true if last WP in forcedwppath is reached (WP close to corpse), or stuckCount > 20, or close to corpse
            if (player.Position.DistanceTo(wpCloseToCorpse) < 20 || stuckCount > 20
                || player.Position.DistanceTo2D(player.CorpsePosition) < 20)
                return true;

            if (player.ForcedWpPath.Count == 0 && currWp != wpCloseToCorpse)
            {
                player.ForcedWpPath = ForcedWpPathToCorpse(waypoint.ID, wpCloseToCorpse.ID);
                Console.WriteLine("New WP path (to corpse):");
                foreach (var wpInPath in player.ForcedWpPath)
                    Console.Write(wpInPath != player.ForcedWpPath[player.ForcedWpPath.Count - 1] ? wpInPath + " -> " : wpInPath + "\n\n");
            }
            else if (player.Position.DistanceTo(currWp) < 3)
            {
                // Set new WP
                currWp = hotspot.Waypoints.Where(x => x.ID == player.ForcedWpPath.First()).FirstOrDefault();
                player.ForcedWpPath.Remove(player.ForcedWpPath.First());
            }

            player.CurrWpId = currWp.ID;
            player.MoveToward(currWp);
            return false;
        }
        
        private List<int> ForcedWpPathToCorpse(int startId, int endId)
        {
            var hotspot = container.GetCurrentHotspot();
            var visited = new HashSet<int>();
            var queue = new Queue<List<int>>();
            queue.Enqueue(new List<int> { startId });
            List<int> currentPath = null;

            while (queue.Count > 0)
            {
                currentPath = queue.Dequeue();
                var currentId = currentPath[currentPath.Count - 1]; // Get the last element
                var currentWaypoint = hotspot.Waypoints.Where(x => x.ID == currentId).FirstOrDefault();

                // CurrWP should be close enough to corpse - return WP-based path to it
                if (currentId == endId)
                    return currentPath;

                // Search and enqueue links
                if (!visited.Contains(currentId))
                {
                    visited.Add(currentId);

                    string wpLinks = currentWaypoint.Links.Replace(":0", "");
                    if (wpLinks.EndsWith(" "))
                        wpLinks = wpLinks.Remove(wpLinks.Length - 1);
                    string[] linkSplit = wpLinks.Split(' ');

                    foreach (var linkWp in linkSplit)
                    {
                        int linkId = Int32.Parse(linkWp);
                        if (!visited.Contains(linkId))
                        {
                            var newPath = new List<int>(currentPath);
                            newPath.Add(linkId);
                            queue.Enqueue(newPath);
                        }
                    }
                }
            }
            return currentPath; // Return last currentPath set or null
        }
#endif
    }
}
