using UnityEngine;

namespace NeonSprint.Native
{
    public sealed class NativeRunnerMenu : MonoBehaviour
    {
        enum Screen { Main, Shop, Character, Settings, Radio, Pause, GameOver }
        public NativeRunnerGame game;
        Screen current = Screen.Main;
        float musicVolume = 0.75f;
        float effectsVolume = 0.85f;
        bool vibrationEnabled = true;

        GUIStyle titleStyle, buttonStyle, smallStyle, panelStyle;

        void Awake()
        {
            if (!game) game = FindObjectOfType<NativeRunnerGame>();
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

            if (!game.HasStartedRun && current == Screen.Pause) current = Screen.Main;
            if (game.HasStartedRun && game.Lives <= 0) current = Screen.GameOver;

            Color old = GUI.color;
            GUI.color = new Color(0.025f, 0.055f, 0.09f, 0.94f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;

            float width = Mathf.Min(Screen.width - 32f, 440f);
            float height = Mathf.Min(Screen.height - 36f, 650f);
            Rect panel = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
            GUI.Box(panel, GUIContent.none, panelStyle);

            GUILayout.BeginArea(new Rect(panel.x + 22, panel.y + 20, panel.width - 44, panel.height - 40));
            switch (current)
            {
                case Screen.Main: DrawMain(); break;
                case Screen.Shop: DrawInfo("MAĞAZA", "Kıyafetler, saç stilleri ve ayakkabılar burada listelenecek. Satın alma ve ödüllü reklam bağlantıları henüz etkin değil."); break;
                case Screen.Character: DrawInfo("KARAKTER", "Karakter görünümü ve açılmış kıyafetlerin seçimi bu ekranda yönetilecek. 3D karakter modelleri henüz bağlanmadı."); break;
                case Screen.Settings: DrawSettings(); break;
                case Screen.Radio: DrawInfo("RADYO", "İstenen müzik türleri: pop, rock, dance, elektronik, caz ve hit parçalar. Otomatik istasyon servisi henüz bağlanmadı."); break;
                case Screen.Pause: DrawPause(); break;
                case Screen.GameOver: DrawGameOver(); break;
            }
            GUILayout.EndArea();
        }

        void BuildStyles()
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Clamp(Screen.width / 15, 25, 42), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = new Color(0.35f, 0.9f, 1f);
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Clamp(Screen.width / 29, 16, 22), fontStyle = FontStyle.Bold, fixedHeight = Mathf.Clamp(Screen.height * .075f, 48f, 64f), margin = new RectOffset(4, 4, 7, 7) };
            buttonStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Clamp(Screen.width / 34, 14, 18), wordWrap = true, alignment = TextAnchor.MiddleCenter };
            smallStyle.normal.textColor = new Color(.84f, .9f, .96f);
            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = MakePanelTexture();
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
            if (Button("MAĞAZA")) current = Screen.Shop;
            if (Button("KARAKTER")) current = Screen.Character;
            if (Button("RADYO")) current = Screen.Radio;
            if (Button("AYARLAR")) current = Screen.Settings;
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
            if (Button("GERİ")) current = Screen.Main;
        }

        void DrawSettings()
        {
            GUILayout.Space(18);
            GUILayout.Label("AYARLAR", titleStyle);
            GUILayout.Space(22);
            GUILayout.Label("Müzik seviyesi", smallStyle);
            musicVolume = GUILayout.HorizontalSlider(musicVolume, 0f, 1f, GUILayout.Height(32));
            GUILayout.Label(Mathf.RoundToInt(musicVolume * 100f) + "%", smallStyle);
            GUILayout.Space(10);
            GUILayout.Label("Efekt seviyesi", smallStyle);
            effectsVolume = GUILayout.HorizontalSlider(effectsVolume, 0f, 1f, GUILayout.Height(32));
            GUILayout.Label(Mathf.RoundToInt(effectsVolume * 100f) + "%", smallStyle);
            GUILayout.Space(14);
            if (Button("TİTREŞİM: " + (vibrationEnabled ? "AÇIK" : "KAPALI"))) vibrationEnabled = !vibrationEnabled;
            GUILayout.FlexibleSpace();
            GUILayout.Label("Ses ve titreşim seçenekleri arayüzde hazır; gerçek cihaz geri bildirimi ayrıca bağlanmalı.", smallStyle);
            if (Button("GERİ")) current = Screen.Main;
        }

        void DrawPause()
        {
            GUILayout.Space(28);
            GUILayout.Label("DURAKLATILDI", titleStyle);
            GUILayout.Space(28);
            if (Button("DEVAM ET")) { current = Screen.Main; game.ResumeRun(); }
            if (Button("YENİDEN BAŞLAT")) { current = Screen.Main; game.StartRun(); }
            if (Button("ANA MENÜ")) { game.ReturnToMenu(); current = Screen.Main; }
        }

        void DrawGameOver()
        {
            GUILayout.Space(24);
            GUILayout.Label("BÖLÜM BİTTİ", titleStyle);
            GUILayout.Space(16);
            GUILayout.Label("PUAN: " + game.Score + "     KRİSTAL: " + game.Crystals, smallStyle);
            GUILayout.Space(24);
            if (Button("YENİDEN OYNA")) { current = Screen.Main; game.StartRun(); }
            if (Button("ANA MENÜ")) { game.ReturnToMenu(); current = Screen.Main; }
        }

        void DrawPauseButton()
        {
            float w = Mathf.Clamp(Screen.width * .19f, 82f, 112f);
            Rect rect = new Rect(Screen.width - w - 14f, 14f, w, 48f);
            if (GUI.Button(rect, "DURAKLAT", buttonStyle))
            {
                game.PauseRun();
                current = Screen.Pause;
            }
        }

        bool Button(string label)
        {
            return GUILayout.Button(label, buttonStyle, GUILayout.ExpandWidth(true));
        }
    }
}