using System;
using System.Collections.Generic;
using Arsenal.Items;
using Controllers.Time;
using Gameplay.Core;
using Gameplay.Explosives.Explosions;
using Gameplay.Rebuilding;
using Gameplay.Units.Characters;
using Gameplay.Units;
using Gameplay.Units.Combat.Projectiles;
using Gameplay.Units.Equipment;
using Gameplay.Units.Interfaces;
using Gameplay.Units.Virtual;
using UnityEngine;

namespace Arsenal.Kit
{
    /// <summary>
    /// Rocket and grenade launchers. They use the game's own "explode after hit" weapons (like the tank cannon):
    /// a hit sets off an explosion at the target. On top of that:
    ///  - the blast lands with some scatter, more at range;
    ///  - it goes off after the round's flight time, with Arsenal's explosion sound, and leaves its crater then;
    ///  - single-use launchers (the LAW) are thrown away after their shot.
    /// Launchers set to Arc fire the mortar's visible round instead (see ItemRegistry.ApplyArc): the grenade launchers lob
    /// it; rockets, the 90 mm and the 20 mm fire it almost flat at their own speed, and it hits what it lands on.
    /// </summary>
    internal static class Launchers
    {
        private sealed class Blast
        {
            public Vector3 Position;
            public float Until;
            public ExplosionSettings Settings;
            public ExplosionsController Controller;
            public bool WantsCrater;
            public bool Sounded;
            public bool Quiet;
            public bool NoCrater;
        }

        private static readonly List<Blast> Pending = new List<Blast>();
        private static Blast _latest;          // the blast set up this frame, for the crater call that follows it
        private static Vector3 _latestOrigin;
        private static int _latestFrame = -1;
        private static bool _ownCrater;

        public static BepInEx.Configuration.ConfigEntry<bool> CfgClearShot;

        public static void Bind(BepInEx.Configuration.ConfigFile config)
        {
            CfgClearShot = config.Bind("Launchers", "DirectFireNeedsClearShot", true,
                "Weapons that fire a flat round (RPG, LAW, 90 mm, the 20 mm rifles, GAU-8 Sentry) need a clear line to the target, " +
                "like ordinary guns: buildings in the way block the shot. Lobbing grenade launchers fire over them. " +
                "Off = the game's rule for projectile weapons (they fire through buildings).");
        }

        /// <summary>A weapon whose flat round must not be fired through buildings (the game skips that check for projectiles).</summary>
        public static bool NeedsClearShot(Weapon weapon) =>
            weapon != null && CfgClearShot != null && CfgClearShot.Value
            && ItemRegistry.TryGetDef(weapon.ResourceType, out WeaponDef def) && def.IsDirectFire;

        public static bool TryGetLauncher(Weapon weapon, out WeaponDef def)
        {
            def = null;
            return weapon != null && ItemRegistry.TryGetDef(weapon.ResourceType, out def) && def.IsExplosive;
        }

