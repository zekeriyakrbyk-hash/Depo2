// Konum: Assets/Scripts/SesYoneticisi.cs
// Sahnede boş bir "SesYoneticisi" objesine ekle.
using UnityEngine;
using UnityEngine.Audio;

public class SesYoneticisi : MonoBehaviour
{
    public static SesYoneticisi Ornek { get; private set; }

    [Header("Sesler")]
    public AudioClip kosu;
    public AudioClip ziplama;
    public AudioClip carpma;

    [Header("Mixer grubu (isteğe bağlı)")]
    public AudioMixerGroup efektGrubu;

    AudioSource kosuKaynagi;
    AudioSource efektKaynagi;

    void Awake()
    {
        Ornek = this;
        kosuKaynagi = KaynakEkle();
        kosuKaynagi.clip = kosu;
        kosuKaynagi.loop = true;
        efektKaynagi = KaynakEkle();
    }

    AudioSource KaynakEkle()
    {
        var kaynak = gameObject.AddComponent<AudioSource>();
        kaynak.playOnAwake = false;
        kaynak.outputAudioMixerGroup = efektGrubu;
        return kaynak;
    }

    void Start() => KosuBaslat();

    public void KosuBaslat()
    {
        if (kosu != null && !kosuKaynagi.isPlaying) kosuKaynagi.Play();
    }

    public void KosuDurdur() => kosuKaynagi.Stop();

    public void Zipla() => Cal(ziplama);

    public void Carp()
    {
        KosuDurdur();
        Cal(carpma);
    }

    void Cal(AudioClip klip)
    {
        if (klip != null) efektKaynagi.PlayOneShot(klip);
    }
}
