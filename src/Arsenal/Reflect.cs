using System;
using System.Collections.Generic;
using System.Reflection;

namespace Arsenal
{
    /// <summary>Small helpers for reading and writing the game's private serialized fields.</summary>
    internal static class Reflect
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly Dictionary<(Type, string), FieldInfo> Cache = new Dictionary<(Type, string), FieldInfo>();

        private static readonly MethodInfo MemberwiseCloneMethod =
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        public static FieldInfo Field(Type type, string name)
        {
            if (Cache.TryGetValue((type, name), out FieldInfo cached))
            {
                return cached;
            }
            for (Type t = type; t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Flags | BindingFlags.DeclaredOnly);
                if (f != null)
                {
                    Cache[(type, name)] = f;
                    return f;
                }
            }
            throw new MissingFieldException(type.FullName, name);
        }

        public static T Get<T>(object obj, string name) => (T)Field(obj.GetType(), name).GetValue(obj);

        public static void Set(object obj, string name, object value) => Field(obj.GetType(), name).SetValue(obj, value);

        public static void Scale(object obj, string name, float factor) => Set(obj, name, Get<float>(obj, name) * factor);

        public static void Add(object obj, string name, float amount) => Set(obj, name, Get<float>(obj, name) + amount);

        /// <summary>Shallow copy of any object (used for plain serializable classes like CombatStats).</summary>
        public static T ShallowClone<T>(T obj) where T : class => (T)MemberwiseCloneMethod.Invoke(obj, null);
    }
}
