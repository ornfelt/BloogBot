// Ported from BloogBot/BloogBot/AI/SharedStates/CombatStateBase.cs (.NET Framework 4.8 -> .NET 9). Replica - do not redesign.
using BloogBot.Game;
using BloogBot.Game.Enums;
using BloogBot.Game.Objects;
// 'using BloogBot.Properties;' dropped: Properties/Resources.resx and Properties/Settings.settings
// are not carried across to the SDK-style project (nothing in the tree reads them), so the
// generated BloogBot.Properties namespace does not exist. Nothing in this file used it.
using System;
using System.Collections.Generic;
using System.Linq;

namespace BloogBot.AI.SharedStates
{
    public abstract class CombatStateBase : SpellCastingStateBase
    {
        const string FacingErrorMessage = "You are facing the wrong way!";
        const string LosErrorMessage = "Target not in line of sight";
        const string BattleStance = "Battle Stance";

        readonly Stack<IBotState> botStates;
        readonly IDependencyContainer container;
        readonly int desiredRange;
        readonly LocalPlayer player;
        readonly WoWUnit target;
        readonly bool loot;
#if !USE_CUSTOM_CHANGES
        // Upstream 57857d2. Kept out of the custom build: in combat the pushed StuckState pops at
        // once (it bails on IsInCombat), and each push/pop resets Bot's state timer, which kept the
        // fork's 3-minute stuck-in-combat teleport from ever firing while bumping WpStuckCount.
        readonly StuckHelper stuckHelper;
#endif

        bool backpedaling;
        int backpedalStartTime;
        bool noLos;
        int noLosStartTime;

        int lowestTargetHealth;
        int lastDamageTime;
        int? targetSelectStartTime;

#if USE_CUSTOM_CHANGES
        private int loopTimer;
        private int lastTargetHealth;

        static readonly Random random = new Random();
#endif

        public CombatStateBase(
            Stack<IBotState> botStates,
            IDependencyContainer container,
            WoWUnit target,
            int desiredRange,
            bool loot = true) : base(ObjectManager.Player, target)
        {
            player = ObjectManager.Player;
            this.target = target;
            player.Target = target;

            this.botStates = botStates;
            this.container = container;
            this.desiredRange = desiredRange;
            this.loot = loot;

            lowestTargetHealth = target.Health;
            lastDamageTime = Environment.TickCount;

            WoWEventHandler.OnErrorMessage += OnErrorMessageCallback;

#if !USE_CUSTOM_CHANGES
            stuckHelper = new StuckHelper(botStates, container);
#endif

#if USE_CUSTOM_CHANGES
            loopTimer = 0;
#endif
        }

