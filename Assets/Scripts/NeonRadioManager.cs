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
            if(!Input.location.isEnabledByUser){busy=false;StatusChanged?.Invoke("Konum servisi kapalı.");yield break;}
            Input.location.Start();int wait=15;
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
                    req.timeout=10;yield return req.SendWebRequest();
                    if(req.result==UnityWebRequest.Result.Success)
                    {
                        var data=JsonUtility.FromJson<RadioList>("{\"items\":"+req.downloadHandler.text+"}");
                        if(data!=null&&data.items!=null)
                        {
                            var music=new List<RadioStation>();
                            foreach(var s in data.items)
                            {
                                string tags=(s==null?"":(s.tags??"")).ToLowerInvariant();
                                bool musicTag=tags.Contains("music")||tags.Contains("pop")||tags.Contains("rock")||
                                    tags.Contains("dance")||tags.Contains("electronic")||tags.Contains("jazz")||
                                    tags.Contains("hits")||tags.Contains("top 40");
                                if(s!=null&&musicTag&&!string.IsNullOrWhiteSpace(s.url_resolved??s.url))music.Add(s);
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
        public void PlayStation(RadioStation station){if(station!=null)StartCoroutine(Play(station));}
        IEnumerator Play(RadioStation s)
        {
            if(audioSource==null)audioSource=gameObject.AddComponent<AudioSource>();
            StatusChanged?.Invoke("Yayın başlatılıyor…");
            string url=string.IsNullOrEmpty(s.url_resolved)?s.url:s.url_resolved;
            using(var req=UnityWebRequestMultimedia.GetAudioClip(url,AudioType.UNKNOWN))
            {
                req.timeout=20;yield return req.SendWebRequest();
                if(req.result!=UnityWebRequest.Result.Success){StatusChanged?.Invoke("Yayın açılamadı.");yield break;}
                audioSource.Stop();audioSource.clip=DownloadHandlerAudioClip.GetContent(req);audioSource.loop=true;audioSource.Play();
                StatusChanged?.Invoke("Canlı yayın: "+s.name);
            }
        }
        public void StopRadio(){if(audioSource)audioSource.Stop();StatusChanged?.Invoke("Yayın durduruldu.");}
    }
}
