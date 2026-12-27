using System;
using UnityEngine;

namespace NeonSprint
{
    // Runtime UI is deliberately code-driven so the first Unity scene needs no hand-wired Canvas.
    public sealed class NeonMenuController : MonoBehaviour
    {
        enum Page { Home, Store, Daily, Settings, Radio }
        Page page = Page.Home;
        NeonGameManager game;
        NeonCosmeticStore store;
        NeonAudioSettings audioSettings;
        NeonRadioManager radio;
        NeonMonetizationBridge monetization;
        NeonDailyChallengeManager dailyChallenges;
        NeonNotificationManager notifications;
        string notice = "Hazır";
        Vector2 storeScroll;
        int selectedTab;
        int leaderboardTab;
        float lastBack;

        void Awake()
        {
            game = FindFirstObjectByType<NeonGameManager>();
            store = FindFirstObjectByType<NeonCosmeticStore>();
            audioSettings = FindFirstObjectByType<NeonAudioSettings>();
            radio = FindFirstObjectByType<NeonRadioManager>();
            monetization = FindFirstObjectByType<NeonMonetizationBridge>();
            if (monetization == null) monetization = gameObject.AddComponent<NeonMonetizationBridge>();
            monetization.StatusChanged += OnMonetizationStatus;
            dailyChallenges = FindFirstObjectByType<NeonDailyChallengeManager>();
            notifications = FindFirstObjectByType<NeonNotificationManager>();
            if (notifications == null) notifications = gameObject.AddComponent<NeonNotificationManager>();
            if (audioSettings == null) audioSettings = gameObject.AddComponent<NeonAudioSettings>();
            if (radio == null) radio = gameObject.AddComponent<NeonRadioManager>();
            radio.StatusChanged += OnRadioStatus;
            radio.StationsLoaded += OnStations;
            if (game != null) game.StateChanged += OnGameStateChanged;
        }

        void OnDestroy()
        {
            if (radio != null) { radio.StatusChanged -= OnRadioStatus; radio.StationsLoaded -= OnStations; }
            if (game != null) game.StateChanged -= OnGameStateChanged;
            if (monetization != null) monetization.StatusChanged -= OnMonetizationStatus;
        }

        void OnGameStateChanged(NeonGameManager.State state)
        {
            if (state != NeonGameManager.State.Over) return;

            // Keep full-screen ads at a natural break, no more than once every three runs
            // and at most three times per local day.
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            const string dateKey = "neon-interstitial-date";
            const string countKey = "neon-interstitial-daily-count";
            const string runKey = "neon-interstitial-run-count";
            if (PlayerPrefs.GetString(dateKey, "") != today)
            {
                PlayerPrefs.SetString(dateKey, today);
                PlayerPrefs.SetInt(countKey, 0);
            }

            int completedRuns = PlayerPrefs.GetInt(runKey, 0) + 1;
            PlayerPrefs.SetInt(runKey, completedRuns);
            int shownToday = PlayerPrefs.GetInt(countKey, 0);
            if (completedRuns % 3 == 0 && shownToday < 3 && monetization != null)
            {
                monetization.ShowInterstitial(shown =>
                {
                    if (!shown) return;
                    string callbackToday = DateTime.Now.ToString("yyyy-MM-dd");
                    if (PlayerPrefs.GetString(dateKey, "") != callbackToday)
                    {
                        PlayerPrefs.SetString(dateKey, callbackToday);
                        PlayerPrefs.SetInt(countKey, 0);
                    }
                    PlayerPrefs.SetInt(countKey, Mathf.Min(3, PlayerPrefs.GetInt(countKey, 0) + 1));
                    PlayerPrefs.Save();
                });
                PlayerPrefs.Save();
            }
            else PlayerPrefs.Save();
        }

        void OnRadioStatus(string value) { notice = value; }
        void OnMonetizationStatus(string value) { notice = value; }
        void OnStations(RadioStation[] stations)
        {
            if (stations == null || stations.Length == 0) notice = "Yakında uygun müzik istasyonu bulunamadı.";
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || (Input.GetKeyDown(KeyCode.Backspace)))
            {
                if (page != Page.Home) page = Page.Home;
                else if (game != null && game.IsRunning) game.Pause();
            }
        }

