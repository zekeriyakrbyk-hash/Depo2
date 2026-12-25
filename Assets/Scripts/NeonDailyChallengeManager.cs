using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSprint
{
    [Serializable]
    public sealed class NeonDailyTask
    {
        public string id;
        public string title;
        public string description;
        public int target;
        public int progress;
        public int reward;
        public bool claimed;
        public bool Complete => progress >= target;
    }

    [Serializable]
    public sealed class NeonLeaderboardEntry
    {
        public string player;
        public int score;
        public string date;
    }

    // Local-first daily challenge and leaderboard cache. Global rankings require a trusted backend.
    public sealed class NeonDailyChallengeManager : MonoBehaviour
    {
        const string DayKey = "neon-daily-date";
        const string TasksKey = "neon-daily-tasks-v1";
        const string BoardKey = "neon-local-leaderboard-v1";
        const string StreakDayKey = "neon-active-streak-day-v1";
        const string CurrentStreakKey = "neon-active-streak-current-v1";
        const string BestStreakKey = "neon-active-streak-best-v1";
        readonly List<NeonDailyTask> tasks = new List<NeonDailyTask>();
        readonly List<NeonLeaderboardEntry> board = new List<NeonLeaderboardEntry>();
        public IReadOnlyList<NeonDailyTask> Tasks => tasks;
        public IReadOnlyList<NeonLeaderboardEntry> LocalLeaderboard => board;
        public List<NeonLeaderboardEntry> DailyLeaderboard => board.FindAll(e => e.date == Today);
        public List<NeonLeaderboardEntry> WeeklyLeaderboard
        {
            get
            {
                DateTime monday = DateTime.Now.Date.AddDays(-(((int)DateTime.Now.DayOfWeek + 6) % 7));
                return board.FindAll(e => DateTime.TryParse(e.date, out DateTime d) && d.Date >= monday);
            }
        }
        public void RefreshToday() { EnsureToday(); }
        public int CompletedCount { get; private set; }
        public string Today => DateTime.Now.ToString("yyyy-MM-dd");
        public int CurrentActiveDayStreak => PlayerPrefs.GetInt(CurrentStreakKey, 0);
        public int BestActiveDayStreak => PlayerPrefs.GetInt(BestStreakKey, 0);

        // A missed day does not remove rewards or challenge progress.
        public void RecordActiveDay()
        {
            string today = Today;
            string previous = PlayerPrefs.GetString(StreakDayKey, "");
            if (previous == today) return;
            int current = PlayerPrefs.GetInt(CurrentStreakKey, 0);
            if (DateTime.TryParse(previous, out DateTime previousDate) &&
                previousDate.Date == DateTime.Now.Date.AddDays(-1)) current++;
            else current = 1;
            PlayerPrefs.SetString(StreakDayKey, today);
            PlayerPrefs.SetInt(CurrentStreakKey, current);
            PlayerPrefs.SetInt(BestStreakKey, Mathf.Max(PlayerPrefs.GetInt(BestStreakKey, 0), current));
            PlayerPrefs.Save();
        }

        void Awake()
        {
            LoadTasks();
            LoadBoard();
        }

        public void RecordDistance(int metres) { AddProgress("distance", metres); }
        public void RecordGems(int count) { AddProgress("gems", count); }
        public void RecordStages(int count) { AddProgress("stages", count); }
        public void RecordScore(int score) { AddProgress("score", score); }

        void AddProgress(string id, int amount)
        {
            if (amount <= 0) return;
            EnsureToday();
            NeonDailyTask task = tasks.Find(t => t.id == id);
            if (task == null || task.claimed) return;
            int before = task.progress;
            task.progress = Mathf.Min(task.target, task.progress + amount);
            if (before < task.target && task.Complete)
            {
                CompletedCount++;
#if UNITY_ANDROID && !UNITY_EDITOR
                NeonNotificationManager notice = FindObjectOfType<NeonNotificationManager>();
                if (notice != null) notice.NotifyDailyRewardReady(task.title);
#endif
            }
            SaveTasks();
        }

        public bool ClaimReward(string id, NeonCosmeticStore store, out string message)
        {
            EnsureToday();
            NeonDailyTask task = tasks.Find(t => t.id == id);
            if (task == null || !task.Complete || task.claimed)
            {
                message = "Görev henüz tamamlanmadı veya ödülü alındı.";
                return false;
            }
            task.claimed = true;
            if (store) store.AddEarnedCrystals(task.reward);
            SaveTasks();
            message = task.reward + " kristal günlük görev ödülü alındı.";
            return true;
        }

        public void SubmitRun(int score)
        {
            if (score <= 0) return;
            LoadBoard();
            string today = Today;
            board.Add(new NeonLeaderboardEntry { player = "Bu Cihaz", score = score, date = today });
            board.Sort((a, b) => b.score.CompareTo(a.score));
            if (board.Count > 100) board.RemoveRange(100, board.Count - 100);
            PlayerPrefs.SetString(BoardKey, JsonUtility.ToJson(new BoardData { entries = board }));
            PlayerPrefs.Save();
        }

        void EnsureToday()
        {
            if (PlayerPrefs.GetString(DayKey, "") == Today && tasks.Count > 0) return;
            tasks.Clear();
            int seed = int.Parse(DateTime.Now.ToString("yyyyMMdd"));
            tasks.Add(new NeonDailyTask { id = "distance", title = "Şehir turu", description = "Toplam 1.200 metre koş", target = 1200 + (seed % 3) * 200, reward = 35 });
            tasks.Add(new NeonDailyTask { id = "gems", title = "Enerji avcısı", description = "45 enerji kristali topla", target = 45 + (seed % 4) * 5, reward = 30 });
            tasks.Add(new NeonDailyTask { id = "stages", title = "Bölge kâşifi", description = "2 bölüm tamamla", target = 2 + seed % 2, reward = 50 });
            PlayerPrefs.SetString(DayKey, Today);
            CompletedCount = 0;
            SaveTasks();
        }

        void LoadTasks()
        {
            if (PlayerPrefs.GetString(DayKey, "") == Today)
            {
                string json = PlayerPrefs.GetString(TasksKey, "");
                TaskData data = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<TaskData>(json);
                if (data != null && data.items != null) tasks.AddRange(data.items);
            }
            EnsureToday();
            CompletedCount = tasks.FindAll(t => t.Complete).Count;
        }

        void SaveTasks()
        {
            PlayerPrefs.SetString(TasksKey, JsonUtility.ToJson(new TaskData { items = tasks }));
            PlayerPrefs.Save();
        }

        void LoadBoard()
        {
            board.Clear();
            string json = PlayerPrefs.GetString(BoardKey, "");
            BoardData data = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<BoardData>(json);
            if (data != null && data.entries != null) board.AddRange(data.entries);
        }

        [Serializable] sealed class TaskData { public List<NeonDailyTask> items; }
        [Serializable] sealed class BoardData { public List<NeonLeaderboardEntry> entries; }
    }
}