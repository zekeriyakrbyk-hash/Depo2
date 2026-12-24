using UnityEngine;

namespace NeonSprint
{
    /// <summary>Responsive runtime menus and HUD; no external UI package required.</summary>
    public sealed class NeonRuntimeUI : MonoBehaviour
    {
        public NeonGameManager game;
        public NeonCosmeticStore store;
        public NeonRadioManager radio;
        public NeonAudioSettings audioSettings;
        string panel="home", city="", message="";
        RadioStation[] stations=new RadioStation[0];
        Vector2 storeScroll,radioScroll;

        void Awake()
        {
            if(!game)game=FindObjectOfType<NeonGameManager>();
            if(!store)store=FindObjectOfType<NeonCosmeticStore>();
            if(!radio)radio=FindObjectOfType<NeonRadioManager>();
            if(!audioSettings)audioSettings=FindObjectOfType<NeonAudioSettings>();
            if(radio){radio.StatusChanged+=OnRadioStatus;radio.StationsLoaded+=OnStations;}
        }
        void OnDestroy(){if(radio){radio.StatusChanged-=OnRadioStatus;radio.StationsLoaded-=OnStations;}}
        void OnRadioStatus(string value){message=value??"";}
        void OnStations(RadioStation[] value){stations=value??new RadioStation[0];}