        void OnGUI()
        {
            // Fit the portrait layout inside Android's safe area (notches, cutouts and gesture bars).
            Rect safe = Screen.safeArea;
            if (safe.width < 1f || safe.height < 1f)
                safe = new Rect(0f, 0f, Screen.width, Screen.height);
            float safeTop = Screen.height - safe.yMax; // IMGUI uses a top-left origin.
            float uiScale = Mathf.Min(safe.width / 900f, safe.height / 1600f);
            float offsetX = safe.x + (safe.width - 900f * uiScale) * 0.5f;
            float offsetY = safeTop + (safe.height - 1600f * uiScale) * 0.5f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(offsetX, offsetY, 0f),
                Quaternion.identity, Vector3.one * uiScale);
            GUI.skin.label.fontSize = 30;
            GUI.skin.button.fontSize = 30;
            GUI.skin.box.fontSize = 28;
            GUI.skin.toggle.fontSize = 26;

            float w = 780, x = 60;
            GUI.Box(new Rect(x, 35, w, 145), "NEON SPRINT");
            if (game != null && game.CurrentState == NeonGameManager.State.Paused)
            {
                GUI.Box(new Rect(x, 300, w, 700), "DURAKLATILDI");
                if (Button(x + 90, 500, 600, 100, "DEVAM ET")) game.Resume();
                if (Button(x + 90, 650, 600, 85, "ANA MENÜ")) page = Page.Home;
                return;
            }
            if (game != null && game.CurrentState == NeonGameManager.State.Over)
            {
                GUI.Box(new Rect(x, 300, w, 760), "KOŞU TAMAMLANDI");
                GUI.Label(new Rect(x + 80, 430, 620, 70), "Skor: " + game.CurrentScore);
                if (game.CanRewardedContinue && monetization != null)
                {
                    if (Button(x + 90, 570, 600, 100, "REKLAM İZLE - 1 KEZ DEVAM ET"))
                        monetization.ShowRewarded(() =>
                        {
                            if (game != null) game.ContinueAfterRewardedAd();
                        });
                }
                else
                {
                    GUI.Label(new Rect(x + 90, 570, 600, 70), "Bu koşuda devam hakkı kullanıldı.");
                }
                if (Button(x + 90, 720, 600, 85, "ANA MENÜ")) page = Page.Home;
                return;
            }
            if (game != null && game.IsRunning)
            {
                GUI.Label(new Rect(x + 20, 190, 340, 50), "SKOR  " + game.CurrentScore);
                GUI.Label(new Rect(x + 20, 245, 520, 48), "BÖLÜM " + game.CurrentStageNumber + "  •  " + game.CurrentStageName);
                GUI.Label(new Rect(x + 20, 300, 520, 48), game.StoryObjective + "  •  kuleyi etkinleştir");
                if (Button(x + 540, 190, 220, 65, "DURAKLAT")) game.Pause();
                return;
            }

            if (page == Page.Home)
            {
                GUI.Box(new Rect(x, 240, w, 760), "ANA MENÜ");
                if (Button(x + 90, 340, 600, 100, "KOŞUYA BAŞLA"))
                {
                    if (game != null) game.StartRun();
                    else notice = "Oyun yöneticisi sahnede bulunamadı.";
                }
                if (Button(x + 90, 480, 600, 85, "MAĞAZA")) page = Page.Store;
                if (Button(x + 90, 595, 600, 85, "GÜNLÜK GÖREVLER / SIRALAMA")) page = Page.Daily;
                if (Button(x + 90, 710, 600, 85, "RADYO")) { page = Page.Radio; if (radio != null) radio.FindNearbyStations(); }
                if (Button(x + 90, 825, 600, 85, "AYARLAR")) page = Page.Settings;
                GUI.Label(new Rect(x + 40, 850, 700, 55), notice);
                GUI.Label(new Rect(x + 40, 930, 700, 45), "Kristal: " + (store != null ? store.Wallet : 0));
                GUI.Label(new Rect(x + 40, 1035, 700, 150), "HİKÂYE: Şehrin sinyal kuleleri sustu. Her bölgedeki 5 enerji çekirdeğini topla, bölümün hız sınırına ulaş ve sıradaki bölgenin sinyal kulesini yeniden çalıştır.");
                GUI.Label(new Rect(x + 40, 1195, 700, 100), "Her tamamlanan bölge yeni bir çevreyi ve daha zorlu bir koşuyu açar.");
            }
            else if (page == Page.Store) DrawStore(x, w);
            else if (page == Page.Daily) DrawDaily(x, w);
            else if (page == Page.Settings) DrawSettings(x, w);
            else if (page == Page.Radio) DrawRadio(x, w);

