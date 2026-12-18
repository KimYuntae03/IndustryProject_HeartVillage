using System;
using System.Collections.Generic;
using UnityEngine;

public class DataManager : MonoBehaviour
{
    [Serializable]
    private class PlayLogEntry
    {
        public string gameId;
        public int zoneId;
        public bool success;
        public float score;
        public float playSeconds;
        public string playedAt;
        public bool hasHealthAccuracy;
        public float healthAccuracy;
    }

    [Serializable]
    private class SaveData
    {
        public int heartPoint;
        public List<PlayLogEntry> playLogs = new List<PlayLogEntry>();
    }

    private const string SaveKey = "HV_SaveData";
    private const int BaseReward = 10;
    private const int NewRecordBonus = 5;

    private static DataManager instance;
    private SaveData data;

    public event Action OnDataChanged;

    public static DataManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("DataManager");
                instance = go.AddComponent<DataManager>();
            }
            return instance;
        }
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    void Load()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
        if (data == null) data = new SaveData();
        if (data.playLogs == null) data.playLogs = new List<PlayLogEntry>();
        MigrateLegacyHeartPoints();
    }

    void MigrateLegacyHeartPoints()
    {
        if (data.heartPoint <= 0) return;
        if (VillagePlayerData.AddHeartPoints(data.heartPoint))
        {
            data.heartPoint = 0;
            Save();
        }
    }

    void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public SaveOutcome SaveResult(MinigameResult result)
    {
        DateTime playedAt = DateTime.Now;
        float previousBest = GetBestScore(result.gameId);
        bool isNewRecord = result.score > previousBest;
        bool eligible = result.success || result.rewardOnFail;
        int baseAmount = eligible ? BaseReward : 0;
        int bonus = (eligible && result.allowBonus && isNewRecord) ? NewRecordBonus : 0;
        int total = baseAmount + bonus;

        data.playLogs.Add(new PlayLogEntry
        {
            gameId = result.gameId,
            zoneId = result.zoneId,
            success = result.success,
            score = result.score,
            playSeconds = result.playSeconds,
            playedAt = playedAt.ToString("yyyy-MM-ddTHH:mm:ss"),
            hasHealthAccuracy = result.hasHealthAccuracy,
            healthAccuracy = result.healthAccuracy
        });
        Save();

        if (total > 0 && !VillagePlayerData.AddHeartPoints(total))
        {
            Debug.LogWarning("하트 포인트 보유 한도를 초과해 보상을 지급하지 못했습니다.");
            baseAmount = 0;
            bonus = 0;
            total = 0;
        }

        if (result.gameId == "breathing")
            HealthScoreData.RecordBest(HealthCategory.Breathing, playedAt,
                result.hasHealthAccuracy ? (double?)result.healthAccuracy : null);

        OnDataChanged?.Invoke();

        return new SaveOutcome
        {
            baseReward = baseAmount,
            bonus = bonus,
            total = total,
            isNewRecord = isNewRecord,
            bestScore = Mathf.Max(previousBest, result.score)
        };
    }

    public int GetHeartPoint()
    {
        return VillagePlayerData.HeartPoints;
    }

    public float GetBestScore(string gameId)
    {
        float best = 0f;
        foreach (PlayLogEntry log in data.playLogs)
        {
            if (log.gameId == gameId && log.score > best) best = log.score;
        }
        return best;
    }

    public int GetTodaySuccessCount(string gameId)
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        int count = 0;
        foreach (PlayLogEntry log in data.playLogs)
        {
            if (log.gameId == gameId && log.success && log.playedAt.StartsWith(today)) count++;
        }
        return count;
    }

    public void ResetAll()
    {
        HealthScoreData.ClearCategory(HealthCategory.Breathing);
        data = new SaveData();
        Save();
        OnDataChanged?.Invoke();
    }
}