using System;
using System.Collections;
using UnityEngine;
using Unity.Notifications.Android;

namespace NeonSprint
{
    // Optional, bounded notifications. Milestones replace one scheduled reminder, never add an extra slot.
    public sealed class NeonNotificationManager : MonoBehaviour
    {
        const string ChannelId = "neon_daily_reminders";
        const string EnabledKey = "neon_notifications_enabled_v1";
        const string DailyCountKey = "neon_daily_notification_count_v1";
        const string QuietHoursKey = "neon_quiet_hours_enabled_v1";
        const string DoNotDisturbKey = "neon_do_not_disturb_all_day_v1";
        const string RecordDateKey = "neon_record_notification_date_v1";
        const string LastActiveKey = "neon_last_active_utc_ticks_v1";
        const string ReturnNoticeKey = "neon_return_notice_for_ticks_v1";
        const int FirstNotificationId = 74021;
        const int MaxNotificationsPerDay = 4;
        const int RecordNotificationOffset = 10;
        static readonly int[] TwoReminderHours = { 11, 19 };
        static readonly int[] ThreeReminderHours = { 10, 15, 20 };
        static readonly int[] FourReminderHours = { 9, 13, 17, 20 };

        public bool IsEnabled => PlayerPrefs.GetInt(EnabledKey, 0) == 1;
        public int DailyCount => Mathf.Clamp(PlayerPrefs.GetInt(DailyCountKey, 3), 2, MaxNotificationsPerDay);
        public bool QuietHoursEnabled => PlayerPrefs.GetInt(QuietHoursKey, 1) == 1;
        public bool DoNotDisturbAllDay => PlayerPrefs.GetInt(DoNotDisturbKey, 0) == 1;
        public bool HasPermission => AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed;
        public string StatusText { get; private set; } = "Bildirimler isteğe bağlıdır.";

