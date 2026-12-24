# Depo2 — Tüm Depo Denetimi

Denetim tarihi: 2026-12-25
Hedef dal: `main`

## Kapsam

Depo kökü, `Assets`, `Packages`, `ProjectSettings`, `src`, Android uygulaması, Gradle yapılandırması, `.github/workflows` ve `docs` alanları incelendi. Bu belge bir dosya ağacı dökümü değildir; GitHub dosya arama ve içerik incelemesiyle doğrulanabilen alanların durumunu kaydeder.

## Doğrulanan yapı

- `Assets/Scripts`: koşucu, oyun yöneticisi, giriş, kamera, radyo, kozmetik mağazası, ses ayarları, çözünürlüğe uyumlu oyun arayüzü ve yerel tanılama betikleri mevcut.
- `Assets/Editor`: ana sahne oluşturucu, görsel kurulum, proje doğrulama menüsü ve Android geliştirme APK derleme giriş noktası mevcut. Unity APK iş akışı lisans sırrı gerektirdiği için yalnızca elle başlatılır.
- `Assets/Scenes/Main.unity`: henüz depoda yok. Ana sahne Unity Editor menüsünden oluşturulmalı. Oluşturucu artık oyun HUD'ını, mağaza/radyo/ayar panellerini, titreşim ayarlarını ve şehir/bambu ormanı ortamlarını sahneye bağlıyor. Her beş seviyede ortam değişiyor.
- `Assets/Art`: görsel kurulum betikleri doku klasörlerini bekliyor; gerçek sanat/doku varlıkları henüz doğrulanmadı.
- `Packages/manifest.json`: yalnızca temel Unity modülleri listeleniyor. Unity Ads/Google Mobile Ads ve RevenueCat Unity SDK'ları ekli değil.
- `ProjectSettings`: Unity sürüm dosyası mevcut; Unity Editor tarafından üretilen tam proje ayarları henüz doğrulanmadı.
- `src`: çalışan web oyununun Three.js, AdMob, RevenueCat, mağaza ve tanılama kodları burada.
- `android`: mevcut yayın uygulaması Capacitor tabanlı; paket kimliği `com.neonsprint.threed`, min SDK 26, compile SDK 36, target SDK 35.
- `.github/workflows`: Capacitor AAB ve debug APK iş akışlarına ek olarak, Unity lisansı gerektiren elle başlatılan bir Unity geliştirme APK iş akışı eklendi. Unity için Play'e hazır imzalı AAB akışı henüz yok.
- Kök dizindeki eski/benzer web dosyaları ile `src/` giriş dosyaları birlikte bulunuyor. Paket komutları `src` tabanlı Vite derlemesini kullanıyor; benzer görünen kök dosyalar silinmedi.

## Bu turda yapılan güvenli düzenlemeler

1. Unity ana sahne kurulumuna Android uygulama kimliği `com.neonsprint.threed` ve eski Input Manager girdi modu eklendi. Böylece mevcut klavye/dokunmatik `Input` çağrıları için Unity proje ayarı açıkça yapılandırılır.
2. Sahne kurulumunda `NeonAudioSettings` bileşeni oluşturuluyor.
3. `NeonGameManager`, ses ayarları bileşenini buluyor ve çarpışmada kullanıcının titreşim tercihi açıksa titreşim çağırıyor.
4. Unity için bölüm/skor/kristal/can bilgisi, koşuya başlatma/duraklatma, mağaza, günlük kıyafet, otomatik radyo paneli, ses seviyesi ve titreşim ayarları sunan NeonRuntimeUI.cs eklendi; mağazadan giydirilen görünümün karaktere uygulanması bağlandı.
5. NeonEnvironmentController.cs ile ilk beş seviyede şehir, sonraki beş seviyede bambu ormanı ve bu iki ortam arasında dönüşümlü bölüm yapısı eklendi. Ortamlar prosedürel başlangıç geometrisidir; gerçek sanat varlıkları değildir.
6. NeonProjectValidator.cs ile Unity Editor içinden proje/Android modül/sahne/girdi ayarlarını denetleyen rapor menüsü eklendi.
7. NeonAndroidBuild.cs ve elle çalıştırılan unity-android-apk.yml ile Unity geliştirme APK'sı üretmek için ayrı bir yol eklendi. Bu iş akışı henüz çalıştırılmadı ve UNITY_LICENSE GitHub sırrı gerektiriyor.
8. Unity Editor'ın yerel Library, Temp, Logs, Build gibi çıktıları .gitignore kapsamına alındı.
9. Radyo yakın çevrede istasyon bulamazsa genel müzik aramasına geçecek, ilk yayın açılamazsa alternatif istasyonları deneyecek şekilde düzenlendi.
10. Oyun 60 FPS hedefi ve ekranın uykuya geçmesini önleyen ayarla başlıyor; engel materyalleri tekrar kullanılarak her engelde yeni materyal oluşturulması önlendi.
11. Var olan Three.js/Capacitor Android akışı, uygulama kimliği, reklam ve satın alma dosyaları, imzalama yapılandırması ve depodaki dosyalar silinmedi veya değiştirilmedi.

## Hâlâ engel olan işler

- Unity Editor açılışı, C# derlemesi, sahnenin kaydedilmesi ve Android Unity build henüz gerçek Unity Editor ortamında çalıştırılmadı. Projeyi Denetle menüsü ve Android Test APK Derle menüsü eklendi; çalıştırılmaları bekleniyor.
- Unity sahnesi hâlâ temel prosedürel geometri kullanıyor; yüksek kaliteli karakter, şehir ve bambu ormanı varlıkları tamamlanmış değil.
- Unity tarafında AdMob ve satın alma SDK entegrasyonu yok. Mevcut AdMob/RevenueCat bağlantıları Capacitor uygulamasına ait; Unity'ye otomatik taşınmış sayılmaz.
- Unity Android AAB üretim hattı yok. Mevcut imzalı AAB iş akışı Capacitor/Vite uygulamasını üretir; Unity iş akışı yalnızca geliştirme APK'sı içindir.
- Gerçek cihaz testi, performans/çökme testi, radyo akışı testi, satın alma doğrulaması ve reklam gösterimi testi yapılmadı.
- Denetim notlarında depoda takip edilen bir keystore bulunduğu belirtiliyor. Depo herkese açık olduğundan yükleme anahtarı açığa çıkmış kabul edilmeli. Anahtar dosyasını veya Play App Signing anahtarını gelişigüzel silmeyin; Play Console üzerinden yalnızca upload key yenileme sürecini değerlendirin. Gizli değerler bu rapora yazılmadı.

## Sonuç

Depo içindeki mevcut sistemler korunarak güvenli Unity hazırlıkları yapıldı. Ancak Depo2 henüz doğrulanmış, cihazda çalışan Unity Android oyunu değildir. Unity Editor derlemesi ve Play'e yüklenebilir Unity imzalı AAB doğrulanmadan tamamlandı olarak işaretlenmemelidir. Capacitor AAB iş akışı artık imzalama sırları yoksa başarısız olacak ve AAB imzasını doğrulayacak şekilde sıkılaştırıldı; bu değişiklikten sonraki yeni çalıştırma henüz doğrulanmadı.