        public bool Update()
        {
#if USE_CUSTOM_CHANGES
            if (player.DeathsAtWp > 2 && player.CurrWpId != 0)
            {
                // Select new waypoint based on links
                var hotspot = container.GetCurrentHotspot();
                // POTENTIAL BUG FOUND: FirstOrDefault can return null when player.CurrWpId is not in the
                //   current hotspot's waypoints, and waypoint.Links is dereferenced on the next line;
                //   likewise an empty Links string makes Int32.Parse(linkSplit[randLink]) throw a
                //   FormatException, and linkWp can be null at the Console.WriteLine below. Any of the
                //   three throws out of Update() on the bot's main loop.
                //   Original: BloogBot/BloogBot/AI/SharedStates/CombatStateBase.cs:70
                //   Ported as-is - behavior matches .NET Framework BloogBot.
                var waypoint = hotspot.Waypoints.Where(x => x.ID == player.CurrWpId).FirstOrDefault();
                string wpLinks = waypoint.Links.Replace(":0", "");
                if (wpLinks.EndsWith(" "))
                    wpLinks = wpLinks.Remove(wpLinks.Length - 1);
                string[] linkSplit = wpLinks.Split(' ');
                int randLink = random.Next() % linkSplit.Length;
                var linkWp = hotspot.Waypoints.Where(x => x.ID == Int32.Parse(linkSplit[randLink])).FirstOrDefault();

                Console.WriteLine($"Forcing teleport to linked WP: {linkWp.ID} after release due to deathcount > 2");
                player.LuaCall($"SendChatMessage('.npcb wp go {linkWp.ID}')");
                player.DeathsAtWp = 0;
            }
#endif

            // melee classes occasionally end up in a weird state where they are too close to hit the mob,
            // so we backpedal a bit to correct the position
            if (backpedaling && Environment.TickCount - backpedalStartTime > 500)
            {
                player.StopMovement(ControlBits.Back);
                backpedaling = false;
            }
            if (backpedaling)
                return true;

            // the server-side los check is broken on Kronos, so we have to rely on an error message on the client.
            // when we see it, move toward the unit a bit to correct the position.
            if (noLos && Environment.TickCount - noLosStartTime > 1000)
            {
                player.StopMovement(ControlBits.Front);
                noLos = false;
            }

#if USE_CUSTOM_CHANGES
            if (loopTimer == 0)
                lastTargetHealth = target.Health;
            loopTimer++;
            if (loopTimer > 150)
            {
                if (target.Health == lastTargetHealth)
                {
                    var ran = random.Next(0, 4);
                    if (ran == 0 && loopTimer < 160)
                    {
                        player.StartMovement(ControlBits.Back);
                        player.StartMovement(ControlBits.StrafeLeft);
                        player.Jump();
                    }
                    else if (ran == 1 && loopTimer < 160)
                    {
                        player.StartMovement(ControlBits.Back);
                        player.StartMovement(ControlBits.StrafeRight);
                        player.Jump();
                    }
                    else
                    {
                        player.StopAllMovement();
                        var nextWaypoint = Navigation.GetNextWaypoint(ObjectManager.MapId, player.Position, target.Position, false);
                        player.MoveToward(nextWaypoint);
                    }
                    if (loopTimer > 200)
                        loopTimer = 0;
                    return true;
                }
            }
#endif

            if (noLos)
            {
                var nextWaypoint = Navigation.GetNextWaypoint(ObjectManager.MapId, player.Position, target.Position, false);
                player.MoveToward(nextWaypoint);
                return true;
            }

            var currentHealth = target.Health;
            if (currentHealth < lowestTargetHealth)
            {
                lowestTargetHealth = currentHealth;
                lastDamageTime = Environment.TickCount;
            }

            // see if somebody else stole the mob we were targeting
#if USE_CUSTOM_CHANGES
            if (target.TappedByOther || player.Health <= 0 || target.Name == player.BotFriend)
#else
            if (target.TappedByOther)
#endif
            {
                CleanUp();
                return true;
            }

            // when killing certain summoned units (like totems), our local reference to target will still have 100% health even after the totem is destroyed
            // so we need to lookup the target again in the object manager, and if it's null, we can assume it's dead and leave combat.
            var checkTarget = ObjectManager.Units.FirstOrDefault(u => u.Guid == target.Guid);
            if (currentHealth == 0 || target.TappedByOther || checkTarget == null)
            {
                player.StopAllMovement();

                if (ObjectManager.Aggressors.Count() == 0 && player.Class == Class.Warrior && player.CurrentStance != BattleStance) TryUseAbility(BattleStance);

                if (Wait.For("PopCombatState", 1500))
                {
                    CleanUp();
                    if (loot)
                    {
                        botStates.Push(new LootState(botStates, container, target));
                    }
                }

                var threat = container.FindThreat();

                if (threat != null)
                {
                    // We also need to do the same check against the threat we found.
                    var checkThreat = ObjectManager.Units.FirstOrDefault(u => u.Guid == threat.Guid);
                    if (threat.Health == 0 || threat.TappedByOther || checkThreat == null || checkThreat.NotAttackable)
                    {
                        return true;
                    }

                    botStates.Push(container.CreateCombatState(botStates, container, threat, loot));
                }

                return true;
            }

            if (checkTarget.NotAttackable || checkTarget.IsFriendly)
            {
                CleanUp();
                return true;
            }

            // If we haven't dealt any new damage to the target for 30 seconds, we're probably stuck.
            if (Environment.TickCount - lastDamageTime > 30 * 1000)
            {
                // Add the target to the blacklist and stop fighting it.
                BlacklistTarget();
                if (container.BotSettings.PermanentlyBlacklistUnreachableTargets && !Repository.BlacklistedMobExists(target.Guid))
                {
                    Repository.AddBlacklistedMob(target.Guid);
                }

                CleanUp();
                return true;
            }

            // ensure the correct target is set; if the client refuses to select it (e.g. a
            // non-targetable trigger/prop creature), blacklist it and leave combat.
            if (player.TargetGuid != target.Guid)
            {
                player.SetTarget(target.Guid);
                if (!targetSelectStartTime.HasValue)
                {
                    targetSelectStartTime = Environment.TickCount;
                }
                else if (Environment.TickCount - targetSelectStartTime.Value > 2000)
                {
                    ObjectManager.UnselectableGuids.Add(target.Guid);
                    CleanUp();
                    return true;
                }
            }
            else
            {
                targetSelectStartTime = null;
            }

            // ensure we're facing the target
            if (!player.IsFacing(target.Position))
                player.Face(target.Position);

            // make sure casters don't move or anything while they're casting by returning here
            if ((player.IsCasting || player.IsChanneling) && player.Class != Class.Warrior)
                return true;

            // ensure we're in range of the target
            if (player.Position.DistanceTo(target.Position) > desiredRange)
            {
                var nextWaypoint = Navigation.GetNextWaypoint(ObjectManager.MapId, player.Position, target.Position, false);
                player.MoveToward(nextWaypoint);
#if !USE_CUSTOM_CHANGES
                stuckHelper.CheckIfStuck();
#endif
            }
            else if (player.IsMoving && player.Position.DistanceTo(target.Position) < desiredRange - 1)
                player.StopAllMovement();

            // ensure auto-attack is turned on ONLY if player does not have a wand
            var wand = Inventory.GetEquippedItem(EquipSlot.Ranged);
            if (wand == null)
            {
                if (ClientHelper.ClientVersion == ClientVersion.Vanilla)
                {
                    var autoAttackAction = player.Class == Class.Warrior ? 84 : 12;

                    // first check if auto attack is in the correct action slot
                    var isInCorrectSpot = player.LuaCallWithResults($"{{0}} = IsAttackAction({autoAttackAction})");
                    if (isInCorrectSpot.Length == 0 || isInCorrectSpot[0] != "1")
                    {
                        var error = "You must place the <Attack> action from your spellbook on the last slot on your primary action bar.";
                        player.LuaCall($"message('{error}')");
                        return false;
                    }

                    var autoAttackLuaScript = $"if IsCurrentAction('{autoAttackAction}') == nil then CastSpellByName('Attack') end";
                    player.LuaCall(autoAttackLuaScript);
                }
                else
                {
                    player.LuaCall("StartAttack()");
                }
            }

            return false;
        }

