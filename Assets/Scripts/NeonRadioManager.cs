using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace NeonSprint
{
    [Serializable] public class RadioStation { public string stationuuid,name,url,url_resolved,country,tags; }
    [Serializable] class RadioList { public RadioStation[] items; }

    public sealed class NeonRadioManager : MonoBehaviour
    {
        static readonly string[] Hosts={
            "https://all.api.radio-browser.info",
            "https://de1.api.radio-browser.info",
            "https://nl1.api.radio-browser.info",
            "https://at1.api.radio-browser.info"
        };
        static readonly string[] MusicTags={
            "music","pop","rock","dance","electronic","electronica","jazz",
            "hits","hit radio","top 40","top40","disco","indie","alternative",
            "house","techno","r&b","hip hop","soul","funk","blues","reggae",
            "metal","classic rock","dance pop","adult contemporary","smooth jazz"
        };

        public AudioSource audioSource;
        public event Action<string> StatusChanged;
        public event Action<RadioStation[]> StationsLoaded;
        bool busy;
        bool autoStarted;
        bool foundStation;
        bool streamStarted;

        void Start() { }

        public void OpenRadio()
        {
            if (busy || (audioSource != null && audioSource.isPlaying)) return;
            autoStarted = false;
            FindNearbyStations();
        }

        public void StartAutomaticMusic()
        {
            if (autoStarted || busy) return;
            autoStarted = true;
            string path="/json/stations/search?hidebroken=true&is_https=true&limit=100&order=clickcount&reverse=true";
            StartCoroutine(Fetch(path));
        }

        public void FindNearbyStations()
        {
            if(!busy) StartCoroutine(Nearby());
        }

        IEnumerator Nearby()
        {
            busy=true;
            StatusChanged?.Invoke("Yakındaki müzik istasyonları aranıyor…");
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.FineLocation))
            {
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.FineLocation);
                int permissionWait = 10;
                while (permissionWait-- > 0 &&
                    !UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.FineLocation))
                    yield return new WaitForSeconds(1f);
            }