        /// <summary>Before the game sets off a launcher's explosion: scatter it and delay it by the flight time.</summary>
        public static void BeforeExplosion(ExplosionsController controller, ref Vector3 position, ref ExplosionSettings settings, IAreaDamageApplier applier)
        {
            if (applier is Sentries.SentryRound sentry)
            {
                // A sentry's shell (the GAU-8's): its share of the burst's damage, no sound of its own, a crater only if wanted.
                settings.damage *= sentry.DamageScale;
                PruneExpired();
                var shell = new Blast
                {
                    Position = position,
                    Until = Time.time + settings.delay + 3f,
                    Settings = settings,
                    Controller = controller,
                    Quiet = sentry.Def.QuietBlast,
                    NoCrater = Sentries.CfgCraters == null || !Sentries.CfgCraters.Value,
                };
                Pending.Add(shell);
                _latest = shell;
                _latestOrigin = position;
                _latestFrame = Time.frameCount;
                return;
            }
            if (!(applier is CharacterDamageAreaApplier shot) || !TryGetLauncher(shot.Weapon, out WeaponDef def))
            {
                return;
            }
            Vector3 origin = position;
            if (!def.IsArcing) // an arcing round has already flown and landed where the game aimed it
            {
                Vector3 from = shot.Character != null ? shot.Character.Position : position;
                Vector3 flat = position - from;
                flat.y = 0f;
                float distance = flat.magnitude;

                float steadiness = Steadiness(shot.Character, shot.Weapon, def);
                Vector2 scatter = UnityEngine.Random.insideUnitCircle * (def.BlastScatterValue * distance * steadiness);
                position += new Vector3(scatter.x, 0f, scatter.y);
                float speed = def.ProjectileSpeedValue;
                settings.delay = speed > 0f ? distance / speed : 0f;
            }

            CreditHit(shot);
            PruneExpired();
            var blast = new Blast
            {
                Position = position,
                Until = Time.time + settings.delay + 3f,
                Settings = settings,
                Controller = controller,
                Quiet = def.QuietBlast,
            };
            Pending.Add(blast);
            _latest = blast;
            _latestOrigin = origin;
            _latestFrame = Time.frameCount;
        }

        /// <summary>Multiplier on a launcher's scatter: the heavy gunner's harness tightens it, firing before set-up widens it.</summary>
        public static float Steadiness(ICharacter character, Weapon weapon, WeaponDef def)
        {
            float steadiness = ArmourPerks.HeavyScatter(character, weapon);
            float setUp = def.CfgSetUpTime?.Value ?? 0f;
            if (setUp > 0f && character is Character gunner && !ArmourPerks.HeldStill(gunner, setUp))
            {
                steadiness *= def.CfgUnsetScatter?.Value ?? 1f; // fired on the move: lands wide
            }
            return steadiness;
        }

        /// <summary>The game makes the crater straight away; a launcher's waits for its blast. False = skip the game's crater now.</summary>
        public static bool BeforeCrater(Vector3 position)
        {
            if (_ownCrater || _latest == null || _latestFrame != Time.frameCount || (position - _latestOrigin).sqrMagnitude > 0.01f)
            {
                return true;
            }
            _latest.WantsCrater = !_latest.NoCrater;
            _latest = null;
            return false;
        }

        /// <summary>
        /// The game plays its explosion sound as an explosion goes off. For a launcher's blast: Arsenal's sound
        /// instead, and the crater. Returns true when it handled the sound.
        /// </summary>
        public static bool OnExplosionSound(Vector3 position)
        {
            Blast blast = null;
            for (int i = 0; i < Pending.Count; i++)
            {
                if (!Pending[i].Sounded && (Pending[i].Position - position).sqrMagnitude < 1f)
                {
                    blast = Pending[i];
                    break;
                }
            }
            if (blast == null)
            {
                return false;
            }
            blast.Sounded = true;
            Pending.Remove(blast);
            if (blast.WantsCrater && blast.Controller != null)
            {
                _ownCrater = true;
                try
                {
                    blast.Controller.CreateExplosionCrater(blast.Position, blast.Settings);
                }
                finally
                {
                    _ownCrater = false;
                }
            }
            return blast.Quiet || Sounds.CustomSounds.PlayExplosion(position);
        }

        // ------------------------------------------------------------ the hit itself

        private static readonly Action<CharacterFightHandler, IAttackable, Weapon> OnSuccessfulAttack =
            HarmonyLib.AccessTools.MethodDelegate<Action<CharacterFightHandler, IAttackable, Weapon>>(
                HarmonyLib.AccessTools.Method(typeof(CharacterFightHandler), "OnSuccessfulAttack"));

        /// <summary>The attack being made right now (set around the game's attack), for <see cref="CreditHit"/>.</summary>
        public static CharacterFightHandler AttackingFight;
        public static IAttackable AttackingTarget;