        // shared by 
        public void TryUseAbility(string name, int requiredResource = 0, bool condition = true, Action callback = null)
        {
            int playerResource = 0;

            if (player.Class == Class.Warrior)
                playerResource = player.Rage;
            else if (player.Class == Class.Rogue)
                playerResource = player.Energy;
            // todo: feral druids (bear/cat form)

            if (player.IsSpellReady(name) && playerResource >= requiredResource && condition && !player.IsStunned && !player.IsCasting)
            {
                if (ClientHelper.ClientVersion == ClientVersion.Vanilla)
                {
                    player.LuaCall($"CastSpellByName('{name}')");
                    callback?.Invoke();
                }
                else
                {
                    player.CastSpell(name, target.Guid);
                    callback?.Invoke();
                }
            }
        }

        // https://vanilla-wow.fandom.com/wiki/API_CastSpell
        // The id is counted from 1 through all spell types (tabs on the right side of SpellBookFrame).
        public void TryUseAbilityById(string name, int id, int requiredRage = 0, bool condition = true, Action callback = null)
        {
            if (player.IsSpellReady(name) && player.Rage >= requiredRage && condition && !player.IsStunned && !player.IsCasting)
            {
                if (ClientHelper.ClientVersion == ClientVersion.Vanilla)
                {
                    player.LuaCall($"CastSpell({id}, 'spell')");
                    callback?.Invoke();
                }
                else
                {
                    player.CastSpell(name, target.Guid);
                    callback?.Invoke();
                }
            }
        }

        void BlacklistTarget()
        {
            if (!container.Probe.BlacklistedMobIds.Contains(target.Guid))
            {
                container.Probe.BlacklistedMobIds.Add(target.Guid);
            }
        }

        void CleanUp()
        {
            player.StopAllMovement();
            botStates.Pop();
            WoWEventHandler.OnErrorMessage -= OnErrorMessageCallback;
        }

        void OnErrorMessageCallback(object sender, OnUiMessageArgs e)
        {
            if (e.Message == FacingErrorMessage && !backpedaling)
            {
                backpedaling = true;
                backpedalStartTime = Environment.TickCount;
                player.StartMovement(ControlBits.Back);
            }
            else if (e.Message == LosErrorMessage)
            {
                noLos = true;
                noLosStartTime = Environment.TickCount;
            }
        }
    }
}
