using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>
/// Zarządza rankingiem (TOP N) zapisywanym lokalnie w PlayerPrefs w formacie JSON.
/// Przechowuje osobny ranking dla trybu na czas (najwięcej trafień) oraz trybu na liczbę trafień (najkrótszy czas).
/// </summary>
public class RankingManager : MonoBehaviour
{
    public static RankingManager Instance { get; private set; }

    [Serializable]
    public class RankingEntry
    {
        public string playerName;
        public int hits;
        public float timeSeconds;
        public string date;
    }

    [Serializable]
    private class RankingListWrapper
    {
        public List<RankingEntry> entries = new List<RankingEntry>();
    }

    [Header("Ustawienia rankingu")]
    public int maxEntriesPerMode = 5;

    private const string KeyTimeLimit = "PILKI_RANKING_TIME_LIMIT_V1";
    private const string KeyTargetHits = "PILKI_RANKING_TARGET_HITS_V1";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    /// <summary>
    /// Dodaje wynik do rankingu dla podanego trybu i zwraca pozycję (0 = 1. miejsce) lub -1, jeśli wynik nie zmieścił się w TOP N.
    /// </summary>
    public int AddScore(GameMode mode, string playerName, int hits, float timeSeconds)
    {
        if (string.IsNullOrWhiteSpace(playerName))
        {
            playerName = "Gracz";
        }
        else
        {
            playerName = playerName.Trim();
            if (playerName.Length > 14)
            {
                playerName = playerName.Substring(0, 14);
            }
        }

        RankingEntry newEntry = new RankingEntry
        {
            playerName = playerName,
            hits = hits,
            timeSeconds = timeSeconds,
            date = DateTime.Now.ToString("dd.MM HH:mm", CultureInfo.InvariantCulture)
        };

        List<RankingEntry> entries = LoadEntries(mode);
        entries.Add(newEntry);

        if (mode == GameMode.TimeLimit)
        {
            // Więcej zestrzelonych piłek = wyższa pozycja
            entries.Sort((a, b) =>
            {
                int cmp = b.hits.CompareTo(a.hits);
                return cmp != 0 ? cmp : a.timeSeconds.CompareTo(b.timeSeconds);
            });
        }
        else
        {
            // Krótszy czas wykonania zadania = wyższa pozycja
            entries.Sort((a, b) =>
            {
                int cmp = a.timeSeconds.CompareTo(b.timeSeconds);
                return cmp != 0 ? cmp : b.hits.CompareTo(a.hits);
            });
        }

        if (entries.Count > maxEntriesPerMode)
        {
            entries.RemoveRange(maxEntriesPerMode, entries.Count - maxEntriesPerMode);
        }

        SaveEntries(mode, entries);
        return entries.IndexOf(newEntry);
    }

    public List<RankingEntry> GetEntries(GameMode mode)
    {
        return LoadEntries(mode);
    }

    public string FormatLeaderboard(GameMode mode)
    {
        List<RankingEntry> entries = LoadEntries(mode);
        StringBuilder sb = new StringBuilder();

        string header = mode == GameMode.TimeLimit
            ? "RANKING TOP " + maxEntriesPerMode + " (NA CZAS)"
            : "RANKING TOP " + maxEntriesPerMode + " (TRAFIENIA)";

        sb.AppendLine(header);
        sb.AppendLine("-----------------------------");

        if (entries.Count == 0)
        {
            sb.AppendLine("Brak zapisanych wyników.");
            sb.AppendLine("Zagraj, aby zdobyć 1. miejsce!");
            return sb.ToString();
        }

        for (int i = 0; i < entries.Count; i++)
        {
            RankingEntry e = entries[i];
            if (mode == GameMode.TimeLimit)
            {
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0}. {1}  —  {2} pkt ({3})\n", i + 1, e.playerName, e.hits, e.date);
            }
            else
            {
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0}. {1}  —  {2:0.00} s ({3})\n", i + 1, e.playerName, e.timeSeconds, e.date);
            }
        }

        return sb.ToString().TrimEnd();
    }

    public void ClearRanking(GameMode mode)
    {
        PlayerPrefs.DeleteKey(GetStorageKey(mode));
        PlayerPrefs.Save();
    }

    public void ClearAllRankings()
    {
        PlayerPrefs.DeleteKey(KeyTimeLimit);
        PlayerPrefs.DeleteKey(KeyTargetHits);
        PlayerPrefs.Save();
    }

    private List<RankingEntry> LoadEntries(GameMode mode)
    {
        string json = PlayerPrefs.GetString(GetStorageKey(mode), string.Empty);
        if (string.IsNullOrEmpty(json))
        {
            return new List<RankingEntry>();
        }

        try
        {
            RankingListWrapper wrapper = JsonUtility.FromJson<RankingListWrapper>(json);
            return wrapper != null && wrapper.entries != null ? wrapper.entries : new List<RankingEntry>();
        }
        catch
        {
            return new List<RankingEntry>();
        }
    }

    private void SaveEntries(GameMode mode, List<RankingEntry> entries)
    {
        RankingListWrapper wrapper = new RankingListWrapper { entries = entries };
        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(GetStorageKey(mode), json);
        PlayerPrefs.Save();
    }

    private string GetStorageKey(GameMode mode)
    {
        return mode == GameMode.TimeLimit ? KeyTimeLimit : KeyTargetHits;
    }
}