        /// <summary>
        /// The game skips its "successful hit" step for weapons that explode on hit: no experience for the shooter (not even
        /// for a kill), and the hit doesn't count as recent fighting. Give Arsenal's explosive weapons that step back.
        /// </summary>
        private static void CreditHit(CharacterDamageAreaApplier shot)
        {
            CharacterFightHandler fight = AttackingFight;
            IAttackable target = AttackingTarget;
            if (fight == null || target == null || OnSuccessfulAttack == null || !ReferenceEquals(OperatorKit.Fighter(fight), shot.Character))
            {
                return;
            }
            AttackingFight = null; // once per attack
            OnSuccessfulAttack(fight, target, shot.Weapon);
        }

        private static void PruneExpired()
        {
            float now = Time.time;
            Pending.RemoveAll(b => now > b.Until);
        }

        // ------------------------------------------------------------ visible rounds

        private static readonly Dictionary<ProjectileDraft, WeaponDef> Rounds = new Dictionary<ProjectileDraft, WeaponDef>();

        /// <summary>A launcher's own copy of the mortar's round (made in ItemRegistry.ApplyArc).</summary>
        public static void RegisterRound(ProjectileDraft draft, WeaponDef def) => Rounds[draft] = def;

        public static bool TryGetRound(ProjectileDraft draft, out WeaponDef def)
        {
            def = null;
            return draft != null && Rounds.TryGetValue(draft, out def);
        }

        private static readonly HarmonyLib.AccessTools.FieldRef<ProjectileDraft, float> DraftSpeed =
            HarmonyLib.AccessTools.FieldRefAccess<ProjectileDraft, float>("speedModifier");
        private static readonly HarmonyLib.AccessTools.FieldRef<ProjectileDraft, float> DraftAngle =
            HarmonyLib.AccessTools.FieldRefAccess<ProjectileDraft, float>("launchAngle");

        /// <summary>
        /// The game works out a round's speed from its launch angle, so a far target means a fast round. A direct-fire round
        /// flies at its own speed whatever the distance: set the round's speed multiplier for this shot. The game scales its
        /// gravity to match, so the path keeps its shape. Called before the game predicts where the target will be and again
        /// at launch, so both use the same flight time.
        /// </summary>
        public static void SetFlightSpeed(ProjectileDraft draft, Vector3 from, Vector3 to)
        {
            if (!TryGetRound(draft, out WeaponDef def) || !def.IsDirectFire)
            {
                return;
            }
            if (def.Straight)
            {
                // Aimed along the line from muzzle to target (down from a tower), bending above it only by LaunchAngle.
                Vector3 line = to - from;
                float level = Mathf.Max(new Vector2(line.x, line.z).magnitude, 0.01f);
                float sight = Mathf.Atan2(line.y, level) * Mathf.Rad2Deg;
                DraftAngle(draft) = Mathf.Clamp(sight + def.CfgLaunchAngle.Value, -85f, 85f);
            }
            float angle = TrajectoryUtils.ValidateLaunchAngle(from, to, draft.LaunchAngle);
            float lob = TrajectoryUtils.TryFindSpeedXY(from, to, angle, draft.GravityFactor);
            if (lob > 0.01f)
            {
                DraftSpeed(draft) = def.ProjectileSpeedValue / lob;
            }
        }

        private sealed class Shot
        {
            public CharacterFightHandler Fight;
            public IAttackable Target;
            public Weapon Weapon;
        }

        /// <summary>Within this many metres of where the round lands, the target takes the direct hit.</summary>
        private const float DirectHitRadius = 2.5f;

        private static Shot _aiming;
        private static readonly Dictionary<Projectile, Shot> InFlight = new Dictionary<Projectile, Shot>();

        private static readonly Func<CharacterFightHandler, Weapon, IAttackable, float> GetDamage =
            HarmonyLib.AccessTools.MethodDelegate<Func<CharacterFightHandler, Weapon, IAttackable, float>>(
                HarmonyLib.AccessTools.Method(typeof(CharacterFightHandler), "GetDamage"));

