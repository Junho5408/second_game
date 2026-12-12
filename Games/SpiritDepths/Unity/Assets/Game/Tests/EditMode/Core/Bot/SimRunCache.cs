#if !UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace SpiritDepths.Tests.Bot
{
    /// <summary>
    /// SPIRITDEPTHS-051 (AD-69): a shared Sim run set — <c>count</c> independent runs, built once per test process on first use
    /// (whichever test asks first; thread-safe, exactly once), on 4 threads, stored by run index whatever thread ran them. So
    /// two Sim tests that need the same runs (same seeds, same starters, same code) play them once instead of twice.
    /// <para>No hidden cross-test state: tests get a read-only list, and the content of every run (all its fields, recursively —
    /// lists, dictionaries and value types included) is written down when the set is built and compared again on every access.
    /// A test that changed a shared run fails the next test that reads the set (<see cref="Items"/> throws an
    /// <see cref="AssertionException"/> naming the run), so the outcome never depends on test order.</para>
    /// </summary>
    internal sealed class SimRunCache<T> where T : class
    {
        private sealed class Built
        {
            internal ReadOnlyCollection<T> Items;
            internal string[] Content;
            internal long Milliseconds;
        }

        private readonly string _name;
        private readonly Lazy<Built> _built;

        /// <param name="name">Shown in messages.</param>
        /// <param name="count">Number of runs (indices 0 … count − 1).</param>
        /// <param name="run">Plays run <c>i</c>; must not depend on any other run or on shared mutable state.</param>
        /// <param name="order">The order the indices are started in (null = 0 … count − 1); only the schedule — every index is
        /// run exactly once and stored at its own index.</param>
        internal SimRunCache(string name, int count, Func<int, T> run, IReadOnlyList<int> order = null)
        {
            _name = name;
            _built = new Lazy<Built>(() => Build(name, count, run, order), LazyThreadSafetyMode.ExecutionAndPublication);
        }

        /// <summary>The runs by index (read-only). Checks that no run changed since it was built.</summary>
        internal IReadOnlyList<T> Items
        {
            get
            {
                Built b = _built.Value;
                for (int i = 0; i < b.Items.Count; i++)
                {
                    if (Content(b.Items[i]) != b.Content[i])
                        throw new AssertionException(_name + " run " + i + " was changed after it was built (a test mutated shared Sim state)");
                }
                return b.Items;
            }
        }

        /// <summary>Wall time of building the set (4 threads).</summary>
        internal long BuildMilliseconds => _built.Value.Milliseconds;

        private static Built Build(string name, int count, Func<int, T> run, IReadOnlyList<int> order)
        {
            int[] ord = order != null ? order.ToArray() : Enumerable.Range(0, count).ToArray();
            var seen = new bool[count];
            foreach (int i in ord)
            {
                if (i < 0 || i >= count || seen[i]) throw new ArgumentException("order must be a permutation of 0 … count − 1");
                seen[i] = true;
            }
            if (ord.Length != count) throw new ArgumentException("order must be a permutation of 0 … count − 1");
            var items = new T[count];
            Stopwatch sw = Stopwatch.StartNew();
            // One index at a time (no chunking): the expensive runs listed first never queue behind each other on one thread.
            // A run that throws is named (cache and index) in the exception every reader of the set gets (review 051 W-1).
            Parallel.ForEach(Partitioner.Create(ord, EnumerablePartitionerOptions.NoBuffering),
                new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
                {
                    try
                    {
                        items[i] = run(i);
                    }
                    catch (Exception e)
                    {
                        throw new InvalidOperationException(name + " run " + i + " threw while the shared set was built: " + e.Message, e);
                    }
                });
            sw.Stop();
            var content = new string[count];
            for (int i = 0; i < count; i++) content[i] = Content(items[i]);
            return new Built { Items = Array.AsReadOnly(items), Content = content, Milliseconds = sw.ElapsedMilliseconds };
        }

        /// <summary>Every field of <paramref name="o"/> (public and non-public, recursively), as text.</summary>
        internal static string Content(object o)
        {
            var sb = new StringBuilder();
            Write(sb, o, 0);
            return sb.ToString();
        }

        private static readonly ConcurrentDictionary<Type, FieldInfo[]> Fields = new ConcurrentDictionary<Type, FieldInfo[]>();

        private static void Write(StringBuilder sb, object o, int depth)
        {
            if (depth > 16) throw new InvalidOperationException("Sim run content nests deeper than 16 levels");
            if (o == null)
            {
                sb.Append("null;");
                return;
            }
            Type t = o.GetType();
            if (t.IsPrimitive || t.IsEnum || o is string || o is decimal)
            {
                sb.Append(Convert.ToString(o, CultureInfo.InvariantCulture)).Append(';');
                return;
            }
            if (o is IEnumerable e)
            {
                sb.Append('[');
                foreach (object x in e) Write(sb, x, depth + 1);
                sb.Append(']');
                return;
            }
            FieldInfo[] fields = Fields.GetOrAdd(t, k => k.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .OrderBy(f => f.Name, StringComparer.Ordinal).ToArray());
            sb.Append('{');
            for (int i = 0; i < fields.Length; i++)
            {
                sb.Append(fields[i].Name).Append('=');
                Write(sb, fields[i].GetValue(o), depth + 1);
            }
            sb.Append('}');
        }
    }
}
#endif
