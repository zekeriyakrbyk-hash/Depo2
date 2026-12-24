using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Lightweight, resolution-aware in-game HUD for the generated Unity scene.
    /// Uses IMGUI so the starter scene does not depend on a prefab or UI package.
    /// </summary>
    public sealed class NeonRuntimeUI : MonoBehaviour
    {
        public NeonGameManager manager;
        public NeonCosmeticStore store;
        public NeonAudioSettings audioSettings;
        public NeonRadioManager radio;
        public NeonInputController input;

        int score, gems, lives;
        string radioStatus = "Müzik aranıyor…";
        string storeStatus = "";
        bool showStore, showRadio, showSettings;
        bool pausedByPanel;
        Vector2 storeScroll;

        GUIStyle panelStyle, titleStyle, valueStyle, smallStyle, buttonStyle;
        bool stylesReady;
        bool managerEventSubscribed, radioEventSubscribed;
        Texture2D panelTexture;

        void Awake()
        {
            if (!manager) manager = FindObjectOfType<NeonGameManager>();
            if (!store) store = FindObjectOfType<NeonCosmeticStore>();
            if (!audioSettings) audioSettings = FindObjectOfType<NeonAudioSettings>();
            if (!radio) radio = FindObjectOfType<NeonRadioManager>();
            if (!input) input = FindObjectOfType<NeonInputController>();
        }

        void Start()
        {
            // Resolve references again after all scene components have awakened.
            ResolveReferences();
            SubscribeEvents();
        }

        void OnEnable()
        {
            // Awake runs before OnEnable for active scene objects.
            ResolveReferences();
            SubscribeEvents();
        }

        void ResolveReferences()
        {
            if (!manager) manager = FindObjectOfType<NeonGameManager>();
            if (!store) store = FindObjectOfType<NeonCosmeticStore>();
            if (!audioSettings) audioSettings = FindObjectOfType<NeonAudioSettings>();
            if (!radio) radio = FindObjectOfType<NeonRadioManager>();
            if (!input) input = FindObjectOfType<NeonInputController>();
        }

        void SubscribeEvents()
        {
            if (!managerEventSubscribed && manager != null)
            {
                manager.HudChanged += OnHudChanged;
                managerEventSubscribed = true;
            }
            if (!radioEventSubscribed && radio != null)
            {
                radio.StatusChanged += OnRadioStatus;
                radioEventSubscribed = true;
            }
        }

        void UnsubscribeEvents()
        {
            if (managerEventSubscribed && manager != null) manager.HudChanged -= OnHudChanged;
            if (radioEventSubscribed && radio != null) radio.StatusChanged -= OnRadioStatus;
            managerEventSubscribed = radioEventSubscribed = false;
        }

        void OnDestroy()
        {
            if (panelTexture != null) Destroy(panelTexture);
        }

        void OnDisable() { UnsubscribeEvents(); }

        void OnHudChanged(int newScore, int newGems, int newLives)
        {
            score = newScore; gems = newGems; lives = newLives;
        }
        void OnRadioStatus(string status) { radioStatus = status ?? ""; }

        void EnsureStyles()
        {
            if (stylesReady) return;
            panelStyle = new GUIStyle(GUI.skin.box);
            panelTexture = new Texture2D(1, 1);
            panelTexture.hideFlags = HideFlags.HideAndDontSave;
            panelTexture.SetPixel(0, 0, new Color(.035f, .045f, .09f, .96f));
            panelTexture.Apply();
            panelStyle.normal.background = panelTexture;
            panelStyle.normal.textColor = Color.white;
            panelStyle.padding = new RectOffset(12, 12, 10, 10);
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            valueStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = new Color(.55f, .95f, .86f) } };
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true, normal = { textColor = new Color(.85f, .86f, .92f) } };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold, fixedHeight = 42 };
            stylesReady = true;
        }

        void OpenPanel(string panel)
        {
            bool alreadyOpen = panel == "store" ? showStore : panel == "radio" ? showRadio : showSettings;
            if (alreadyOpen) { ClosePanel(); return; }
            showStore = panel == "store";
            showRadio = panel == "radio";
            showSettings = panel == "settings";
            if (manager != null && manager.IsRunning) { manager.Pause(); pausedByPanel = true; }
            if (showRadio && radio != null) radio.OpenRadio();
        }

        void ClosePanel()
        {
            showStore = showRadio = showSettings = false;
            if (pausedByPanel && manager != null) manager.Resume();
            pausedByPanel = false;
        }

        void OnGUI()
        {
            if (manager == null) return;
            EnsureStyles();
            Rect safe = Screen.safeArea;
            float safeTop = Screen.height - safe.yMax;
            float scale = Mathf.Clamp(safe.width / 420f, .78f, 1.35f);
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.xMin, safeTop, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
            float w = safe.width / scale;
            float h = safe.height / scale;
            float margin = 12f;

            GUI.color = new Color(.035f, .045f, .09f, .86f);
            GUI.Box(new Rect(margin, margin, w - margin * 2, 64), GUIContent.none, panelStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(margin + 12, margin + 7, 170, 24), "NEON SPRINT", titleStyle);
            GUI.Label(new Rect(margin + 12, margin + 34, w - 190, 20),
                "BÖLÜM " + manager.CurrentLevel.ToString("00") + "   SKOR " + score.ToString("00000") + "   ◇ " + gems + "   CAN " + Mathf.Max(0, lives), valueStyle);

            float buttonY = margin + 78;
            float buttonW = Mathf.Max(62, (w - margin * 2 - 18) / 4f);
            if (GUI.Button(new Rect(margin, buttonY, buttonW, 36), "MAĞAZA", buttonStyle)) OpenPanel("store");
            if (GUI.Button(new Rect(margin + buttonW + 6, buttonY, buttonW, 36), "RADYO", buttonStyle)) OpenPanel("radio");
            if (GUI.Button(new Rect(margin + (buttonW + 6) * 2, buttonY, buttonW, 36), "AYAR", buttonStyle)) OpenPanel("settings");
            if (manager.IsRunning)
            {
                if (GUI.Button(new Rect(margin + (buttonW + 6) * 3, buttonY, buttonW, 36), "DURAKLAT", buttonStyle)) manager.Pause();
            }
            else if (!manager.CanStartRun)
            {
                if (GUI.Button(new Rect(margin + (buttonW + 6) * 3, buttonY, buttonW, 36), "DEVAM", buttonStyle)) manager.Resume();
            }

            if (manager.IsGameOver)
            {
                GUI.Box(new Rect(w * .16f, h * .39f, w * .68f, 82),
                    "KOŞU BİTTİ\nSKOR: " + score + "   EN İYİ: " + manager.BestScore, panelStyle);
            }
            else if (manager.IsPaused)
            {
                GUI.Box(new Rect(w * .2f, h * .43f, w * .6f, 62), "OYUN DURAKLATILDI", panelStyle);
            }

            if (manager.CanStartRun)
            {
                float bw = Mathf.Min(w - 40, 320);
                GUI.color = new Color(.30f, .88f, .76f, .98f);
                if (GUI.Button(new Rect((w - bw) / 2, h * .68f, bw, 58), manager.IsGameOver ? "YENİDEN KOŞ" : "KOŞUYA BAŞLA", buttonStyle))
                    manager.StartRun();
                GUI.color = Color.white;
            }

            if (showStore) DrawStore(w, h, margin);
            if (showRadio) DrawRadio(w, h, margin);
            if (showSettings) DrawSettings(w, h, margin);
            GUI.matrix = oldMatrix;
            GUI.color = Color.white;
        }

        void DrawStore(float width, float height, float margin)
        {
            float x = margin, y = height * .25f, panelW = width - margin * 2, panelH = height * .57f;
            GUI.Box(new Rect(x, y, panelW, panelH), GUIContent.none, panelStyle);
            GUI.Label(new Rect(x + 12, y + 8, panelW - 70, 28), "NEON DOLABI  •  ◇ " + (store ? store.Wallet : 0), titleStyle);
            if (GUI.Button(new Rect(x + panelW - 48, y + 8, 36, 32), "X")) ClosePanel();
            if (store == null) { GUI.Label(new Rect(x + 12, y + 45, panelW - 24, 30), "Mağaza yüklenemedi.", smallStyle); return; }
            if (GUI.Button(new Rect(x + 12, y + 42, panelW - 24, 34), "GÜNLÜK KIYAFETİ AL"))
            {
                string result;
                store.ClaimDailyOutfit(out result);
                storeStatus = result;
            }
            GUI.Label(new Rect(x + 12, y + 77, panelW - 24, 28), storeStatus, smallStyle);
            float contentHeight = store.Catalog.Count * 54f;
            storeScroll = GUI.BeginScrollView(new Rect(x + 8, y + 104, panelW - 16, panelH - 114), storeScroll,
                new Rect(0, 0, panelW - 38, contentHeight));
            for (int i = 0; i < store.Catalog.Count; i++)
            {
                CosmeticItem item = store.Catalog[i];
                float rowY = i * 54f;
                GUI.Label(new Rect(4, rowY + 2, panelW - 155, 22), item.title, valueStyle);
                GUI.Label(new Rect(4, rowY + 24, panelW - 155, 22),
                    store.IsOwned(item.id) ? "Açık" : "◇ " + (store.HighestLevel >= item.level ? item.cost : item.earlyCost) + "  •  Seviye " + item.level, smallStyle);
                if (GUI.Button(new Rect(panelW - 145, rowY + 6, 112, 38), store.IsOwned(item.id) ? "GİYDİR" : "AÇ"))
                {
                    string result;
                    if (store.IsOwned(item.id))
                    {
                        storeStatus = store.EquipOwned(item.id) ? item.title + " giydirildi." : "Bu ürün giydirilemedi.";
                    }
                    else
                    {
                        store.UnlockAndEquip(item.id, out result);
                        storeStatus = result;
                    }
                }
            }
            GUI.EndScrollView();
        }

        void DrawRadio(float width, float height, float margin)
        {
            float x = margin, y = height * .36f, panelW = width - margin * 2;
            GUI.Box(new Rect(x, y, panelW, 146), GUIContent.none, panelStyle);
            GUI.Label(new Rect(x + 12, y + 8, panelW - 60, 26), "OTOMATİK MÜZİK RADYOSU", titleStyle);
            if (GUI.Button(new Rect(x + panelW - 48, y + 8, 36, 30), "X")) ClosePanel();
            GUI.Label(new Rect(x + 12, y + 42, panelW - 24, 46), radioStatus, smallStyle);
            if (GUI.Button(new Rect(x + 12, y + 94, (panelW - 30) / 2, 40), "YAYINI DURDUR") && radio) radio.StopRadio();
            if (GUI.Button(new Rect(x + 18 + (panelW - 30) / 2, y + 94, (panelW - 30) / 2, 40), "YENİDEN ARA") && radio) radio.FindNearbyStations();
        }

        void DrawSettings(float width, float height, float margin)
        {
            // Fit the settings card inside the usable safe-area height on short phones.
            float panelW = width - margin * 2;
            float panelH = Mathf.Min(292f, Mathf.Max(190f, height - margin * 2));
            float x = margin;
            float y = Mathf.Clamp((height - panelH) * .5f, margin, Mathf.Max(margin, height - panelH - margin));
            float compact = Mathf.Clamp(panelH / 292f, .72f, 1f);
            float left = x + 12f;
            float contentW = panelW - 24f;
            float titleY = y + 8f;
            GUI.Box(new Rect(x, y, panelW, panelH), GUIContent.none, panelStyle);
            GUI.Label(new Rect(left, titleY, panelW - 60f, 26f), "OYUN AYARLARI", titleStyle);
            if (GUI.Button(new Rect(x + panelW - 48f, titleY, 36f, 30f), "X")) ClosePanel();
            if (audioSettings == null)
            {
                GUI.Label(new Rect(left, y + 48f * compact, contentW, 28f), "Ses ayarları yüklenemedi.", smallStyle);
                return;
            }

            float row = y + 45f * compact;
            float buttonH = 34f * compact;
            GUIStyle compactButton = new GUIStyle(buttonStyle) { fixedHeight = buttonH };
            if (GUI.Button(new Rect(left, row, contentW, buttonH),
                "SES: " + (audioSettings.SoundEnabled ? "AÇIK" : "KAPALI"), compactButton))
                audioSettings.SetSound(!audioSettings.SoundEnabled);

            GUI.Label(new Rect(left, row + 39f * compact, contentW, 20f * compact),
                "SES SEVİYESİ: %" + audioSettings.Volume, valueStyle);
            int newVolume = Mathf.RoundToInt(GUI.HorizontalSlider(
                new Rect(left, row + 62f * compact, contentW, 18f * compact),
                audioSettings.Volume, 0, 100));
            if (newVolume != audioSettings.Volume) audioSettings.SetVolume(newVolume);

            if (GUI.Button(new Rect(left, row + 85f * compact, contentW, buttonH),
                "TİTREŞİM: " + (audioSettings.VibrationEnabled ? "AÇIK" : "KAPALI"), compactButton))
                audioSettings.SetVibration(!audioSettings.VibrationEnabled);

            if (input != null)
            {
                GUI.Label(new Rect(left, row + 123f * compact, contentW, 20f * compact),
                    "KONTROL: " + input.ControlMode.ToUpperInvariant(), valueStyle);
                float third = (panelW - 36f) / 3f;
                float modeY = row + 145f * compact;
                float modeH = 32f * compact;
                if (GUI.Button(new Rect(left, modeY, third, modeH), "DOKUN", compactButton))
                    input.SetControlMode("touch");
                if (GUI.Button(new Rect(x + 18f + third, modeY, third, modeH), "EĞİM", compactButton))
                    input.SetControlMode("tilt");
                if (GUI.Button(new Rect(x + 24f + third * 2f, modeY, third, modeH), "İKİSİ", compactButton))
                    input.SetControlMode("both");
                GUI.Label(new Rect(left, row + 181f * compact, contentW, 18f * compact),
                    "EĞİM HASSASİYETİ: " + input.TiltSensitivity.ToString("0") + "°", smallStyle);
                float sensitivity = GUI.HorizontalSlider(
                    new Rect(left, row + 201f * compact, contentW, 18f * compact),
                    input.TiltSensitivity, 10f, 30f);
                if (Mathf.Abs(sensitivity - input.TiltSensitivity) > .4f)
                    input.SetTiltSensitivity(sensitivity);
            }
        }
    }
}
