# Depo2 Unity hazırlama ve test adımları

Bu rehber Depo2 içindeki mevcut Capacitor Android uygulamasını silmeden Unity prototipini açmak ve geliştirme APK'sı almak içindir.

## Unity Editor'da ilk açılış

1. Unity Hub ile Unity 6000.0.0f1 sürümünü ve Android Build Support (SDK/NDK + OpenJDK) modüllerini kur.
2. Depo2 klasörünü Unity Hub'dan proje olarak aç.
3. Package Manager'ın ilk içe aktarma/derleme işleminin bitmesini bekle. Console'da C# derleme hatası varsa önce onları düzelt.
4. Menüden Araclar > Neon Sprint > Ana Sahneyi Olustur seç. Bu işlem Assets/Scenes/Main.unity sahnesini oluşturur ve Build Settings listesine ekler. Var olan sahneler silinmez.
5. Menüden Araclar > Neon Sprint > Projeyi Denetle çalıştır. Rapor Logs/NeonSprint-Unity-Validation.txt konumuna yazılır.
6. Unity'de File > Build Settings > Android seçili ve Main sahnesi listede etkin olmalı.
7. Menüden Araclar > Neon Sprint > Android Test APK Derle seç. Çıktı Build/Android/NeonSprint-development.apk olur.

## GitHub Actions ile APK

.github/workflows/unity-android-apk.yml elle çalıştırılan bir geliştirme APK iş akışıdır. GitHub depo ayarlarında Actions secrets bölümüne geçerli Unity lisans dosyası içeriği UNITY_LICENSE adıyla eklenmeden çalışması beklenmemelidir. Bu çıktı test APK'sıdır; Play Store'a yüklenebilir imzalı AAB değildir.

## Korunan Android sürümü

android/ altındaki Capacitor uygulaması ayrı tutulur. Unity geliştirme APK'sı mevcut Android uygulamasının imzasını, paket kimliğini veya Play Console yayın anahtarını değiştirmez. Unity AAB'ye geçiş ancak Unity oyununda reklam/satın alma entegrasyonu, yükleme anahtarı ve cihaz testleri doğrulandıktan sonra yapılmalıdır.

## Tamamlanmamış entegrasyonlar

- Unity tarafında Google Mobile Ads/AdMob SDK kurulumu ve test reklamları.
- Unity tarafında Google Play Billing / IAP doğrulaması.
- Üretim kalitesinde karakter/şehir/orman sanat varlıkları ve animasyonlar.
- Android izinlerinin Unity manifestinde doğrulanması.
- Fiziksel cihazlarda açılış, performans, radyo, ses, titreşim, mağaza ve satın alma testleri.
