using System;
using System.Collections.Generic;
using Arsenal.Items;
using Controllers.Time;
using Gameplay.GameResources;
using Object = UnityEngine.Object;

namespace Arsenal.Patches
{
    /// <summary>
    /// Automatic bursts (<see cref="WeaponDef.RoundsPerAttack"/>): the game plays one shot and one muzzle flash per
    /// attack; the rest of the burst's rounds are replayed after it at the gun's cyclic rate, in game time (so they
    /// pause with the game and speed up with it).
    /// </summary>
    internal static class ShotEchoes
    {
        private struct Echo
        {
            public float Due;
            public Object Owner; // gone = skip
            public Action Replay;
        }

        private static readonly List<Echo> Pending = new List<Echo>();

        /// <summary>True while an echo replays, so the patches don't queue another burst for it.</summary>
        public static bool Replaying { get; private set; }

        /// <summary>Queue the rest of a burst after its first round, if the weapon fires bursts.</summary>
        public static void Queue(ResourceID weapon, Object owner, Action replay)
        {
            if (Replaying || owner == null || !ItemRegistry.TryGetDef(weapon, out WeaponDef def))
            {
                return;
            }
            int rounds = def.RoundsEachAttack;
            float rate = def.CfgCyclicRate?.Value ?? 0f;
            if (rounds <= 1 || rate <= 0f)
            {
                return;
            }
            float interval = 60f / rate;
            float now = TimeController.GameplayTime;
            for (int i = 1; i < rounds; i++)
            {
                Pending.Add(new Echo { Due = now + i * interval, Owner = owner, Replay = replay });
            }
        }

        public static void Tick()
        {
            if (Pending.Count == 0)
            {
                return;
            }
            float now = TimeController.GameplayTime;
            for (int i = 0; i < Pending.Count; i++)
            {
                Echo echo = Pending[i];
                if (now < echo.Due)
                {
                    continue;
                }
                Pending[i] = Pending[Pending.Count - 1];
                Pending.RemoveAt(Pending.Count - 1);
                i--;
                if (echo.Owner == null)
                {
                    continue;
                }
                Replaying = true;
                try
                {
                    echo.Replay();
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Burst echo failed: " + e.Message);
                }
                finally
                {
                    Replaying = false;
                }
            }
        }
    }
}
