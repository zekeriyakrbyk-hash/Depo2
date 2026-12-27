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
        static readonly string[] Hosts={"https://all.api.radio-browser.info","https://de1.api.radio-browser.info","https://nl1.api.radio-browser.info","https://at1.api.radio-browser.info"};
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
            foreach(var host in Hosts)
            {
                using(var req=UnityWebRequest.Get(host+path))
                {
                    // Radio Browser asks API clients to identify themselves with a
                    // descriptive User-Agent; omitting it can lead to rejected requests.
                    req.SetRequestHeader("User-Agent","NeonSprint3D/1.1.100");
                    req.SetRequestHeader("Accept","application/json");
                    req.timeout=10;
                    yield return req.SendWebRequest();
                    if(req.result==UnityWebRequest.Result.Success)
                    {
                        var data=JsonUtility.FromJson<RadioList>("{\"items\":"+req.downloadHandler.text+"}");
                        if(data!=null&&data.items!=null)
                        {
                            var ranked=new List<RadioStation>();
                            foreach(var s in data.items)
                                if(MusicPriority(s)>=0) ranked.Add(s);
                            ranked.Sort((a,b)=>MusicPriority(b).CompareTo(MusicPriority(a)));
                            // Keep arabesque as an occasional fallback, never the dominant station type.
                            var music=new List<RadioStation>();
                            int arabesqueCount=0;
                            foreach(var s in ranked)
                            {
                                bool arabesque=((s.tags??"").ToLowerInvariant().Contains("arabesk")||
                                    (s.tags??"").ToLowerInvariant().Contains("arabesque"));
                                if(arabesque && arabesqueCount>=1) continue;
                                if(arabesque) arabesqueCount++;
                                music.Add(s);
                            }
                            StationsLoaded?.Invoke(music.ToArray());
                            if(music.Count>0)yield return Play(music[0]);else StatusChanged?.Invoke("Uygun müzik istasyonu bulunamadı.");
                            busy=false;yield break;
                        }
                    }
                }
            }
            busy=false;StatusChanged?.Invoke("Radyo sunucularına ulaşılamadı. Bağlantıyı kontrol et.");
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
            if(audioSource==null)audioSource=gameObject.AddComponent<AudioSource>();
            StatusChanged?.Invoke("Yayın başlatılıyor…");
            string url=string.IsNullOrWhiteSpace(s.url_resolved)?s.url:s.url_resolved;
            if(string.IsNullOrWhiteSpace(url))
            {
                StatusChanged?.Invoke("Bu istasyonun yayın adresi eksik.");
                yield break;
            }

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

                // UnityWebRequest-created clips are runtime assets; release the previous
                // one after the replacement is safely installed to avoid station-switch leaks.
                if(previousClip!=null && previousClip!=nextClip)
                    Destroy(previousClip);

                StatusChanged?.Invoke(audioSource.isPlaying
                    ? "Canlı yayın: "+s.name
                    : "Yayın verisi alındı ancak ses başlatılamadı.");
            }
        }
        public void StopRadio(){if(audioSource)audioSource.Stop();StatusChanged?.Invoke("Yayın durduruldu.");}
    }
}
