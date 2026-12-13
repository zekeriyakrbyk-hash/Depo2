# Neon Sprint 3D

Mobil ve masaüstü tarayıcılarda çalışan, Three.js ile oluşturulmuş 3D sonsuz koşu oyunu. Şehir, karakter ve engeller kodla üretildiği için harici model dosyalarına gerek yoktur. Ses efektleri Web Audio ile cihaz üzerinde oluşturulur; ses tercihi ve rekor cihazda saklanır.

## Geliştirme

```sh
npm ci
npm run dev
```

Üretim web paketi:

```sh
npm run build
```

## Kontroller

- Bilgisayar: `←` / `→` veya `A` / `D` ile şerit değiştir; `↑`, `W` veya `Boşluk` ile zıpla.
- Telefon/tablet: Cihazı dikey veya yatay tut; oyun ekranla birlikte yeniden boyutlanır. Sağa-sola kaydırarak şerit değiştir; yukarı kaydırarak veya oyun alanına dokunarak zıpla.
- Ayarlardan dokunmatik yön kontrolü, telefonu sağa-sola yatırma veya ikisini birlikte seçilebilir; eğim hassasiyeti de ayarlanabilir.
- Ayarlardan oyun/radyo ses seviyesi belirlenebilir, oyun sesi tamamen açılıp kapatılabilir ve çarpma oyun sonu gibi olaylar için titreşim ayrı açılıp kapatılabilir.
- Pembe bloklardan şerit değiştirerek kaç; alçak bariyerlerin üzerinden zıpla. Üç enerjin var.
- Parkurda kristallerin yakınında çıkan zıplama ayakkabılarını topla; sonraki zıplama yüksek bir gökyüzü sıçrayışına dönüşür. Güç rastgele kullanılmaz ve ekrana dokunup zıplayarak etkinleştirilir.

## Android

Android uygulama kimliği `com.neonsprint.threed`. Android build, GitHub Actions ile AAB artifact'ı üretir. Play Store’a gönderirken geliştirici bilgileri, gizlilik politikası, içerik derecelendirmesi ve mağaza görselleri Play Console’da tamamlanmalıdır.

Play Store'a yeni sürüm yüklendiğinde kullanıcıların cihaz ayarlarına göre güncelleme alması sağlanır. Aylık küçük içerik/iyileştirme sürümleri uygun bir başlangıç temposudur; yeni sürümü hazırlayıp Play Console'da yayınlamak geliştiricinin işlemidir. Mevcut GitHub Actions akışı AAB üretir, Play Store'a otomatik yayın yapmaz.

Ödüllü devam/can reklamı ve radyo dinlemesi durdurulunca (en az 20 saniye dinleme ve üç dakika reklam aralığıyla) geçiş reklamı AdMob eklentisiyle bağlanmıştır. Radyo yayın akışının içine reklam eklenmez. Depodaki kimlikler Google test reklamlarıdır. Gerçek reklam geliri için `android/app/src/main/res/values/strings.xml` içindeki `admob_app_id` ve `index.html` içindeki `rewardedAndroid` / `interstitialAndroid` değerlerini kendi AdMob kimliklerinle değiştir. AdMob kimlikleri şifre değildir; hesap parolası veya ödeme bilgisi paylaşma.

Yakındaki istasyonları bulmak için kullanıcı onayıyla yaklaşık konum Radio Browser dizinine gönderilir; oyun bu konumu saklamaz. Konum izni vermeden şehir adıyla arama da kullanılabilir. Rekor ve ses tercihi cihazda saklanır. Oyun tek oyunculudur; çevrimiçi skor tablosu veya sunucu kontrollü etkinlik sistemi içermez.

## Günlük ödül ve mağaza

Mağazada her yerel takvim gününde bir kez sade bir kıyafet denemesi alınabilir; deneme gece yarısında sona erer. Kalıcı kıyafetlerin bir açılma seviyesi ve kristal fiyatı vardır; seviyeye ulaşmadan daha yüksek kristal bedeliyle erken açılabilir. Oyuncu görünümü, yüz tonu, saç ve kadın/erkek görünümü ücretsiz değiştirilebilir. Kristaller koşu sırasında toplanır ve cihazda saklanır. Günlük hak, seviye ve cüzdan sunucuya bağlı olmadığından cihaz saati/depolamasıyla değiştirilebilir; çevrimiçi rekabet avantajı veya nakit değeri taşımaz.

Gerçek kristal satın alımlarını etkinleştirmek için:

1. Play Console'da `com.neonsprint.threed` uygulaması altında tek seferlik/Managed ürünler olarak `neon_crystals_200`, `neon_crystals_450`, `neon_crystals_1000` ve `neon_crystals_1650` kimliklerini oluşturun.
2. RevenueCat'te aynı Android uygulamasını ve ürünleri ekleyin; Google Play bağlantısını RevenueCat'in yönergelerine göre yetkili bir hizmet hesabıyla kurun. Bu hizmet hesabı anahtarını depoya veya sohbete koymayın.
3. RevenueCat Android uygulamasının **public SDK key** değerini yerel derleme için `.env.local` dosyasında `VITE_REVENUECAT_ANDROID_API_KEY=...` olarak tanımlayın. GitHub Actions derlemeleri için bunu Depo2'nin **Settings → Secrets and variables → Actions → Variables** bölümünde `REVENUECAT_ANDROID_API_KEY` adıyla ekleyin. Bu Android public SDK key uygulama paketinde yer alır; RevenueCat secret key'i veya hizmet hesabı özel anahtarı değildir.
4. AAB'yi Play Console'un dahili test kanalına yükleyin, lisans test kullanıcılarını ekleyin ve satın alımları gerçek ödeme almadan test edin.

Önerilen fiyat kademeleri sırasıyla 25, 50, 100 ve 150 TL'dir; bölgesel vergiler ve Play Console fiyatlandırması nedeniyle uygulamada Google Play'in sunduğu gerçek yerel fiyat gösterilir. Paketler yalnızca RevenueCat'in başarılı satın alma yanıtından sonra cüzdana eklenir. Ürünler ve anahtar eklenene kadar kristal satın alımları uygulamada etkinleşmez.