        void OnGUI()
        {
            if(!game)return;
            float scale=Mathf.Clamp(Screen.width/900f,.72f,1.15f);
            Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            GUILayout.BeginArea(new Rect(16,12,w-32,h-24));
            if(game.CurrentState==NeonGameManager.State.Running)DrawHud();
            if(game.CurrentState==NeonGameManager.State.Paused)DrawPause(w);
            if(game.CurrentState==NeonGameManager.State.Over)DrawGameOver(w);
            if(game.CurrentState==NeonGameManager.State.Menu)DrawHome(w);
            if(panel=="store")DrawStore(w,h);
            else if(panel=="character")DrawCharacter(w);
            else if(panel=="radio")DrawRadio(h);
            else if(panel=="settings")DrawSettings();
            GUILayout.EndArea();GUI.matrix=old;
        }
        void Header(string title){GUILayout.BeginHorizontal();GUILayout.Label(title,Title());GUILayout.FlexibleSpace();if(Button("KAPAT",100,46))panel="home";GUILayout.EndHorizontal();}
        void DrawHome(float w)
        {
            GUILayout.BeginVertical(GUI.skin.box,GUILayout.Width(Mathf.Min(w-20,560)));
            GUILayout.Label("NEON SPRINT",Title());
            GUILayout.Label("Üç şeritli şehir koşusu");
            if(Button("OYNA",0,62)){panel="home";game.StartRun();}
            if(Button("MAĞAZA",0,52))panel="store";
            if(Button("KARAKTER",0,52))panel="character";
            if(Button("RADYO",0,52)){panel="radio";if(radio&&stations.Length==0)radio.FindNearbyStations();}
            if(Button("AYARLAR",0,52))panel="settings";
            if(!string.IsNullOrEmpty(message))GUILayout.Label(message);
            GUILayout.EndVertical();
        }
        void DrawHud()
        {
            GUILayout.BeginHorizontal(GUI.skin.box);
            GUILayout.Label("PUAN "+game.Score);GUILayout.Label("KRİSTAL "+game.Gems);
            GUILayout.Label("CAN "+game.Lives);GUILayout.Label("BÖLÜM "+game.Level);
            if(Button("DURAKLAT",125,46))game.Pause();
            GUILayout.EndHorizontal();GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();GUILayout.FlexibleSpace();
            if(Button("RADYO",110,48)){panel="radio";if(radio&&stations.Length==0)radio.FindNearbyStations();}
            GUILayout.EndHorizontal();
        }
        void DrawPause(float w)
        {
            GUILayout.BeginVertical(GUI.skin.box,GUILayout.Width(Mathf.Min(w-20,560)));
            GUILayout.Label("DURAKLATILDI",Title());
            if(Button("DEVAM ET",0,56))game.Resume();
            if(Button("YENİDEN BAŞLAT",0,52))game.StartRun();
            if(Button("ANA MENÜ",0,52)){game.Resume();panel="home";}
            GUILayout.EndVertical();
        }
        void DrawGameOver(float w)
        {
            GUILayout.BeginVertical(GUI.skin.box,GUILayout.Width(Mathf.Min(w-20,560)));
            GUILayout.Label("OYUN BİTTİ",Title());GUILayout.Label("Puan: "+game.Score+"  •  Rekor: "+game.Best);
            if(Button("TEKRAR OYNA",0,56))game.StartRun();
            if(Button("MAĞAZA",0,50))panel="store";
            if(Button("ANA MENÜ",0,50))panel="home";
            GUILayout.EndVertical();
        }
        void DrawStore(float w,float h)
        {
            Header("MAĞAZA  •  "+(store?store.Wallet:0)+" KRİSTAL");
            if(!store)return;
            if(Button("GÜNLÜK KIYAFETİ AL",0,46)){string result;store.ClaimDailyOutfit(out result);message=result;}
            storeScroll=GUILayout.BeginScrollView(storeScroll,GUILayout.Height(h*.66f));
            foreach(var item in store.Catalog)
            {
                GUILayout.BeginHorizontal(GUI.skin.box);GUILayout.BeginVertical();
                GUILayout.Label(item.title+" • "+item.slot);GUILayout.Label("Seviye "+item.level+" • "+item.cost+" kristal");
                GUILayout.EndVertical();GUILayout.FlexibleSpace();
                if(Button(store.IsOwned(item.id)?"GİYDİR":"AÇ",100,46))
                {string result;if(store.UnlockAndEquip(item.id,out result)){var runner=FindObjectOfType<NeonRunnerController>();if(runner)runner.ApplyAppearance(store.Appearance);}message=result;}
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();if(!string.IsNullOrEmpty(message))GUILayout.Label(message);
        }
        void DrawCharacter(float w)
        {
            Header("KARAKTER");if(!store)return;
            GUILayout.Label("Görünüm");
            GUILayout.BeginHorizontal();
            if(Button("KADIN",0,44))store.SetAppearance("female",store.Appearance.face,store.Appearance.hair);
            if(Button("ERKEK",0,44))store.SetAppearance("male",store.Appearance.face,store.Appearance.hair);
            GUILayout.EndHorizontal();
            GUILayout.Label("Ten tonu");GUILayout.BeginHorizontal();
            foreach(string face in new[]{"light","medium","warm","deep"})
                if(Button(face.ToUpperInvariant(),0,42))store.SetAppearance(store.Appearance.gender,face,store.Appearance.hair);
            GUILayout.EndHorizontal();GUILayout.Label("Saç");GUILayout.BeginHorizontal();
            foreach(string hair in new[]{"short","long","curly"})
                if(Button(hair.ToUpperInvariant(),0,42))store.SetAppearance(store.Appearance.gender,store.Appearance.face,hair);
            GUILayout.EndHorizontal();
            if(Button("MAĞAZAYI AÇ",0,46))panel="store";
        }
        void DrawRadio(float h)
        {
            Header("RADYO");GUILayout.BeginHorizontal();
            if(Button("YAKINIMDAKİLER",0,44)&&radio)radio.FindNearbyStations();
            if(Button("DURDUR",105,44)&&radio)radio.StopRadio();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();city=GUILayout.TextField(city,GUILayout.Height(40));
            if(Button("ŞEHİR ARA",120,40)&&radio)radio.FindCityStations(city);GUILayout.EndHorizontal();
            if(!string.IsNullOrEmpty(message))GUILayout.Label(message);
            radioScroll=GUILayout.BeginScrollView(radioScroll,GUILayout.Height(h*.55f));
            foreach(var station in stations)if(station!=null&&Button((station.name??"İsimsiz istasyon")+" • "+(station.country??""),0,46))
                if(radio)radio.PlayStation(station);
            GUILayout.EndScrollView();
        }
        void DrawSettings()
        {
            Header("AYARLAR");if(!audioSettings)return;
            if(Button(audioSettings.SoundEnabled?"SESİ KAPAT":"SESİ AÇ",0,48))audioSettings.SetSound(!audioSettings.SoundEnabled);
            GUILayout.Label("Ses seviyesi: "+audioSettings.Volume+"%");
            audioSettings.SetVolume(Mathf.RoundToInt(GUILayout.HorizontalSlider(audioSettings.Volume,0,100,GUILayout.Height(38))));
            if(Button(audioSettings.VibrationEnabled?"TİTREŞİMİ KAPAT":"TİTREŞİMİ AÇ",0,48))audioSettings.SetVibration(!audioSettings.VibrationEnabled);
        }
        static bool Button(string label,float width,float height)
        {return width>0?GUILayout.Button(label,GUILayout.Width(width),GUILayout.Height(height)):GUILayout.Button(label,GUILayout.ExpandWidth(true),GUILayout.Height(height));}
        static GUIStyle Title(){return new GUIStyle(GUI.skin.label){fontSize=28,fontStyle=FontStyle.Bold,wordWrap=true};}
    }
}