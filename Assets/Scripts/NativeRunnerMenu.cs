using UnityEngine;

namespace NeonSprint.Native
{
    public sealed class NativeRunnerMenu : MonoBehaviour
    {
        enum MenuPage { Main, Shop, Character, Settings, Radio, Pause, GameOver }
        public NativeRunnerGame game;
        MenuPage current = MenuPage.Main;
        float musicVolume = 0.75f;
        float effectsVolume = 0.85f;
        bool vibrationEnabled = true;

        GUIStyle titleStyle, buttonStyle, smallStyle, panelStyle;
        Texture2D panelTexture;

        void Awake()
        {
            if (!game) game = FindObjectOfType<NativeRunnerGame>();
            musicVolume = PlayerPrefs.GetFloat("NeonSprint.MasterVolume", 0.75f);
            vibrationEnabled = PlayerPrefs.GetInt("NeonSprint.Vibration", 1) == 1;
            AudioListener.volume = musicVolume;
        }

        void OnDestroy()
        {
            PlayerPrefs.SetFloat("NeonSprint.MasterVolume", musicVolume);
            PlayerPrefs.SetInt("NeonSprint.Vibration", vibrationEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        void OnGUI()
        {
            if (!game) return;
            BuildStyles();

            if (game.IsRunning)
            {
                DrawPauseButton();
                return;
            }

            if (!game.HasStartedRun && current == MenuPage.Pause) current = MenuPage.Main;
            if (game.HasStartedRun && game.Lives <= 0) current = MenuPage.GameOver;

            Color old = GUI.color;
            GUI.color = new Color(0.025f, 0.055f, 0.09f, 0.94f);
            GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), Texture2D.whiteTexture);
            GUI.color = old;

            float width = Mathf.Min(UnityEngine.Screen.width - 32f, 440f);
            float height = Mathf.Min(UnityEngine.Screen.height - 36f, 650f);
            Rect panel = new Rect((UnityEngine.Screen.width - width) * .5f, (UnityEngine.Screen.height - height) * .5f, width, height);
            GUI.Box(panel, GUIContent.none, panelStyle);

            GUILayout.BeginArea(new Rect(panel.x + 22, panel.y + 20, panel.width - 44, panel.height - 40));
            switch (current)
            {
                case MenuPage.Main: DrawMain(); break;
                case MenuPage.Shop: DrawInfo("MAĞAZA", "Kıyafetler, saç stilleri ve ayakkabılar burada listelenecek. Satın alma ve ödüllü reklam bağlantıları henüz etkin değil."); break;
                case MenuPage.Character: DrawInfo("KARAKTER", "Karakter görünümü ve açılmış kıyafetlerin seçimi bu ekranda yönetilecek. 3D karakter modelleri henüz bağlanmadı."); break;
                case MenuPage.Settings: DrawSettings(); break;
                case MenuPage.Radio: DrawInfo("RADYO", "İstenen müzik türleri: pop, rock, dance, elektronik, caz ve hit parçalar. Otomatik istasyon servisi henüz bağlanmadı."); break;
                case MenuPage.Pause: DrawPause(); break;
                case MenuPage.GameOver: DrawGameOver(); break;
            }
            GUILayout.EndArea();
        }

