using System;
using System.Collections.Generic;
using QFramework;
using UnityEngine;

namespace SixSquare
{
    [Serializable]
    public sealed class ScoreEntry
    {
        public string PlayerName;
        public float Distance;

        public ScoreEntry(string playerName, float distance)
        {
            PlayerName = playerName;
            Distance = distance;
        }
    }

    [Serializable]
    sealed class RunnerScoreboardData
    {
        public ScoreEntry[] Entries;
    }

    public interface IRunnerScoreboardUtility : IUtility
    {
        IReadOnlyList<ScoreEntry> Entries { get; }
        bool Submit(string playerName, float distance);
        void Reload();
    }

    /// <summary>Local persistent leaderboard. A name is case-insensitive and stores its best result only.</summary>
    public sealed class RunnerScoreboardUtility : IRunnerScoreboardUtility
    {
        const string PlayerPrefsKey = "SixSquare.Runner.Scoreboard.V1";
        readonly List<ScoreEntry> entries = new List<ScoreEntry>();

        public RunnerScoreboardUtility() => Reload();

        public IReadOnlyList<ScoreEntry> Entries => entries;

        public bool Submit(string playerName, float distance)
        {
            if (string.IsNullOrWhiteSpace(playerName) || float.IsNaN(distance) || float.IsInfinity(distance))
                return false;

            string normalizedName = playerName.Trim();
            if (normalizedName.Length == 0) return false;
            distance = Mathf.Max(0f, distance);

            int existingIndex = entries.FindIndex(entry =>
                string.Equals(entry.PlayerName, normalizedName, StringComparison.OrdinalIgnoreCase));
            if (existingIndex >= 0)
            {
                if (distance <= entries[existingIndex].Distance) return true;
                entries[existingIndex] = new ScoreEntry(normalizedName, distance);
            }
            else
            {
                entries.Add(new ScoreEntry(normalizedName, distance));
            }

            entries.Sort((left, right) => right.Distance.CompareTo(left.Distance));
            Save();
            return true;
        }

        public void Reload()
        {
            entries.Clear();
            string json = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
            if (string.IsNullOrWhiteSpace(json)) return;

            try
            {
                var data = JsonUtility.FromJson<RunnerScoreboardData>(json);
                if (data?.Entries == null) return;
                foreach (var entry in data.Entries)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.PlayerName) ||
                        float.IsNaN(entry.Distance) || float.IsInfinity(entry.Distance)) continue;
                    string name = entry.PlayerName.Trim();
                    if (name.Length == 0) continue;
                    float distance = Mathf.Max(0f, entry.Distance);
                    int index = entries.FindIndex(current =>
                        string.Equals(current.PlayerName, name, StringComparison.OrdinalIgnoreCase));
                    if (index < 0) entries.Add(new ScoreEntry(name, distance));
                    else if (distance > entries[index].Distance) entries[index] = new ScoreEntry(name, distance);
                }
                SortEntries();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Could not load runner scoreboard: " + exception.Message);
                entries.Clear();
            }
        }

        void SortEntries()
        {
            entries.Sort((left, right) => right.Distance.CompareTo(left.Distance));
        }

        void Save()
        {
            PlayerPrefs.SetString(PlayerPrefsKey,
                JsonUtility.ToJson(new RunnerScoreboardData { Entries = entries.ToArray() }));
            PlayerPrefs.Save();
        }
    }
}