        void Awake()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.Initialize();
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
            {
                Id = ChannelId,
                Name = "NEON SPRINT bildirimleri",
                Description = "Oyuncunun seçtiği sıklıkta, sessiz saatlere uyan bildirimler.",
                Importance = Importance.Default
            });
#endif
        }

        public void SetDailyCount(int count)
        {
            PlayerPrefs.SetInt(DailyCountKey, Mathf.Clamp(count, 2, MaxNotificationsPerDay));
            PlayerPrefs.Save();
            RefreshSchedule();
            StatusText = "Günlük bildirim sayısı: " + DailyCount + ".";
        }

        public void SetQuietHours(bool enabled)
        {
            PlayerPrefs.SetInt(QuietHoursKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            RefreshSchedule();
            StatusText = enabled ? "Sessiz saatler açık: 22.00–08.00." : "Sessiz saatler kapalı.";
        }

        public void SetDoNotDisturbAllDay(bool enabled)
        {
            PlayerPrefs.SetInt(DoNotDisturbKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            RefreshSchedule();
            StatusText = enabled ? "Rahatsız Etme açık; bildirimler durduruldu." : "Rahatsız Etme kapalı.";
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
            if (IsEnabled && HasPermission) { RefreshSchedule(); return; }
            StartCoroutine(RequestPermissionAndEnable());
#else
            StatusText = "Bildirimler yalnızca Android cihaz derlemesinde kullanılabilir.";
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        IEnumerator RequestPermissionAndEnable()
        {
            var request = new PermissionRequest();
            while (request.Status == PermissionStatus.RequestPending) yield return null;
            if (request.Status == PermissionStatus.Allowed)
            {
                PlayerPrefs.SetInt(EnabledKey, 1);
                PlayerPrefs.Save();
                RefreshSchedule();
                StatusText = "Bildirim izni verildi.";
            }
            else
            {
                PlayerPrefs.SetInt(EnabledKey, 0);
                PlayerPrefs.Save();
                CancelReminders();
                StatusText = "Bildirim izni verilmedi; bildirim gönderilmeyecek.";
            }
        }

        bool IsQuietTime(DateTime time)
        {
            if (!QuietHoursEnabled) return false;
            return time.Hour >= 22 || time.Hour < 8;
        }

        DateTime MoveOutsideQuietHours(DateTime time)
        {
            if (IsQuietTime(time))
            {
                DateTime morning = time.Date.AddHours(8);
                if (time.Hour >= 22) morning = morning.AddDays(1);
                return morning;
            }
            return time;
        }

        void ScheduleDailyReminders()
        {
            if (!IsEnabled || !HasPermission || DoNotDisturbAllDay) return;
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
                DateTime next = MoveOutsideQuietHours(DateTime.Today.AddHours(hours[i]));
                if (next <= DateTime.Now) next = MoveOutsideQuietHours(next.AddDays(1));
                var notification = new AndroidNotification
                {
                    Title = "NEON SPRINT",
                    Text = messages[i],
                    FireTime = next,
                    RepeatInterval = TimeSpan.FromDays(1),
                    ShouldAutoCancel = true
                };
                AndroidNotificationCenter.SendNotificationWithExplicitID(notification, ChannelId, FirstNotificationId + i);
            }
        }

        const string DailyRewardNoticeDateKey = "neon_daily_reward_notice_date_v1";

        // One notification per local day when a daily task first becomes claimable.
        public void NotifyDailyRewardReady(string taskTitle)
        {
            if (!IsEnabled || !HasPermission || DoNotDisturbAllDay) return;
            string today = DateTime.Now.ToString("yyyyMMdd");
            if (PlayerPrefs.GetString(DailyRewardNoticeDateKey, "") == today) return;
            string detail = string.IsNullOrWhiteSpace(taskTitle) ? "Günlük görev" : taskTitle;
            SchedulePriorityMessage("GÜNLÜK ÖDÜL HAZIR", detail + " görevini tamamladın. Ödülünü istediğinde alabilirsin.", DateTime.Now.AddMinutes(2));
            PlayerPrefs.SetString(DailyRewardNoticeDateKey, today);
            PlayerPrefs.Save();
        }

        // Called only after a genuine personal-best update. It replaces the last daily reminder slot.
        public void NotifyNewRecord(int score)
        {
            if (!IsEnabled || !HasPermission || DoNotDisturbAllDay) return;
            string today = DateTime.Now.ToString("yyyyMMdd");
            if (PlayerPrefs.GetString(RecordDateKey, "") == today) return;

            int slotId = FirstNotificationId + DailyCount - 1;
            AndroidNotificationCenter.CancelNotification(slotId);
            DateTime fireTime = MoveOutsideQuietHours(DateTime.Now.AddSeconds(3));
            var notification = new AndroidNotification
            {
                Title = "YENİ REKOR! 🏆",
                Text = "Tebrikler! Kişisel rekorun " + score.ToString("N0") + " puana yükseldi.",
                FireTime = fireTime,
                ShouldAutoCancel = true
            };
            AndroidNotificationCenter.SendNotificationWithExplicitID(notification, ChannelId, slotId);
            PlayerPrefs.SetString(RecordDateKey, today);
            PlayerPrefs.Save();
        }

        // Schedule one gentle return message seven days after leaving; resuming cancels it.
        void OnApplicationPause(bool paused)
        {
            if (paused && IsEnabled && HasPermission && !DoNotDisturbAllDay)
                SchedulePriorityMessage("NEON SPRINT", "Yeni bir bölüm hazır. İstersen kaldığın yerden devam edebilirsin.", DateTime.Now.AddDays(7));
        }

        // Call only with a real, configured seasonal event and its actual start/end dates.
        public void ScheduleSeasonMessage(string title, string message, DateTime fireTime)
        {
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(message)) return;
            if (!IsEnabled || !HasPermission || DoNotDisturbAllDay || fireTime <= DateTime.Now) return;
            SchedulePriorityMessage(title, message, fireTime);
        }

        // Priority messages reuse the final selected reminder slot; no extra daily slot is created.
        public void SchedulePriorityMessage(string title, string message, DateTime fireTime)
        {
            if (!IsEnabled || !HasPermission || DoNotDisturbAllDay) return;
            int slotId = FirstNotificationId + DailyCount - 1;
            AndroidNotificationCenter.CancelNotification(slotId);
            var notification = new AndroidNotification
            {
                Title = title,
                Text = message,
                FireTime = MoveOutsideQuietHours(fireTime),
                ShouldAutoCancel = true
            };
            AndroidNotificationCenter.SendNotificationWithExplicitID(notification, ChannelId, slotId);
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
            RefreshSchedule();
        }
#endif

        void RefreshSchedule()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            CancelReminders();
            if (!IsEnabled || !HasPermission || DoNotDisturbAllDay) return;
            ScheduleDailyReminders();
#endif
        }

        void CancelReminders()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            for (int i = 0; i < MaxNotificationsPerDay; i++)
                AndroidNotificationCenter.CancelNotification(FirstNotificationId + i);
#endif
        }
    }
}
