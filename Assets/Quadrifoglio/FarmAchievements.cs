using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    internal sealed class FarmAchievements
    {
        internal sealed class Entry
        {
            internal readonly string Id, Title, Description;
            internal readonly bool Hidden;

            internal Entry(string id, string title, string description, bool hidden = false)
            {
                Id = id;
                Title = title;
                Description = description;
                Hidden = hidden;
            }
        }

        internal static readonly Entry FirstRabbitSupper = new("first_rabbit_supper", "The Rabbits’ Supper",
            "Feed the rabbits for the first time.");
        internal static readonly Entry TracksAtGelseto = new("tracks_at_gelseto", "Tracks at Gelseto",
            "Meet Ada Bellini at the old post desk.", hidden: true);
        internal static readonly Entry[] Entries = { FirstRabbitSupper, TracksAtGelseto };

        const string KeyPrefix = "Quadrifoglio.Achievement.";
        readonly Queue<Entry> pending = new();
        Entry notice;
        float remaining;

        internal Entry VisibleNotice { get; private set; }
        internal bool IsUnlocked(Entry entry) => PlayerPrefs.GetInt(KeyPrefix + entry.Id, 0) == 1;

        internal void Unlock(Entry entry)
        {
            if (IsUnlocked(entry)) return;
            PlayerPrefs.SetInt(KeyPrefix + entry.Id, 1);
            PlayerPrefs.Save();
            pending.Enqueue(entry);
        }

        internal void Tick(float elapsed, bool canShow)
        {
            VisibleNotice = null;
            if (!canShow) return;
            remaining -= elapsed;
            if (remaining <= 0)
            {
                if (!pending.TryDequeue(out notice)) return;
                remaining = 3.5f;
            }
            VisibleNotice = notice;
        }
    }
}
