using System;
using System.Collections.Generic;

namespace BossAI.Core
{
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> listeners =
            new Dictionary<Type, List<Delegate>>();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
                return;

            Type type = typeof(T);

            if (!listeners.TryGetValue(type, out List<Delegate> list))
            {
                list = new List<Delegate>();
                listeners.Add(type, list);
            }

            if (!list.Contains(handler))
                list.Add(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
                return;

            if (!listeners.TryGetValue(typeof(T), out List<Delegate> list))
                return;

            list.Remove(handler);
        }

        public static void Publish<T>(T evt) where T : struct
        {
            if (!listeners.TryGetValue(typeof(T), out List<Delegate> list))
                return;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] is Action<T> action)
                    action(evt);
            }
        }

        public static void Clear()
        {
            listeners.Clear();
        }
    }

    public struct BossFightStartedEvent
    {
        public float time;
        public bool isMeleeClass;
    }

    public struct BossFightEndedEvent
    {
        public float time;
        public bool victory;
    }

    public struct AttackAttemptEvent
    {
        public float time;
    }

    public struct AttackHitEvent
    {
        public float time;
    }

    public struct DodgeSuccessEvent { public bool spatial; }
    public struct EffectiveSkillEvent { }

    public struct PlayerDodgeEvent
    {
        public float time;
    }

    public struct PlayerSkillEvent
    {
        public float time;
        public bool isUltimate;
    }

    public struct PlayerDamagedEvent
    {
        public float time;
    }

    public struct CombatTickEvent
    {
        public float time;
        public float deltaTime;
        public bool inCombat;
    }

    public struct BossPhaseEvent
    {
        public float time;
        public int phase;
    }

    public struct BossHpEvent
    {
        public float time;
        public float maxHp;
        public float currentHp;
    }

    public struct ParrySuccessEvent
    {
        public float time;
    }

    public struct VulnerableHitEvent
    {
        public float time;
    }
}