            if (Button(x + 10, 1450, 760, 90, "GERİ")) page = Page.Home;
        }

        void DrawStore(float x, float w)
        {
            GUI.Box(new Rect(x, 220, w, 1180), "GÖRÜNÜM MAĞAZASI");
            if (store == null) { GUI.Label(new Rect(x + 30, 300, 700, 60), "Mağaza sistemi bulunamadı."); return; }
            GUI.Label(new Rect(x+25,275,720,55),"Toplam kariyer puanı: "+store.TotalCareerScore+"  •  Kristal: "+store.Wallet);
            GUI.Label(new Rect(x+25,325,720,45),"Reklamla açma: "+store.RewardedAdsUsedToday+"/"+NeonCosmeticStore.MaxCosmeticRewardAdsPerDay+" bugün");
            float rowHeight=190f;
            storeScroll = GUI.BeginScrollView(new Rect(x + 20, 380, w - 40, 850), storeScroll,
                new Rect(0, 0, w - 80, store.Catalog.Count * rowHeight + 20));
            for (int i = 0; i < store.Catalog.Count; i++)
            {
                CosmeticItem item = store.Catalog[i];
                float y = i * rowHeight;
                GUI.Box(new Rect(0, y, w - 90, 178), item.title+"  •  "+item.description);
                if(store.IsOwned(item.id))
                {
                    GUI.Label(new Rect(18,y+55,300,45),"AÇILDI");
                    if(GUI.Button(new Rect(350,y+48,250,70),"GİYDİR"))notice=store.EquipOwned(item.id)?item.title+" giydirildi.":"Giydirilemedi.";
                    continue;
                }
                int required=store.ScoreRequirement(item);
                string scoreLabel=store.CanUnlockByScore(item.id)?"PUANLA AÇ":"PUAN "+store.TotalCareerScore+"/"+required;
                if(GUI.Button(new Rect(12,y+100,190,62),scoreLabel))
                { string result;store.UnlockByScore(item.id,out result);notice=result; }
                string adLabel=store.RewardedAdsUsedToday<NeonCosmeticStore.MaxCosmeticRewardAdsPerDay?"REKLAMLA AÇ":"REKLAM HAKKI BİTTİ";
                GUI.enabled=store.RewardedAdsUsedToday<NeonCosmeticStore.MaxCosmeticRewardAdsPerDay&&monetization!=null;
                if(GUI.Button(new Rect(210,y+100,180,62),adLabel))
                { monetization.UnlockCosmeticWithRewardedAd(item.id,store);notice="Ödüllü reklam isteği gönderildi."; }
                GUI.enabled=true;
                if(GUI.Button(new Rect(400,y+100,190,62),"KRİSTAL "+item.cost))
                { string result;bool ok=store.UnlockAndEquip(item.id,out result);notice=result; }
            }
            GUI.EndScrollView();
            if (Button(x + 35, 1245, 710, 65, "GÜNLÜK KIYAFET")) { string result; store.ClaimDailyOutfit(out result); notice = result; }
            if (monetization != null)
            {
                if (Button(x + 35, 1320, 220, 60, "200 KRİSTAL")) monetization.BuyCrystals("neon_crystals_200", store);
                if (Button(x + 275, 1320, 220, 60, "450 KRİSTAL")) monetization.BuyCrystals("neon_crystals_450", store);
                if (Button(x + 515, 1320, 220, 60, "1000 KRİSTAL")) monetization.BuyCrystals("neon_crystals_1000", store);
            }
        }

        void DrawDaily(float x, float w)
        {
            GUI.Box(new Rect(x, 220, w, 1180), "GÜNLÜK GÖREVLER");
            if (dailyChallenges == null)
            {
                GUI.Label(new Rect(x + 30, 300, 700, 60), "Günlük görev sistemi bulunamadı.");
                return;
            }
            dailyChallenges.RefreshToday();
            GUI.Label(new Rect(x + 25, 285, 720, 50), "Yenilenme: " + dailyChallenges.Today);
            GUI.Label(new Rect(x + 25, 325, 720, 50), "Aktif gün serisi: " + dailyChallenges.CurrentActiveDayStreak + "  •  En iyi: " + dailyChallenges.BestActiveDayStreak);
            float y = 340f;
            foreach (NeonDailyTask task in dailyChallenges.Tasks)
            {
                GUI.Box(new Rect(x + 20, y, 740, 175), task.title + "  •  " + task.description);
                GUI.Label(new Rect(x + 45, y + 65, 480, 48),
                    "İlerleme: " + Mathf.Min(task.progress, task.target) + " / " + task.target);
                GUI.Label(new Rect(x + 45, y + 120, 300, 42), "Ödül: " + task.reward + " kristal");
                GUI.enabled = task.Complete && !task.claimed;
                if (GUI.Button(new Rect(x + 510, y + 90, 205, 70), task.claimed ? "ALINDI" : "ÖDÜLÜ AL"))
                {
                    string result;
                    dailyChallenges.ClaimReward(task.id, store, out result);
                    notice = result;
                }
                GUI.enabled = true;
                y += 190f;
            }
            if (Button(x + 35, 930, 340, 65, "GÜNLÜK")) leaderboardTab = 0;
            if (Button(x + 405, 930, 340, 65, "HAFTALIK")) leaderboardTab = 1;
            GUI.Label(new Rect(x + 30, 1010, 720, 45),
                (leaderboardTab == 0 ? "GÜNLÜK" : "HAFTALIK") + " EN İYİ SKORLAR  •  BU CİHAZ");
            var entries = leaderboardTab == 0 ? dailyChallenges.DailyLeaderboard : dailyChallenges.WeeklyLeaderboard;
            int rank = 1;
            foreach (NeonLeaderboardEntry entry in entries)
            {
                GUI.Label(new Rect(x + 40, 1060 + (rank - 1) * 48, 690, 42),
                    rank + ".  " + entry.player + "  —  " + entry.score + "  (" + entry.date + ")");
                rank++;
                if (rank > 5) break;
            }
            if (entries.Count == 0) GUI.Label(new Rect(x + 40, 1080, 690, 45), "Henüz kayıt yok. Bir koşu tamamla.");
            GUI.Label(new Rect(x + 30, 1360, 720, 45), "Küresel çevrim içi sıralama için sunucu bağlantısı gerekir.");
        }

        void DrawSettings(float x, float w)
        {
            GUI.Box(new Rect(x, 240, w, 1120), "AYARLAR");
            if (audioSettings == null) return;
            bool sound = GUI.Toggle(new Rect(x + 50, 360, 680, 80), audioSettings.SoundEnabled, " SES");
            if (sound != audioSettings.SoundEnabled) audioSettings.SetSound(sound);
            bool vibration = GUI.Toggle(new Rect(x + 50, 490, 680, 80), audioSettings.VibrationEnabled, " TİTREŞİM");
            if (vibration != audioSettings.VibrationEnabled) audioSettings.SetVibration(vibration);
            GUI.Label(new Rect(x + 50, 640, 680, 55), "SES SEVİYESİ: " + audioSettings.Volume);
            int volume = (int)GUI.HorizontalSlider(new Rect(x + 60, 720, 650, 55), audioSettings.Volume, 0, 100);
            if (volume != audioSettings.Volume) audioSettings.SetVolume(volume);

            if (notifications != null)
            {
                bool reminders = GUI.Toggle(new Rect(x + 50, 850, 680, 75),
                    notifications.IsEnabled, " GÜNLÜK BİLDİRİMLER");
                if (reminders != notifications.IsEnabled)
                    notifications.SetEnabled(reminders);
                GUI.Label(new Rect(x + 50, 940, 680, 55), "GÜNLÜK BİLDİRİM SAYISI");
                if (Button(x + 50, 1000, 200, 70, "2 / GÜN"))
                    notifications.SetDailyCount(2);
                if (Button(x + 290, 1000, 200, 70, "3 / GÜN"))
                    notifications.SetDailyCount(3);
                if (Button(x + 530, 1000, 200, 70, "4 / GÜN"))
                    notifications.SetDailyCount(4);
                GUI.Label(new Rect(x + 50, 1080, 680, 50),
                    "Seçili: " + notifications.DailyCount + " bildirim / gün (rekor mesajı bu sınıra dahildir).");
                bool quiet = GUI.Toggle(new Rect(x + 50, 1140, 680, 60),
                    notifications.QuietHoursEnabled, " SESSİZ SAATLER (22.00–08.00)");
                if (quiet != notifications.QuietHoursEnabled) notifications.SetQuietHours(quiet);
                bool dnd = GUI.Toggle(new Rect(x + 50, 1210, 680, 60),
                    notifications.DoNotDisturbAllDay, " RAHATSIZ ETME (TÜM GÜN)");
                if (dnd != notifications.DoNotDisturbAllDay) notifications.SetDoNotDisturbAllDay(dnd);
                GUI.Label(new Rect(x + 50, 1280, 680, 90), notifications.StatusText);
            }
        }

        void DrawRadio(float x, float w)
        {
            GUI.Box(new Rect(x, 240, w, 1000), "RADYO");
            GUI.Label(new Rect(x + 40, 340, 700, 140), notice);
            if (Button(x + 50, 530, 680, 85, "YAKINDAKİ MÜZİĞİ BUL")) radio.FindNearbyStations();
            if (Button(x + 50, 650, 680, 85, "RADYOYU DURDUR")) radio.StopRadio();
            GUI.Label(new Rect(x + 40, 790, 700, 160), "Radyo için konum izni ve internet gerekir. Yalnızca müzik etiketli istasyonlar filtrelenir.");
        }

        bool Button(float x, float y, float width, float height, string label)
        { return GUI.Button(new Rect(x, y, width, height), label); }
    }
}
