using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public sealed class ServerSync : MonoBehaviour
{
    private const string PlayerIdKey = "HeartVillage.PlayerId";
    private const string EditorServerUrl = "http://127.0.0.1:8000";
    private const string BuildServerUrl = "http://192.168.0.2:8000";
    private const float Debounce = 1.5f;
    private const float RetryDelay = 30f;

    [Serializable]
    private class RecordDto
    {
        public string category;
        public string date;
        public bool hasAccuracy;
        public double accuracy;
    }

    [Serializable]
    private class SyncPayload
    {
        public string name;
        public int heartPoints;
        public List<RecordDto> records = new List<RecordDto>();
    }

    private static readonly string[] CategoryNames = { "breathing", "exercise", "medication", "diet" };
    private static ServerSync instance;

    private bool sending;
    private bool pending;
    private float sendAt = -1f;

    public static string LastStatus { get; private set; } = "대기 중";

    public static string ServerUrl
    {
        get
        {
#if UNITY_EDITOR
            return EditorServerUrl;
#else
            return BuildServerUrl;
#endif
        }
    }

    public static string PlayerId
    {
        get
        {
            string id = PlayerPrefs.GetString(PlayerIdKey, "");
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString();
                PlayerPrefs.SetString(PlayerIdKey, id);
                PlayerPrefs.Save();
            }
            return id;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("ServerSync");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ServerSync>();
    }

    public static void SyncNow()
    {
        if (instance != null) instance.RequestSync();
    }

    private void OnEnable()
    {
        HealthScoreData.Changed += RequestSync;
        VillagePlayerData.Changed += RequestSync;
    }

    private void OnDisable()
    {
        HealthScoreData.Changed -= RequestSync;
        VillagePlayerData.Changed -= RequestSync;
    }

    private void Start()
    {
        RequestSync();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused) RequestSync();
    }

    private void RequestSync()
    {
        sendAt = Time.unscaledTime + Debounce;
    }

    private void Update()
    {
        if (sendAt < 0f || Time.unscaledTime < sendAt) return;
        sendAt = -1f;
        if (sending)
        {
            pending = true;
            return;
        }
        StartCoroutine(Send());
    }

    private IEnumerator Send()
    {
        sending = true;
        string json = JsonUtility.ToJson(BuildPayload());
        string url = $"{ServerUrl}/players/{PlayerId}/sync";

        using (var request = new UnityWebRequest(url, "PUT"))
        {
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 5;

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                LastStatus = "동기화 완료 " + DateTime.Now.ToString("HH:mm:ss");
                Debug.Log("[ServerSync] " + request.downloadHandler.text);
            }
            else
            {
                LastStatus = "동기화 실패";
                Debug.LogWarning($"[ServerSync] {request.error} ({url})");
                if (!pending) sendAt = Time.unscaledTime + RetryDelay;
            }
        }

        sending = false;
        if (pending)
        {
            pending = false;
            RequestSync();
        }
    }

    private static SyncPayload BuildPayload()
    {
        var payload = new SyncPayload
        {
            name = VillagePlayerData.PlayerName,
            heartPoints = VillagePlayerData.HeartPoints
        };

        foreach (var r in HealthScoreData.GetAllRecords())
        {
            int index = (int)r.category;
            if (index < 0 || index >= CategoryNames.Length) continue;
            payload.records.Add(new RecordDto
            {
                category = CategoryNames[index],
                date = r.date,
                hasAccuracy = r.hasAccuracy,
                accuracy = r.accuracy
            });
        }

        return payload;
    }
}