#endif
            if (!Input.location.isEnabledByUser)
            {
                busy=false;
                StatusChanged?.Invoke("Konum izni yok; genel müzik istasyonları aranıyor.");
                StartAutomaticMusic();
                yield break;
            }

            Input.location.Start();
            int wait=15;
            while(Input.location.status==LocationServiceStatus.Initializing && wait-->0)
                yield return new WaitForSeconds(1);

            if(Input.location.status!=LocationServiceStatus.Running)
            {
                Input.location.Stop();
                busy=false;
                StatusChanged?.Invoke("Konum alınamadı; genel müzik istasyonları aranıyor.");
                StartAutomaticMusic();
                yield break;
            }

            var p=Input.location.lastData;
            Input.location.Stop();
            string path="/json/stations/search?geo_lat="+p.latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)
                +"&geo_long="+p.longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)
                +"&geo_distance=50000&is_https=true&hidebroken=true&limit=100&order=clickcount&reverse=true";
            foundStation=false;
            yield return Fetch(path);
            if(!foundStation)
            {
                StatusChanged?.Invoke("Yakında müzik bulunamadı; genel müzik listesi aranıyor.");
                StartAutomaticMusic();
            }
        }

        public void FindCityStations(string city)
        {
            if(!busy && !string.IsNullOrWhiteSpace(city))
                StartCoroutine(Fetch("/json/stations/bycity/"+UnityWebRequest.EscapeURL(city)+"?hidebroken=true&is_https=true&limit=100"));
        }

        IEnumerator Fetch(string path)
        {
            busy=true;
            foreach(var host in Hosts)
            {
                using(var req=UnityWebRequest.Get(host+path))
                {
                    req.timeout=12;
                    yield return req.SendWebRequest();
                    if(req.result!=UnityWebRequest.Result.Success) continue;

                    RadioList data=null;
                    try
                    {
                        data=JsonUtility.FromJson<RadioList>("{\"items\":"+req.downloadHandler.text+"}");
                    }
                    catch(Exception)
                    {
                        data=null;
                    }

                    if(data==null || data.items==null) continue;

                    var music=new List<RadioStation>();
                    foreach(var station in data.items)
                    {
                        if (station == null || !IsMusicStation(station)) continue;
                        string streamUrl = string.IsNullOrWhiteSpace(station.url_resolved)
                            ? station.url : station.url_resolved;
                        // The radio search requests HTTPS; validate the returned stream too
                        // before attempting playback, including alternate/fallback URLs.
                        if (Uri.TryCreate(streamUrl, UriKind.Absolute, out Uri parsedUrl) &&
                            parsedUrl.Scheme == Uri.UriSchemeHttps)
                            music.Add(station);
                    }

                    StationsLoaded?.Invoke(music.ToArray());
                    if(music.Count>0)
                    {
                        for(int i=0;i<music.Count && i<8;i++)
                        {
                            yield return Play(music[i]);
                            if(streamStarted)
                            {
                                foundStation=true;
                                busy=false;
                                yield break;
                            }
                        }
                        StatusChanged?.Invoke("İlk yayınlar açılamadı; başka sunucu deneniyor.");
                    }
                    StatusChanged?.Invoke("Bu sunucuda uygun müzik yok; başka sunucu deneniyor.");
                }
            }

            busy=false;
            StatusChanged?.Invoke("Radyo sunucularına ulaşılamadı. İnternet bağlantısını kontrol et.");
        }

        static bool IsMusicStation(RadioStation station)
        {
            string tags=((station.tags??"")+" "+(station.name??"")).ToLowerInvariant();
            foreach(string tag in MusicTags)
                if(tags.Contains(tag)) return true;
            return false;
        }

        public void PlayStation(RadioStation station)
        {
            if (station != null && !busy)
                StartCoroutine(PlaySelectedStation(station));
        }

        IEnumerator PlaySelectedStation(RadioStation station)
        {
            busy = true;
            yield return Play(station);
            busy = false;
        }

        IEnumerator Play(RadioStation station)
        {
            streamStarted=false;
            if(audioSource==null) audioSource=gameObject.AddComponent<AudioSource>();
            StatusChanged?.Invoke("Müzik yayını başlatılıyor…");
            string url=string.IsNullOrWhiteSpace(station.url_resolved)?station.url:station.url_resolved;
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri streamUri) ||
                streamUri.Scheme != Uri.UriSchemeHttps)
            {
                StatusChanged?.Invoke("Güvenli olmayan veya geçersiz yayın adresi atlandı.");
                yield break;
            }

            using(var req=UnityWebRequestMultimedia.GetAudioClip(url,AudioType.UNKNOWN))
            {
                var audioHandler = req.downloadHandler as DownloadHandlerAudioClip;
                if (audioHandler != null) audioHandler.streamAudio = true;
                req.timeout=25;
                yield return req.SendWebRequest();
                if(req.result!=UnityWebRequest.Result.Success)
                {
                    StatusChanged?.Invoke("Bu yayın açılamadı; başka istasyon aranıyor.");
                    yield break;
                }

                audioSource.Stop();
                audioSource.clip=DownloadHandlerAudioClip.GetContent(req);
                audioSource.loop=true;
                audioSource.Play();
                streamStarted=true;
                StatusChanged?.Invoke("Canlı müzik: "+station.name);
            }
        }

        public void StopRadio()
        {
            // Cancel location lookup, server requests, and pending stream downloads together.
            StopAllCoroutines();
            busy = false;
            autoStarted = false;
            foundStation = false;
            streamStarted = false;

            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.clip = null;
            }

            if (Input.location.status != LocationServiceStatus.Stopped)
                Input.location.Stop();

            StatusChanged?.Invoke("Yayın durduruldu.");
        }

        void OnDisable()
        {
            StopAllCoroutines();
            busy = false;
            if (Input.location.status != LocationServiceStatus.Stopped)
                Input.location.Stop();
            if (audioSource != null)
                audioSource.Stop();
        }
    }
}