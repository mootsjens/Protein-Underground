using System.Collections.Generic;

namespace ProteinUnderground.UI
{
    /// <summary>One conversation on the phone: everything from one sender.</summary>
    public class PhoneThread
    {
        public string Key;
        /// <summary>Indices into the item list given to <see cref="PhoneThreads.Group"/>, oldest first.</summary>
        public readonly List<int> Items = new List<int>();
        public double LastTime;
        public int Unread;
        public int LastItem => Items.Count > 0 ? Items[Items.Count - 1] : -1;
    }

    /// <summary>
    /// Pure grouping of phone texts into conversations, like a real phone (0.1.6): one thread per sender, newest
    /// conversation first, with an unread count from the last time each thread was opened.
    /// </summary>
    public static class PhoneThreads
    {
        /// <param name="keys">Sender key per text (for example "c3" for customer 3, "lBig Ron" for a local sender).</param>
        /// <param name="times">Game time per text, same order as <paramref name="keys"/>.</param>
        /// <param name="lastRead">Game time each thread was last read up to; missing means never opened.</param>
        public static List<PhoneThread> Group(IReadOnlyList<string> keys, IReadOnlyList<double> times, IReadOnlyDictionary<string, double> lastRead)
        {
            var byKey = new Dictionary<string, PhoneThread>();
            var threads = new List<PhoneThread>();
            for (var i = 0; i < keys.Count; i++)
            {
                if (!byKey.TryGetValue(keys[i], out var thread))
                {
                    thread = new PhoneThread { Key = keys[i], LastTime = double.NegativeInfinity };
                    byKey.Add(keys[i], thread);
                    threads.Add(thread);
                }
                thread.Items.Add(i);
                if (times[i] >= thread.LastTime)
                    thread.LastTime = times[i];
                var read = lastRead != null && lastRead.TryGetValue(keys[i], out var t) ? t : double.NegativeInfinity;
                if (times[i] > read)
                    thread.Unread++;
            }
            // Items arrive in any order (local tips and synced texts are separate lists): sort each thread by time.
            foreach (var thread in threads)
                thread.Items.Sort((a, b) => times[a] != times[b] ? times[a].CompareTo(times[b]) : a.CompareTo(b));
            threads.Sort((a, b) => a.LastTime != b.LastTime ? b.LastTime.CompareTo(a.LastTime) : b.LastItem.CompareTo(a.LastItem));
            return threads;
        }

        public static int TotalUnread(List<PhoneThread> threads)
        {
            var total = 0;
            foreach (var thread in threads)
                total += thread.Unread;
            return total;
        }

        public static string Preview(string text, int maxLength = 46)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            text = text.Replace('\n', ' ');
            return text.Length <= maxLength ? text : text.Substring(0, maxLength - 1).TrimEnd() + "…";
        }
    }
}
