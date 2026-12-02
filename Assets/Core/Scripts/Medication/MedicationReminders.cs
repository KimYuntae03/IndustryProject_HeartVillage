#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using System;
using System.Collections;
using Unity.Notifications;
using UnityEngine;

public sealed class MedicationReminders : MonoBehaviour
{
    private const string Message = "약 드실 시간이에요! 💊";
    private const string Channel = "medication";
    private bool initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        var reminders = new GameObject(nameof(MedicationReminders));
        DontDestroyOnLoad(reminders);
        reminders.AddComponent<MedicationReminders>();
    }

    private void OnEnable() => LocalPlayerProfile.Saved += RefreshSchedule;
    private void OnDisable() => LocalPlayerProfile.Saved -= RefreshSchedule;

    private IEnumerator Start()
    {
        var args = NotificationCenterArgs.Default;
        args.AndroidChannelId = Channel;
        args.AndroidChannelName = "복약 알림";
        args.AndroidChannelDescription = "설정한 복약 시간에 알립니다.";
        args.PresentationOptions = NotificationPresentation.Alert | NotificationPresentation.Sound;
        NotificationCenter.Initialize(args);
        var permission = NotificationCenter.RequestPermission();
        yield return permission;

        // 권한 응답을 기다리는 동안 저장된 정보까지 포함해 최신 시간을 적용한다.
        initialized = true;
        RefreshSchedule();

#if UNITY_ANDROID
        const string askedKey = "HeartVillage.Medication.ExactAlarmRequested";
        if (permission.Status == NotificationsPermissionStatus.Granted &&
            !Unity.Notifications.Android.AndroidNotificationCenter.UsingExactScheduling &&
            !PlayerPrefs.HasKey(askedKey))
        {
            PlayerPrefs.SetInt(askedKey, 1);
            PlayerPrefs.Save();
            Unity.Notifications.Android.AndroidNotificationCenter.RequestExactScheduling();
        }
#endif
    }

    private void RefreshSchedule()
    {
        if (!initialized) return;
        var minutes = MedicationSchedule.GetMinutes(LocalPlayerProfile.Load());

#if UNITY_ANDROID
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        using var receiver = new AndroidJavaClass("com.heartvillage.medication.MedicationAlarm");
        receiver.CallStatic("configure", activity, minutes, Channel, Message);
#else
        const string countKey = "HeartVillage.Medication.ScheduledNotificationCount";
        // 이전 버전에서 고정으로 예약하던 세 알림도 최초 갱신 시 취소한다.
        int previousCount = PlayerPrefs.GetInt(countKey, 3);
        for (int i = 0; i < previousCount; i++)
            NotificationCenter.CancelScheduledNotification(9400 + i);

        for (int i = 0; i < minutes.Length; i++)
        {
            var notification = new Notification
            {
                Identifier = 9400 + i,
                Title = Application.productName,
                Text = Message,
                ShowInForeground = true
            };
            var time = DateTime.Today.AddMinutes(minutes[i]);
            if (time <= DateTime.Now) time = time.AddDays(1);
            NotificationCenter.ScheduleNotification(notification,
                new NotificationDateTimeSchedule(time, NotificationRepeatInterval.Daily));
        }
        PlayerPrefs.SetInt(countKey, minutes.Length);
        PlayerPrefs.Save();
#endif
    }
}
#endif
