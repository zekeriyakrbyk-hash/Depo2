# Depo2 — oyun tasarımı ve teknik denetim

Denetim tarihi: 2026-12-26  
İncelenen depo: `zekeriyakrbyk-hash/Depo2`  
Ana dal: `main`

## README'de tanımlanan oyun

- Unity 6 / C# tek oyun çalışma zamanı.
- Beş şeritli, virajlı ve eğimli; bölüm temasına göre genişliği değişen koşu yolu.
- Beş çevre teması: neon şehir, bambu ormanı, kıyı, dağ geçidi ve gece metropolü.
- Sağ/sol, zıplama ve kayma dokunmatik kontrolleri.
- Engeller, bariyerler, kristaller ve geçici güçlendirmeler.
- Bölüm hedefleri, skor, can, kozmetik mağazası, müzik/radyo, günlük görevler ve isteğe bağlı bildirimler.

## Depoda doğrulanan durum

- Unity sürüm dosyası `ProjectSettings/ProjectVersion.txt`: `6000.7.1f1`.
- Android paket kimliği: `com.neonsprint.threed`.
- Kimlik betiğindeki sürüm: versionCode `43`, versionName `1.1.3`.
- Minimum Android API: 26; ARMv7 ve ARM64 etkinleştiriliyor.
- `Packages/manifest.json` içinde Google Mobile Ads 11.8.0 ve Mobile Notifications 2.4.0 tanımlı.
- Ana sahne `Assets/Scenes/Main.unity` ve `ProjectSettings/ProjectSettings.asset` mevcut Git ağacında yok.
- Sahne oluşturucu temel kamera, koşucu ve yönetici bileşenlerini kodla oluşturuyor.
- Çevre, yol, engel ve karakter görselleri ağırlıklı olarak çalışma anında Unity primitive geometrileriyle üretiliyor. Depoda hazır model/prefab/texture kütüphanesi bulunmuyor.
- Radyo, konumla Radio Browser API araması yapıyor; gerçek yayınların kullanılabilirliği ağ ve istasyon sunucularına bağlı.
- AdMob bağdaştırıcısı test reklam birimlerini kullanıyor. Satın alma sağlayıcısı bağlı değil; gerçek mağaza satın alımları hazır kabul edilmemeli.
- Bildirim sistemi günlük en fazla dört bildirimle sınırlandırılmış; varsayılan sayı üç.

## Bu denetim sırasında yapılan güvenli düzenlemeler

1. Menü arayüzü Android güvenli ekran alanına göre ölçeklenecek şekilde güncellendi.
2. Oyuna başlama düğmesi alt gezinme/gesture alanının üstünde kalacak şekilde düzeltildi.
3. README Unity sürümü gerçek `ProjectVersion.txt` değeri olan `6000.7.1f1` ile eşitlendi.
4. Derleme rehberi eski versionCode 38 bilgisinden arındırıldı; mevcut kimlik betiğindeki 43/1.1.3 değeri ve Play Console ile doğrulama gereği yazıldı.

## Devam eden engeller ve güvenlik notları

- Unity Editor bu ortamda çalıştırılmadı. C# derlemesi, sahne üretimi, Android AAB, gerçek cihaz ve performans testi yapılmış değildir.
- Eksik `ProjectSettings.asset` dosyası Unity Editor tarafından kendi serileştirme sistemiyle oluşturulmalıdır; tahmini YAML eklenmemelidir.
- Gerçek karakter/bina/çevre modelleri ve animasyon klipleri olmadan yüksek kaliteli son görsel tasarım tamamlanmış sayılamaz.
- Depo herkese açık ve `android/app/NeonRun.jks` dosyası Git ağacında yer alıyor. Bu dosya özel yükleme anahtarı materyalidir; parolalarla birlikte paylaşılmamalıdır. Dosyaya bu düzenlemelerde dokunulmadı. Açığa çıkmış olabileceği için Play Console'daki yükleme anahtarı sıfırlama süreci değerlendirilmelidir. Play App Signing anahtarı ile yükleme anahtarı farklıdır.
- Paket kimliği, mevcut sürüm değerleri ve imza köprüsü bu düzenlemelerde değiştirilmedi.

## Tasarımın sonraki doğrulama sırası

1. Unity 6000.7.1f1 ile açıp Console derleme hatalarını temizle.
2. Unity'nin ProjectSettings dosyasını oluşturmasını sağla ve Android Player Settings'i denetle.
3. Main sahnesini üret, Build Settings'e ekle ve Runtime Diagnostics raporunu al.
4. Önce gerçek Redmi cihazında ekran oranı, çentik/güvenli alan, dokunmatik yön, FPS ve ısınma testleri yap.
5. Sonra çarpışma adaleti, engel tepki aralığı, mağaza, radyo, reklam ve bildirim entegrasyonlarını ayrı ayrı test et.
6. Ancak bu kontrollerden sonra imzalı AAB oluştur.