        /// <summary>The game is about to fire a round at this target (set around its attack, picked up by the round).</summary>
        public static void Aiming(CharacterFightHandler fight, IPositionUser target, Weapon weapon, WeaponDef def) =>
            _aiming = def.IsDirectFire && target is IAttackable attackable
                ? new Shot { Fight = fight, Target = attackable, Weapon = weapon }
                : null;

        public static void DoneAiming() => _aiming = null;

        /// <summary>A round has been set up to fly: note what it was fired at, and give a rocket its smoke trail.</summary>
        public static void OnRoundLaunched(Projectile round)
        {
            Shot shot = _aiming;
            _aiming = null;
            if (shot != null && round.WeaponLaunchedFrom == shot.Weapon)
            {
                InFlight[round] = shot;
            }
            else
            {
                InFlight.Remove(round);
            }
            TryGetRound(round.Draft, out WeaponDef def);
            Smoke.Style(round, def != null && def.HasSmokeTrail);
            Sentries.StyleRound(round);
        }

        /// <summary>
        /// A round has landed; the game sets off its blast next. A direct-fire round first hits what it was fired at, if that
        /// is where it landed (a building is always hit): the weapon's own damage, as when it exploded on hit, times
        /// <paramref name="damageScale"/> (less for a dud, see ShellImpacts).
        /// </summary>
        public static void OnLanded(Projectile round, float damageScale = 1f)
        {
            Smoke.Linger(round);
            if (round.Owner is Sentries.SentryRound sentry)
            {
                Sentries.OnRoundLanded(round, sentry);
                return;
            }
            if (!InFlight.TryGetValue(round, out Shot shot))
            {
                return;
            }
            InFlight.Remove(round);
            IAttackable target = shot.Target;
            if (target == null || (target is UnityEngine.Object gone && gone == null) || target.IsDead() || GetDamage == null)
            {
                return;
            }
            if (!(target is Structure))
            {
                Vector3 off = target.Position - round.Position;
                off.y = 0f;
                if (off.sqrMagnitude > DirectHitRadius * DirectHitRadius)
                {
                    return; // missed: only the blast
                }
            }
            ICharacter shooter = (round.Owner as CharacterDamageAreaApplier)?.Character;
            if (shooter == null || (shooter is UnityEngine.Object dead && dead == null))
            {
                return;
            }
            float damage = GetDamage(shot.Fight, shot.Weapon, target) * damageScale;
            if (damage <= 0f)
            {
                return;
            }
            if (target.ReceiveDamage(shot.Weapon, damage, SubtractionHpReason.Enemy, round.Owner) && OnSuccessfulAttack != null)
            {
                OnSuccessfulAttack(shot.Fight, target, shot.Weapon); // experience, kills included
            }
            if (!target.IsDead())
            {
                target.OnAttackedByEnemy(shooter);
            }
        }

        // ------------------------------------------------------------ single use (LAW)

        private static readonly List<Character> Spent = new List<Character>();

        /// <summary>After an attack: a single-use launcher that was just fired is thrown away.</summary>
        public static void AfterAttack(Character character, Weapon weapon)
        {
            if (character == null || !TryGetLauncher(weapon, out WeaponDef def) || !def.IsSingleUse)
            {
                return;
            }
            if (character.ItemsContainer?.WeaponHandler?.CurrentWeapon == weapon && !Spent.Contains(character))
            {
                Spent.Add(character); // swapped next frame, outside the game's attack code
            }
        }

        public static void Tick()
        {
            if (Spent.Count == 0)
            {
                return;
            }
            foreach (Character character in Spent)
            {
                try
                {
                    if (character != null && !character.IsDead())
                    {
                        character.ItemsContainer.WeaponHandler.AssignDefaultWeapon(dropPreviousWeapon: false);
                    }
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Discarding a spent launcher failed: " + e.Message);
                }
            }
            Spent.Clear();
        }
    }
}
