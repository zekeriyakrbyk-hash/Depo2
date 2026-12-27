using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace NeonSprint
{
    [Serializable] public class RadioStation { public string stationuuid,name,url,url_resolved,country,tags; }
    [Serializable] class RadioList { public RadioStation[] items; }
    [Serializable] class RadioServer { public string name; public string ip; }
    [Serializable] class RadioServerList { public RadioServer[] items; }

    public sealed class NeonRadioManager : MonoBehaviour
    {
        const string DiscoveryHost="https://all.api.radio-browser.info";
        static readonly string[] FallbackHosts={"https://de1.api.radio-browser.info","https://nl1.api.radio-browser.info","https://fi1.api.radio-browser.info"};
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject nativePlayer;
        AndroidJavaProxy preparedListener;
        AndroidJavaProxy errorListener;
#endif
        public AudioSource audioSource;
        public event Action<string> StatusChanged;
        public event Action<RadioStation[]> StationsLoaded;
        bool busy;
        public void FindNearbyStations(){if(!busy)StartCoroutine(Nearby());}
        IEnumerator Nearby()
        {
            busy=true;StatusChanged?.Invoke("Konum izni bekleniyor…");
            // Start even when isEnabledByUser is false: on Android this call can
            // trigger the first-time runtime permission prompt. If location services
            // are disabled or permission is denied, the status check below handles it.
            Input.location.Start();int wait=20;
            while(Input.location.status==LocationServiceStatus.Initializing&&wait-->0)yield return new WaitForSeconds(1);
            if(Input.location.status!=LocationServiceStatus.Running){Input.location.Stop();busy=false;StatusChanged?.Invoke("Konum alınamadı.");yield break;}
            var p=Input.location.lastData;Input.location.Stop();
            string path="/json/stations/search?geo_lat="+p.latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)+"&geo_long="+p.longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)+"&geo_distance=50000&is_https=true&hidebroken=true&limit=25&order=clickcount&reverse=true";
            yield return Fetch(path);
        }
        public void FindCityStations(string city)
        {if(!busy&&!string.IsNullOrWhiteSpace(city))StartCoroutine(Fetch("/json/stations/bycity/"+UnityWebRequest.EscapeURL(city)+"?hidebroken=true&is_https=true&limit=25"));}
        IEnumerator Fetch(string path)
        {
            busy=true;
            var hosts=new List<string>();

            // Radio Browser mirrors change over time. Discover active mirrors at
            // runtime instead of depending only on a stale, hard-coded host list.
            using(var discovery=UnityWebRequest.Get(DiscoveryHost+"/json/servers"))
            {
                discovery.timeout=8;
                discovery.SetRequestHeader("Accept","application/json");
                yield return discovery.SendWebRequest();
                if(discovery.result==UnityWebRequest.Result.Success)
                {
                    try
                    {
                        var mirrors=JsonUtility.FromJson<RadioServerList>("{\"items\":"+discovery.downloadHandler.text+"}");
                        if(mirrors!=null&&mirrors.items!=null)
                            foreach(var mirror in mirrors.items)
                            {
                                if(mirror==null||string.IsNullOrWhiteSpace(mirror.name))continue;
                                string host="https://"+mirror.name.Trim();
                                if(host.StartsWith("https://",StringComparison.OrdinalIgnoreCase)&&!hosts.Contains(host))
                                    hosts.Add(host);
                            }
                    }
                    catch(Exception ex)
                    {
                        Debug.LogWarning("[NeonRadio] Mirror discovery parse failed: "+ex.Message);
                    }
                }
                else Debug.LogWarning("[NeonRadio] Mirror discovery failed: "+discovery.error);
            }

            foreach(var fallback in FallbackHosts)
                if(!hosts.Contains(fallback))hosts.Add(fallback);

            foreach(var host in hosts)
            {
                RadioStation[] foundStations=null;
                using(var req=UnityWebRequest.Get(host+path))
                {
                    // Unity supplies its platform User-Agent automatically. Radio Browser
                    // documents this header, but Unity warns custom overrides may be ignored.
                    req.SetRequestHeader("Accept","application/json");
                    req.timeout=10;
                    yield return req.SendWebRequest();
                    if(req.result==UnityWebRequest.Result.Success)
                    {
                        try
                        {
                            var data=JsonUtility.FromJson<RadioList>("{\"items\":"+req.downloadHandler.text+"}");
                            if(data!=null&&data.items!=null)
                            {
                                var ranked=new List<RadioStation>();
                                foreach(var station in data.items)
                                    if(MusicPriority(station)>=0)ranked.Add(station);
                                ranked.Sort((a,b)=>MusicPriority(b).CompareTo(MusicPriority(a)));

                                var music=new List<RadioStation>();
                                int arabesqueCount=0;
                                foreach(var station in ranked)
                                {
                                    string tags=(station.tags??"").ToLowerInvariant();
                                    bool arabesque=tags.Contains("arabesk")||tags.Contains("arabesque");
                                    if(arabesque&&arabesqueCount>=1)continue;
                                    if(arabesque)arabesqueCount++;
                                    music.Add(station);
                                }

                                if(music.Count>0)
                                    foundStations=music.ToArray();
                                else
                                    Debug.LogWarning("[NeonRadio] Mirror returned no matching music stations: "+host);
                            }
                        }
                        catch(Exception ex)
                        {
                            Debug.LogWarning("[NeonRadio] Station response parse failed: "+ex.Message);
                        }
                    }
                    else Debug.LogWarning("[NeonRadio] Station request failed ("+req.responseCode+"): "+req.error+" | "+host);
                }

                // Yield only after the request and its try/catch have both finished.
                if(foundStations!=null)
                {
                    StationsLoaded?.Invoke(foundStations);
                    yield return Play(foundStations[0]);
                    busy=false;
                    yield break;
                }
            }

            busy=false;
            StatusChanged?.Invoke("Müzik istasyonu bulunamadı veya radyo sunucularına ulaşılamadı.");
        }
        static readonly string[] PreferredMusicTags={
            "pop","top 40","hits","dance","electronic","house","disco",
            "rock","indie","alternative","jazz","soul","funk","r&b",
            "hip hop","rap","reggae","country","blues","classical","metal"
        };
        static readonly string[] NonMusicTags={"news","talk","speech","sports","religion","podcast"};

        static int MusicPriority(RadioStation station)
        {
            if(station==null)return -1;
            string tags=(station.tags??"").ToLowerInvariant();
            if(string.IsNullOrWhiteSpace(tags))return -1;
            foreach(string blocked in NonMusicTags)
                if(tags.Contains(blocked))return -1;

            // Pop is the clear first choice. Other music styles remain available.
            if(tags.Contains("pop")||tags.Contains("top 40")||tags.Contains("hits"))return 100;
            if(tags.Contains("dance")||tags.Contains("electronic")||tags.Contains("house")||tags.Contains("disco"))return 80;
            if(tags.Contains("rock")||tags.Contains("indie")||tags.Contains("alternative")||
                tags.Contains("hip hop")||tags.Contains("hip-hop")||tags.Contains("rap"))return 70;
            if(tags.Contains("jazz")||tags.Contains("soul")||tags.Contains("funk")||tags.Contains("r&b"))return 60;
            if(tags.Contains("reggae")||tags.Contains("country")||tags.Contains("blues")||tags.Contains("classical")||tags.Contains("metal"))return 50;
            // Arabesque is allowed, but deliberately ranked far below the preferred genres.
            if(tags.Contains("arabesk")||tags.Contains("arabesque"))return 10;
            foreach(string genre in PreferredMusicTags)
                if(tags.Contains(genre))return 40;
            if(tags.Contains("music"))return 30;
            return -1;
        }

        public void PlayStation(RadioStation station){if(station!=null)StartCoroutine(Play(station));}
        IEnumerator Play(RadioStation s)
        {
            string url=string.IsNullOrWhiteSpace(s.url_resolved)?s.url:s.url_resolved;
            if(string.IsNullOrWhiteSpace(url))
            {
                StatusChanged?.Invoke("Bu istasyonun yayın adresi eksik.");
                yield break;
            }

            StatusChanged?.Invoke("Canlı yayın hazırlanıyor…");
#if UNITY_ANDROID && !UNITY_EDITOR
            // A live radio stream is an endless HTTP response. Downloading it as a
            // finite AudioClip waits for the response to finish and commonly times out.
            // Android MediaPlayer supports true network streaming and asynchronous prepare.
            StopNativePlayer();
            try
            {
                nativePlayer=new AndroidJavaObject("android.media.MediaPlayer");
                nativePlayer.Call("setAudioStreamType",3); // STREAM_MUSIC
                nativePlayer.Call("setDataSource",url);
                preparedListener=new RadioPreparedListener(OnNativePrepared);
                errorListener=new RadioErrorListener(OnNativeError);
                nativePlayer.Call("setOnPreparedListener",preparedListener);
                nativePlayer.Call("setOnErrorListener",errorListener);
                nativePlayer.Call("prepareAsync");
            }
            catch(Exception ex)
            {
                StopNativePlayer();
                StatusChanged?.Invoke("Android radyo başlatılamadı: "+ex.Message);
            }
            yield break;
#else
            if(audioSource==null)audioSource=gameObject.AddComponent<AudioSource>();
            using(var req=UnityWebRequestMultimedia.GetAudioClip(url,AudioType.UNKNOWN))
            {
                req.timeout=20;
                yield return req.SendWebRequest();
                if(req.result!=UnityWebRequest.Result.Success)
                {
                    StatusChanged?.Invoke("Yayın açılamadı: "+req.error);
                    yield break;
                }
                AudioClip nextClip=DownloadHandlerAudioClip.GetContent(req);
                if(nextClip==null)
                {
                    StatusChanged?.Invoke("İstasyondan ses verisi alınamadı.");
                    yield break;
                }
                AudioClip previousClip=audioSource.clip;
                audioSource.Stop();
                audioSource.clip=nextClip;
                audioSource.loop=true;
                audioSource.playOnAwake=false;
                audioSource.spatialBlend=0f;
                audioSource.Play();
                if(previousClip!=null&&previousClip!=nextClip)Destroy(previousClip);
                StatusChanged?.Invoke(audioSource.isPlaying?"Yayın başladı: "+s.name:"Ses başlatılamadı.");
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        sealed class RadioPreparedListener : AndroidJavaProxy
        {
            readonly Action<AndroidJavaObject> callback;
            public RadioPreparedListener(Action<AndroidJavaObject> onPrepared)
                : base("android.media.MediaPlayer$OnPreparedListener"){callback=onPrepared;}
            public void onPrepared(AndroidJavaObject player){if(callback!=null)callback(player);}
        }

        sealed class RadioErrorListener : AndroidJavaProxy
        {
            readonly Func<AndroidJavaObject,int,int,bool> callback;
            public RadioErrorListener(Func<AndroidJavaObject,int,int,bool> onError)
                : base("android.media.MediaPlayer$OnErrorListener"){callback=onError;}
            public bool onError(AndroidJavaObject player,int what,int extra)
            {return callback!=null&&callback(player,what,extra);}
        }

        void OnNativePrepared(AndroidJavaObject player)
        {
            try
            {
                player.Call("start");
                StatusChanged?.Invoke("Canlı radyo yayını başladı.");
            }
            catch(Exception ex){StatusChanged?.Invoke("Radyo oynatılamadı: "+ex.Message);}
        }

        bool OnNativeError(AndroidJavaObject player,int what,int extra)
        {
            StatusChanged?.Invoke("Radyo yayın hatası ("+what+"/"+extra+").");
            StopNativePlayer();
            return true;
        }

        void StopNativePlayer()
        {
            if(nativePlayer==null)return;
            try{nativePlayer.Call("stop");}catch{}
            try{nativePlayer.Call("release");}catch{}
            nativePlayer.Dispose();
            nativePlayer=null;
            preparedListener=null;
            errorListener=null;
        }
#endif

        public void StopRadio()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            StopNativePlayer();
#endif
            if(audioSource)audioSource.Stop();
            StatusChanged?.Invoke("Yayın durduruldu.");
        }

        void OnDestroy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            StopNativePlayer();
#endif
        }
    }
}
