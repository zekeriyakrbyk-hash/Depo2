using System;
using System.Collections;
using UnityEngine;
using Unity.Notifications.Android;

namespace NeonSprint
{
    // Local Android reminders. Nothing is scheduled until the player explicitly opts in.
    public sealed class NeonNotificationManager : MonoBehaviour
    {
        const string ChannelId = "neon_daily_reminders";
        const string EnabledKey = "neon_notifications_enabled_v1";
        const string NotificationIdKey = "neon_daily_notification_id_v1";
        const int DailyNotificationId = 74021;
        const int ReminderHour = 19;

        public bool IsEnabled => PlayerPrefs.GetInt(EnabledKey, 0) == 1;
        public bool HasPermission => AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed;
        public string StatusText { get; private set; } = "Bildirimler isteğe bağlıdır.";

        void Awake()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.Initialize();
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
            {
                Id = ChannelId,
                Name = "Günlük hatırlatmalar",
                Description = "Oyuncunun açmayı seçtiği günlük görev hatırlatmaları.",
                Importance = Importance.Default
            });
#endif
        }

        public void SetEnabled(bool enabled)
        {
            if (!enabled)
            {
                PlayerPrefs.SetInt(EnabledKey, 0);
                PlayerPrefs.Save();
                CancelReminder();
                StatusText = "Bildirimler kapatıldı.";
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsEnabled && HasPermission)
            {
                ScheduleDailyReminder();
                StatusText = "Günlük hatırlatma açık.";
                return;
            }
            StartCoroutine(RequestPermissionAndEnable());
#else
            StatusText = "Bildirimler yalnızca Android cihaz derlemesinde kullanılabilir.";
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        IEnumerator RequestPermissionAndEnable()
        {
            var request = new PermissionRequest();
            while (request.Status == PermissionStatus.RequestPending)
                yield return null;

            if (request.Status == PermissionStatus.Allowed)
            {
                PlayerPrefs.SetInt(EnabledKey, 1);
                PlayerPrefs.Save();
                ScheduleDailyReminder();
                StatusText = "Bildirim izni verildi. Her gün en fazla bir hatırlatma gönderilecek.";
            }
            else
            {
                PlayerPrefs.SetInt(EnabledKey, 0);
                PlayerPrefs.Save();
                CancelReminder();
                StatusText = "Bildirim izni verilmedi; bildirim gönderilmeyecek.";
            }
        }

        void ScheduleDailyReminder()
        {
            if (!IsEnabled || !HasPermission) return;

            int savedId = PlayerPrefs.GetInt(NotificationIdKey, DailyNotificationId);
            var existing = AndroidNotificationCenter.CheckScheduledNotificationStatus(savedId);
            if (existing == NotificationStatus.Scheduled) return;

            DateTime next = DateTime.Today.AddHours(ReminderHour);
            if (next <= DateTime.Now) next = next.AddDays(1);

            var notification = new AndroidNotification
            {
                Title = "NEON SPRINT",
                Text = "Günlük görevlerin yenilendi. Hazır olduğunda yeni koşuna başlayabilirsin.",
                FireTime = next,
                RepeatInterval = TimeSpan.FromDays(1),
                ShouldAutoCancel = true
            };
            AndroidNotificationCenter.SendNotificationWithExplicitID(
                notification, ChannelId, DailyNotificationId);
            PlayerPrefs.SetInt(NotificationIdKey, DailyNotificationId);
            PlayerPrefs.Save();
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus || !IsEnabled) return;
            if (!HasPermission)
            {
                PlayerPrefs.SetInt(EnabledKey, 0);
                PlayerPrefs.Save();
                CancelReminder();
                StatusText = "Cihaz ayarlarında bildirim izni kapatılmış.";
                return;
            }
            ScheduleDailyReminder();
        }
#endif

        void CancelReminder()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            int id = PlayerPrefs.GetInt(NotificationIdKey, DailyNotificationId);
            AndroidNotificationCenter.CancelNotification(id);
            PlayerPrefs.SetInt(NotificationIdKey, DailyNotificationId);
            PlayerPrefs.Save();
#endif
        }
    }
}