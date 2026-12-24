using System;
using System.Collections;
using UnityEngine;
using Unity.Notifications.Android;

namespace NeonSprint
{
    // Optional, bounded local reminders. The player chooses whether they are enabled and how many arrive per day.
    public sealed class NeonNotificationManager : MonoBehaviour
    {
        const string ChannelId = "neon_daily_reminders";
        const string EnabledKey = "neon_notifications_enabled_v1";
        const string DailyCountKey = "neon_daily_notification_count_v1";
        const int FirstNotificationId = 74021;
        const int MaxNotificationsPerDay = 4;

        static readonly int[] TwoReminderHours = { 11, 19 };
        static readonly int[] ThreeReminderHours = { 10, 15, 20 };
        static readonly int[] FourReminderHours = { 9, 13, 17, 20 };

        public bool IsEnabled => PlayerPrefs.GetInt(EnabledKey, 0) == 1;
        public int DailyCount => Mathf.Clamp(PlayerPrefs.GetInt(DailyCountKey, 3), 2, MaxNotificationsPerDay);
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
                Description = "Oyuncunun seçtiği sıklıkta, günde en fazla dört hatırlatma.",
                Importance = Importance.Default
            });
#endif
        }

        public void SetDailyCount(int count)
        {
            int safeCount = Mathf.Clamp(count, 2, MaxNotificationsPerDay);
            PlayerPrefs.SetInt(DailyCountKey, safeCount);
            PlayerPrefs.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsEnabled && HasPermission) ScheduleDailyReminders();
#endif
            StatusText = "Günlük bildirim sayısı: " + safeCount + ".";
        }

        public void SetEnabled(bool enabled)
        {
            if (!enabled)
            {
                PlayerPrefs.SetInt(EnabledKey, 0);
                PlayerPrefs.Save();
                CancelReminders();
                StatusText = "Bildirimler kapatıldı.";
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsEnabled && HasPermission)
            {
                ScheduleDailyReminders();
                StatusText = "Günde " + DailyCount + " bildirim açık.";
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
                ScheduleDailyReminders();
                StatusText = "İzin verildi. Günde " + DailyCount + " bildirim planlandı.";
            }
            else
            {
                PlayerPrefs.SetInt(EnabledKey, 0);
                PlayerPrefs.Save();
                CancelReminders();
                StatusText = "Bildirim izni verilmedi; bildirim gönderilmeyecek.";
            }
        }

        void ScheduleDailyReminders()
        {
            if (!IsEnabled || !HasPermission) return;

            CancelReminders();
            int[] hours = DailyCount == 2 ? TwoReminderHours :
                          DailyCount == 4 ? FourReminderHours : ThreeReminderHours;
            string[] messages =
            {
                "Günlük görevlerine göz atabilirsin. Uygun olduğunda oyuna dön.",
                "Bölüm ilerlemeni görmek istersen NEON SPRINT seni bekliyor.",
                "Yeni bir koşu için hazır olduğunda günlük hedeflerini tamamlayabilirsin.",
                "İstersen bugünkü görevlerini tamamlayıp ilerlemeni kaydedebilirsin."
            };

            for (int i = 0; i < hours.Length; i++)
            {
                DateTime next = DateTime.Today.AddHours(hours[i]);
                if (next <= DateTime.Now) next = next.AddDays(1);

                var notification = new AndroidNotification
                {
                    Title = "NEON SPRINT",
                    Text = messages[i],
                    FireTime = next,
                    RepeatInterval = TimeSpan.FromDays(1),
                    ShouldAutoCancel = true
                };
                AndroidNotificationCenter.SendNotificationWithExplicitID(
                    notification, ChannelId, FirstNotificationId + i);
            }
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus || !IsEnabled) return;
            if (!HasPermission)
            {
                PlayerPrefs.SetInt(EnabledKey, 0);
                PlayerPrefs.Save();
                CancelReminders();
                StatusText = "Cihaz ayarlarında bildirim izni kapatılmış.";
                return;
            }
            ScheduleDailyReminders();
        }
#endif

        void CancelReminders()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            for (int i = 0; i < MaxNotificationsPerDay; i++)
                AndroidNotificationCenter.CancelNotification(FirstNotificationId + i);
#endif
        }
    }
}