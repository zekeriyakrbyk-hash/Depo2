# Depo2 — yalnızca Unity Android geliştirme ve derleme

Depo2'nin oyun çalışma zamanı Unity 6 / C#'tır. Three.js, Vite, JavaScript oyun kodu veya Capacitor köprüsü oyun başlatmak için kullanılmaz. Android uygulaması Unity'nin kendi Android Build Pipeline'ından üretilir.

## Unity Editor ile açılış

1. Unity Hub üzerinden Unity 6000.7.1f1 ve Android Build Support (SDK, NDK, OpenJDK) modüllerini kur.
2. Depo2 klasörünü Unity projesi olarak aç.
3. Package Manager ve C# derlemesinin tamamlanmasını bekle; Console hatalarını gider.
4. **Tools → Neon Sprint → Prepare and Validate Unity Build** aracını çalıştır. Ana sahne yoksa oluşturulur; var olan sahneler silinmez.
5. **Tools → Neon Sprint → Run Read-Only Project Audit** aracını çalıştır ve raporu kontrol et.
6. Android platformunu seç ve Build Settings içinde `Assets/Scenes/Main.unity` sahnesinin etkin olduğunu doğrula.

## Mevcut yükleme imzasını Unity'ye aktarma

- Mevcut `android/app/NeonRun.jks` dosyası korunur; bu dosya Unity oyun çalışma zamanı değildir.
- Yerel ve Git tarafından izlenmeyen `android/key.properties` dosyasını kendi mevcut değerlerinle oluştur.
- Dosyada `storeFile=app/NeonRun.jks`, `storePassword`, `keyAlias` ve `keyPassword` alanları bulunmalıdır.
- Unity Editor'de **Tools → Neon Sprint → Import Existing Android Signing** aracını çalıştır.
- Parolaları veya `key.properties` dosyasını GitHub'a yükleme. İmza ayarlarını değiştirme veya yeni anahtar üretme.

## Unity AAB

Kullanıcı AAB'yi kendisi oluşturacaksa bu adımı Unity Editor'de **File → Build Profiles → Android** üzerinden yapabilir. Depodaki **Tools → Neon Sprint → Build Android App Bundle (AAB)** aracı da Unity Build Pipeline'ını çağırır; ancak kullanıcı talebi olmadan derleme başlatılmaz.

Paket kimliği `com.neonsprint.threed` olarak sabit tutulur. Bu kimlik eski Three.js/ThreeD oyun motoru anlamına gelmez; Android uygulamasının mevcut Play Console kimliğidir.

## Doğrulama sınırı

Unity Editor/CLI ve gerçek Android cihaz testi bu ortamda çalıştırılmadı. C# derlemesi, sahne açılışı, performans, reklam, radyo, mağaza ve imzalı AAB doğrulaması yapılmış sayılmaz.

## Google Play mevcut kullanıcı uyumluluğu

- Depodaki NeonProductIdentity betiği `versionCode 43` ve `versionName 1.1.3` uygular. Play Console'daki en son yayımlanmış versionCode kontrol edilmeden bu değeri artırma veya düşürme.
- Android minimum API seviyesi 26 olarak ayarlanır.
- ARMv7 ve ARM64 hedef mimarileri birlikte etkinleştirilir; bu, yalnızca ARM64 üreten bir pakete göre daha geniş cihaz kapsamı sağlar.
- Google Play Console yeni sürüm oluştururken önceki sürümdeki APK'ların dahil edilmesini önerirse, önceki sürümde kullanılan paketleri yalnızca Play Console'un sunduğu "Önceki sürümünüzden olan uygulama sürümlerini dahil edin" seçeneğiyle koruyun. Eski APK'yı yeni sürüm gibi yeniden numaralandırmayın.
- Bu ayarlar olası mimari/API kapsamı sorunlarını azaltır; Play Console'un gerçek cihaz kataloğu ve önceki AAB/APK manifestleri karşılaştırılmadan tüm cihazların uyumlu olduğu garanti edilemez.
