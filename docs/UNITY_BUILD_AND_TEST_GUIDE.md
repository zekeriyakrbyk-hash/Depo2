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

## Unity Build Automation — pre-build betiği

- Depodaki `BuildScripts/pre-build.sh` betiği RVM PATH uyarısını susturma ayarını build makinesinin `~/.rvmrc` dosyasına ekler; PATH sıralamasındaki gerçek bir problemi düzeltmez.
- Unity Dashboard → **Development → Build Automation → Configurations** bölümünde Android build target'ını düzenle.
- **Advanced Settings → Script hooks → Pre-Build Script** alanına depo köküne göre `BuildScripts/pre-build.sh` yolunu yaz ve değişiklikleri kaydet.
- Betiğin Git dosya modu çalıştırılabilir (`100755`) olmalıdır. Bu depoda dosya modu ayrıca düzeltildi.
- Build logunda betiğin çıktısı olan `RVM PATH mismatch warning setting prepared` satırını kontrol et. Bu satır görünmüyorsa hook çalışmamıştır.
- Pre-build hook yapılandırmasının Unity Dashboard tarafında kaydedildiği bu depodan doğrulanamaz; Dashboard'da ayrıca kontrol edilmelidir.

## Unity AAB

Kullanıcı AAB'yi kendisi oluşturacaksa bu adımı Unity Editor'de **File → Build Profiles → Android** üzerinden yapabilir. Depodaki **Tools → Neon Sprint → Build Android App Bundle (AAB)** aracı da Unity Build Pipeline'ını çağırır; ancak kullanıcı talebi olmadan derleme başlatılmaz.

Paket kimliği `com.neonsprint.threed` olarak sabit tutulur. Bu kimlik eski Three.js/ThreeD oyun motoru anlamına gelmez; Android uygulamasının mevcut Play Console kimliğidir.

## Doğrulama sınırı

Unity Editor/CLI ve gerçek Android cihaz testi bu ortamda çalıştırılmadı. C# derlemesi, sahne açılışı, performans, reklam, radyo, mağaza ve imzalı AAB doğrulaması yapılmış sayılmaz.

## Google Play mevcut kullanıcı uyumluluğu

- Depodaki NeonProductIdentity betiği şu anda `versionCode 98` ve `versionName 1.1.98` uygular. Yeni AAB yüklemeden önce Play Console'daki en son kullanılan versionCode değerinin daha düşük olduğunu doğrula.
- Android minimum API seviyesi 26 olarak ayarlanır.
- ARMv7 ve ARM64 hedef mimarileri birlikte etkinleştirilir; bu, yalnızca ARM64 üreten bir pakete göre daha geniş cihaz kapsamı sağlar.
- Google Play Console yeni sürüm oluştururken önceki sürümdeki APK'ların dahil edilmesini önerirse, önceki sürümde kullanılan paketleri yalnızca Play Console'un sunduğu "Önceki sürümünüzden olan uygulama sürümlerini dahil edin" seçeneğiyle koruyun. Eski APK'yı yeni sürüm gibi yeniden numaralandırmayın.
- Bu ayarlar olası mimari/API kapsamı sorunlarını azaltır; Play Console'un gerçek cihaz kataloğu ve önceki AAB/APK manifestleri karşılaştırılmadan tüm cihazların uyumlu olduğu garanti edilemez.
