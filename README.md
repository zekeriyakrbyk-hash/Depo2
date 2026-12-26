# Neon Sprint — Unity 3D

Depo2'nin tek oyun çalışma zamanı Unity 6 ve C#'tır. Three.js, Vite, JavaScript oyun döngüsü ve Capacitor oyun başlatıcısı Unity oyununu çalıştırmak için kullanılmaz.

## Unity projesi

- Unity sürümü: `6000.7.1f1` (ProjectSettings/ProjectVersion.txt içindeki kayıt)
- Oyun kodları: `Assets/Scripts/`
- Editör araçları ve sahne oluşturucu: `Assets/Editor/`
- Android manifest eklentisi: `Assets/Plugins/Android/AndroidManifest.xml`
- Paketler: `Packages/manifest.json`
- Ana sahne: Unity Editor'de **Tools → Neon Sprint → Prepare and Validate Unity Build** veya **Araclar → Neon Sprint → Ana Sahneyi Olustur** ile oluşturulur.

## Oyun sistemleri

- 5 konumlu, virajlı ve eğimli, bölüm temasına göre genişliği değişen koşu yolu.
- Şehir, bambu ormanı, kıyı, dağ geçidi ve gece metropolü çevreleri.
- Dokunmatik sağ/sol, zıplama ve kayma kontrolleri; kamera-yol yönüne göre düzeltilmiş sağ/sol eşlemesi.
- Engeller, bariyerler, kristaller, mıknatıs, zıplama ayakkabısı ve uçuş güçlendirmeleri.
- Hızlanma, bölüm hedefi, enerji çekirdekleri, skor, can ve bölüm açma.
- Karakter animasyonu, kıyafet/saç kozmetikleri ve oyun içi mağaza arayüzü.
- Dinamik özgün müzik, ses/titreşim ayarları, radyo yöneticisi.
- Günlük görevler, yerel skor kayıtları ve isteğe bağlı, sınırlı Android bildirimleri.
- Reklam ve satın alma sağlayıcıları için entegrasyon köprüleri.

Bu sistemlerin bazıları prototip/sağlayıcı arayüzü düzeyindedir. Gerçek AdMob, Google Play Billing/RevenueCat, radyo yayınları ve cihaz bildirimleri gerçek cihazda ayrıca bağlanıp test edilmelidir.

## Android uygulama kimliği ve mevcut imza

Uygulama kimliği `com.neonsprint.threed` olarak korunur. Mevcut yükleme anahtarı dosyası `android/app/NeonRun.jks` konumunda bırakılmıştır. `android/app/NeonRun.jks` yalnızca mevcut yükleme anahtarını Unity Player Settings'e aktarmak için korunur. Eski Android/Capacitor Gradle projesi Unity oyununu derlemek veya başlatmak için kullanılmaz.

Unity Editor'de mevcut imzayı içe aktarmak için yerel, Git tarafından izlenmeyen `android/key.properties` dosyası gerekir. Dosya aşağıdaki alanları içermelidir:

```properties
storeFile=app/NeonRun.jks
storePassword=YOUR_EXISTING_STORE_PASSWORD
keyAlias=YOUR_EXISTING_KEY_ALIAS
keyPassword=YOUR_EXISTING_KEY_PASSWORD
```

Gerçek değerleri yalnızca kendi cihazında/yerel dosyanda kullan. Bu dosyayı, parolaları veya yeni anahtarları GitHub'a yükleme. Unity Editor menüsünden **Tools → Neon Sprint → Import Existing Android Signing** seçeneğini çalıştır. Unity AAB çıktısı Unity Editor menüsündeki **Tools → Neon Sprint → Build Android App Bundle (AAB)** aracıyla üretilebilir. Bu araç Unity'nin Android Build Pipeline'ını kullanır; mevcut imza değerleri yerel `android/key.properties` dosyasından içe aktarılır.

**Güvenlik:** Depo herkese açıkken `NeonRun.jks` dosyası Git geçmişinde erişilebilir durumdadır. Dosyanın korunması isteğin doğrultusunda sürdürüldü; ancak açığa çıkmış yükleme anahtarı olarak değerlendirilmesi ve Play Console üzerinden yükleme anahtarı sıfırlama seçeneğinin incelenmesi gerekir. Play App Signing anahtarı ile yükleme anahtarı aynı şey değildir.

## Doğrulama durumu

Bu değişiklikler Unity kaynak projesini ve geçiş kodlarını düzenler. Bu ortamda Unity Editor/CLI çalıştırılmadığından C# derlemesi, sahne açılışı, Android cihaz testi, performans testi veya imzalı AAB doğrulaması yapılmış değildir. Bu nedenle proje test edilmiş/yayına hazır olarak işaretlenmez.
