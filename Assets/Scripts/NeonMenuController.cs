using System;
using UnityEngine;

namespace NeonSprint
{
    // Runtime UI is deliberately code-driven so the first Unity scene needs no hand-wired Canvas.
    public sealed class NeonMenuController : MonoBehaviour
    {
        enum Page { Home, Store, Settings, Radio }
        Page page = Page.Home;
        NeonGameManager game;
        NeonCosmeticStore store;
        NeonAudioSettings audioSettings;
        NeonRadioManager radio;
        NeonMonetizationBridge monetization;
        string notice = "Hazır";
        Vector2 storeScroll;
        int selectedTab;
        float lastBack;

        void Awake()
        {
            game = FindObjectOfType<NeonGameManager>();
            store = FindObjectOfType<NeonCosmeticStore>();
            audioSettings = FindObjectOfType<NeonAudioSettings>();
            radio = FindObjectOfType<NeonRadioManager>();
            monetization = FindObjectOfType<NeonMonetizationBridge>();
            if (audioSettings == null) audioSettings = gameObject.AddComponent<NeonAudioSettings>();
            if (radio == null) radio = gameObject.AddComponent<NeonRadioManager>();
            radio.StatusChanged += OnRadioStatus;
            radio.StationsLoaded += OnStations;
        }

        void OnDestroy()
        {
            if (radio != null) { radio.StatusChanged -= OnRadioStatus; radio.StationsLoaded -= OnStations; }
        }

        void OnRadioStatus(string value) { notice = value; }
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
            // Keep the 900x1600 layout proportional on narrow phones, tablets and landscape screens.
            float uiScale = Mathf.Min(Screen.width / 900f, Screen.height / 1600f);
            float offsetX = (Screen.width - 900f * uiScale) * 0.5f;
            float offsetY = (Screen.height - 1600f * uiScale) * 0.5f;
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
                if (Button(x + 90, 595, 600, 85, "RADYO")) { page = Page.Radio; if (radio != null) radio.FindNearbyStations(); }
                if (Button(x + 90, 710, 600, 85, "AYARLAR")) page = Page.Settings;
                GUI.Label(new Rect(x + 40, 850, 700, 55), notice);
                GUI.Label(new Rect(x + 40, 930, 700, 45), "Kristal: " + (store != null ? store.Wallet : 0));
                GUI.Label(new Rect(x + 40, 1035, 700, 150), "HİKÂYE: Şehrin sinyal kuleleri sustu. Her bölgedeki 5 enerji çekirdeğini topla, bölümün hız sınırına ulaş ve sıradaki bölgenin sinyal kulesini yeniden çalıştır.");
                GUI.Label(new Rect(x + 40, 1195, 700, 100), "Her tamamlanan bölge yeni bir çevreyi ve daha zorlu bir koşuyu açar.");
            }
            else if (page == Page.Store) DrawStore(x, w);
            else if (page == Page.Settings) DrawSettings(x, w);
            else if (page == Page.Radio) DrawRadio(x, w);

            if (Button(x + 10, 1450, 760, 90, "GERİ")) page = Page.Home;
        }

        void DrawStore(float x, float w)
        {
            GUI.Box(new Rect(x, 220, w, 1180), "MAĞAZA  |  KRİSTAL: " + (store != null ? store.Wallet : 0));
            if (store == null) { GUI.Label(new Rect(x + 30, 300, 700, 60), "Mağaza sistemi bulunamadı."); return; }
            storeScroll = GUI.BeginScrollView(new Rect(x + 20, 300, w - 40, 1030), storeScroll, new Rect(0, 0, w - 100, store.Catalog.Count * 145 + 20));
            for (int i = 0; i < store.Catalog.Count; i++)
            {
                CosmeticItem item = store.Catalog[i];
                float y = i * 145;
                GUI.Box(new Rect(0, y, w - 115, 130), item.title + "  •  " + item.description);
                string action = store.IsOwned(item.id) ? "GİYDİR" : "AL";
                if (GUI.Button(new Rect(w - 330, y + 42, 190, 65), action + "  " + item.cost))
                {
                    string result = "";
                    bool ok = store.IsOwned(item.id) ? store.EquipOwned(item.id) : store.UnlockAndEquip(item.id, out result);
                    notice = store.IsOwned(item.id) ? (ok ? item.title + " seçildi." : "İşlem yapılamadı.") : result;
                }
            }
            GUI.EndScrollView();
            if (Button(x + 35, 1330, 710, 65, "GÜNLÜK KIYAFET")) { string result; store.ClaimDailyOutfit(out result); notice = result; }
            if (monetization != null)
            {
                if (Button(x + 35, 1240, 220, 65, "200 KRİSTAL")) monetization.BuyCrystals("neon_crystals_200", store);
                if (Button(x + 275, 1240, 220, 65, "450 KRİSTAL")) monetization.BuyCrystals("neon_crystals_450", store);
                if (Button(x + 515, 1240, 220, 65, "1000 KRİSTAL")) monetization.BuyCrystals("neon_crystals_1000", store);
            }
        }

        void DrawSettings(float x, float w)
        {
            GUI.Box(new Rect(x, 240, w, 1000), "AYARLAR");
            if (audioSettings == null) return;
            bool sound = GUI.Toggle(new Rect(x + 50, 360, 680, 80), audioSettings.SoundEnabled, " SES");
            if (sound != audioSettings.SoundEnabled) audioSettings.SetSound(sound);
            bool vibration = GUI.Toggle(new Rect(x + 50, 490, 680, 80), audioSettings.VibrationEnabled, " TİTREŞİM");
            if (vibration != audioSettings.VibrationEnabled) audioSettings.SetVibration(vibration);
            GUI.Label(new Rect(x + 50, 640, 680, 55), "SES SEVİYESİ: " + audioSettings.Volume);
            int volume = (int)GUI.HorizontalSlider(new Rect(x + 60, 720, 650, 55), audioSettings.Volume, 0, 100);
            if (volume != audioSettings.Volume) audioSettings.SetVolume(volume);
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
