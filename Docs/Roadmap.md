# Öncelikler

## Sıradaki karar

Contract sisteminin kapsamını kullanıcıyla netleştir. Oyuncu ilk run’ı uzun buldu ve bitiş ekranının aniden gelmesinden rahatsız oldu. Amaç başlangıçta hedefleri göstermek ve oyuncunun son hex’i kullanabilmesini sağlamak.

Öneri taslağı

1. New Game sonrasında üç seçenek sun. Explorer, Merchant ve Gatherer ilk adaylar. Kısa koşular için 4–6 hex ve 6–10 dakika denenebilir. Kesin hedef ve ödüller kararlaştırılmadı.
2. HUD’da canlı hedefler göster. Merchant için toplam satış gelirini izle, upgrade harcaması ilerlemeyi düşürmesin. Hedefleri açık havuz ve gerçekten erişilebilir kaynaklarla sınırla.
3. Hedefler tamamlanınca Sell Zone’da manuel teslimat öner. Aynı seed, Continue, rekor ayrımı ve tek seferlik ödülü tasarıma dahil et.
4. Sonra ekonomiyi en az 20 seed ile başlangıç ve tam havuzda karşılaştır. Contract öncesi fiyatları topluca değiştirme.

## Ardından

- Creek boş hissediliyor. Su bitkileri, balık hareketleri, kıyı dağılımı ve yeterli etkileşimi değerlendir. Köprü geçişi ve su sınırını koru.
- Softlock durumunda başlangıç odununu yenileme deneyimi, biome sınırları, kamerayı örten dekorlar ve sırt yığınlarını tekrar gözden geçir.
- Tutorial, ses, müzik, titreşim, ayarlar ve mobil Safe Area. Gerçek cihazda kare süresi, bellek, ısınma, uygulama kesintisi ve kayıt kurtarma.
- Yayın öncesi isim, ikon, mağaza görselleri, gizlilik, içerik kökeni, release build ve cihaz testleri. Kullanıcı iPhone 13 kullanıyor, son bilgide Mac erişimi yok.

## Test notları

- `Assets/Editor` altında LocalSaveCheck, SeedReplayCheck, RunCompletionCheck ve PlayerProfileCheck var. Değişiklikle ilgili kontrolleri çalıştır.
- F1 yalnızca geliştirme için. BIOMES ALL tüm seçenekleri sayfalar, NORMAL gerçek seçim havuzunu kullanır. HARVEST hasat noktası, PIECES hazır parça üretir. Ekonomi testinde hileleri kapat.
- Önceki testlerde Unity Editor SearchDatabase başlangıç hatası ve bir Windows açılışında Graphics Ring Buffer uyarısı görüldü. Oynanışa etkisi doğrulanmadı.
