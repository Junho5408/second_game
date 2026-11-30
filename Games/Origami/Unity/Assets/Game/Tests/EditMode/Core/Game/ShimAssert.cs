using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Origami.Tests.Game
{
    /// <summary>
    /// ARCHITECTURE §15.6 shims (A3-3): checks that a member (or type) carries <see cref="ObsoleteAttribute"/> with the "v3 shim" message,
    /// and invokes members by reflection so Core tests never compile a call to a shim (no CS0618 in GT/).
    /// </summary>
    internal static class ShimAssert
    {
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        /// <summary>The type itself is a shim.</summary>
        public static void TypeIsShim(Type t)
        {
            var a = t.GetCustomAttribute<ObsoleteAttribute>();
            Assert.IsNotNull(a, t.Name + " must be [Obsolete] (shim)");
            StringAssert.StartsWith("v3 shim — T11에서 삭제", a.Message, t.Name);
        }

        /// <summary>Every public member of <paramref name="t"/> named <paramref name="name"/> with these parameter types is a shim.</summary>
        public static void IsShim(Type t, string name, params Type[] parameters)
        {
            var m = Find(t, name, parameters);
            var a = m.GetCustomAttribute<ObsoleteAttribute>();
            Assert.IsNotNull(a, t.Name + "." + name + " must be [Obsolete] (shim)");
            StringAssert.StartsWith("v3 shim — T11에서 삭제", a.Message, t.Name + "." + name);
        }

        /// <summary>The member is not obsolete (v3 surface).</summary>
        public static void IsNotShim(Type t, string name, params Type[] parameters)
        {
            Assert.IsNull(Find(t, name, parameters).GetCustomAttribute<ObsoleteAttribute>(), t.Name + "." + name);
        }

        /// <summary>Calls a method (or reads a property / constant when <paramref name="parameters"/> is empty and no method matches).</summary>
        public static object Invoke(Type t, object target, string name, Type[] parameters, params object[] args)
        {
            var m = Find(t, name, parameters);
            try
            {
                switch (m)
                {
                    case MethodInfo mi: return mi.Invoke(target, args);
                    case PropertyInfo p: return p.GetValue(target);
                    case FieldInfo f: return f.GetValue(target);
                    default: throw new InvalidOperationException(m.ToString());
                }
            }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }

        private static MemberInfo Find(Type t, string name, Type[] parameters)
        {
            var method = t.GetMethods(Any).FirstOrDefault(x => x.Name == name &&
                x.GetParameters().Select(p => p.ParameterType).SequenceEqual(parameters));
            if (method != null) return method;
            if (parameters.Length == 0)
            {
                MemberInfo other = t.GetProperty(name, Any) ?? (MemberInfo)t.GetField(name, Any);
                if (other != null) return other;
            }
            Assert.Fail(t.Name + "." + name + "(" + string.Join(",", parameters.Select(p => p.Name)) + ") not found");
            return null;
        }
    }
}