        void BuildStyles()
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Clamp(UnityEngine.Screen.width / 15, 25, 42), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = new Color(0.35f, 0.9f, 1f);
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Clamp(UnityEngine.Screen.width / 29, 16, 22), fontStyle = FontStyle.Bold, fixedHeight = Mathf.Clamp(UnityEngine.Screen.height * .075f, 48f, 64f), margin = new RectOffset(4, 4, 7, 7) };
            buttonStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Clamp(UnityEngine.Screen.width / 34, 14, 18), wordWrap = true, alignment = TextAnchor.MiddleCenter };
            smallStyle.normal.textColor = new Color(.84f, .9f, .96f);
            panelStyle = new GUIStyle(GUI.skin.box);
            if (!panelTexture) panelTexture = MakePanelTexture();
            panelStyle.normal.background = panelTexture;
        }

        Texture2D MakePanelTexture()
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, new Color(.045f, .095f, .15f, .98f));
            texture.Apply();
            return texture;
        }

        void DrawMain()
        {
            GUILayout.Space(16);
            GUILayout.Label("NEON SPRINT", titleStyle);
            GUILayout.Label("KOŞ. HIZLAN. YENİ BÖLÜMLERİ KEŞFET.", smallStyle);
            GUILayout.Space(24);
            if (Button("OYNA")) game.StartRun();
            if (Button("MAĞAZA")) current = MenuPage.Shop;
            if (Button("KARAKTER")) current = MenuPage.Character;
            if (Button("RADYO")) current = MenuPage.Radio;
            if (Button("AYARLAR")) current = MenuPage.Settings;
            GUILayout.FlexibleSpace();
            GUILayout.Label("Mobil kontroller: kaydır veya ekrandaki tuşları kullan.", smallStyle);
        }

        void DrawInfo(string heading, string message)
        {
            GUILayout.Space(22);
            GUILayout.Label(heading, titleStyle);
            GUILayout.Space(22);
            GUILayout.Label(message, smallStyle);
            GUILayout.FlexibleSpace();
            if (Button("GERİ")) current = MenuPage.Main;
        }

        void DrawSettings()
        {
            GUILayout.Space(18);
            GUILayout.Label("AYARLAR", titleStyle);
            GUILayout.Space(22);
            GUILayout.Label("Genel ses seviyesi", smallStyle);
            musicVolume = GUILayout.HorizontalSlider(musicVolume, 0f, 1f, GUILayout.Height(32));\n            AudioListener.volume = musicVolume;
            GUILayout.Label(Mathf.RoundToInt(musicVolume * 100f) + "%", smallStyle);
            GUILayout.Space(10);
            GUILayout.Label("Efekt seviyesi", smallStyle);
            effectsVolume = GUILayout.HorizontalSlider(effectsVolume, 0f, 1f, GUILayout.Height(32));
            GUILayout.Label(Mathf.RoundToInt(effectsVolume * 100f) + "%", smallStyle);
            GUILayout.Space(14);
            if (Button("TİTREŞİM: " + (vibrationEnabled ? "AÇIK" : "KAPALI")))\n            {\n                vibrationEnabled = !vibrationEnabled;\n                PlayerPrefs.SetInt("NeonSprint.Vibration", vibrationEnabled ? 1 : 0);\n                PlayerPrefs.Save();\n                if (vibrationEnabled) Handheld.Vibrate();\n            }
            GUILayout.FlexibleSpace();
            GUILayout.Label("Genel ses seviyesi anında uygulanır. Titreşim seçimi cihazda saklanır.", smallStyle);
            if (Button("GERİ")) current = MenuPage.Main;
        }

        void DrawPause()
        {
            GUILayout.Space(28);
            GUILayout.Label("DURAKLATILDI", titleStyle);
            GUILayout.Space(28);
            if (Button("DEVAM ET")) { current = MenuPage.Main; game.ResumeRun(); }
            if (Button("YENİDEN BAŞLAT")) { current = MenuPage.Main; game.StartRun(); }
            if (Button("ANA MENÜ")) { game.ReturnToMenu(); current = MenuPage.Main; }
        }

        void DrawGameOver()
        {
            GUILayout.Space(24);
            GUILayout.Label("BÖLÜM BİTTİ", titleStyle);
            GUILayout.Space(16);
            GUILayout.Label("PUAN: " + game.Score + "     KRİSTAL: " + game.Crystals, smallStyle);
            GUILayout.Space(24);
            if (Button("YENİDEN OYNA")) { current = MenuPage.Main; game.StartRun(); }
            if (Button("ANA MENÜ")) { game.ReturnToMenu(); current = MenuPage.Main; }
        }

        void DrawPauseButton()
        {
            float w = Mathf.Clamp(UnityEngine.Screen.width * .19f, 82f, 112f);
            Rect rect = new Rect(UnityEngine.Screen.width - w - 14f, 14f, w, 48f);
            if (GUI.Button(rect, "DURAKLAT", buttonStyle))
            {
                game.PauseRun();
                current = MenuPage.Pause;
            }
        }

        bool Button(string label)
        {
            return GUILayout.Button(label, buttonStyle, GUILayout.ExpandWidth(true));
        }
    }
}