# Uygulanan oyun kuralları

Oyuncu kaynak hasat eder, sırtında taşır, başlangıç hex’indeki Sell Zone’da satar. Coin ile karakterini geliştirir veya komşu hex satın alır. Satış yığınlarının ve coin animasyonlarının tatmin edici kalması önemli. Karakter animasyonları şimdilik kodla çalışıyor.

- Normal genişlemede üç kart sunulur. Aynı biome başka hex’lerde tekrar çıkabilir. Genişleme yalnızca komşu boş koordinatlara yapılır.
- Biome Collection kalıcıdır. Forest, Rocky, Farm ve Creek başlangıçta açık. Tamamlanan run 100 Hex Shards verir. Sonraki 16 biome dörderli fiyat aralıklarında 100, 200, 300, 400 shard tutar. Seçim sırası oyuncuya ait.
- Run içi kaynak satın alma kaldırıldı. Oluşan kaynaklar doğrudan hasat edilir. Balık köprüden tutulur. Özel menzil ve konum kuralları geçerli.
- Başlangıç dahil 10 bölge ve elde en az 500 coin birlikte sağlanınca otomatik bitiş. Skor geçen süre, düşük daha iyi. Sonuç ekranında seed, kopyalama, kişisel rekor ve aynı seed ile tekrar oynama var. Yeni kuralların rekor anahtarı sürüm 4. Eski rekorlar ayrı kalır.
- Ayrı Tier ilerlemesi, işçiler, otomasyon, fabrika ve crafting kapsam dışında. Teknik tier alanları yeni bir ilerleme sistemi anlamına gelmez.

## Seed ve kayıt sözleşmesi

`v12:12345:00033` üretim sürümü, seed ve biome havuzu maskesini taşır. Yalın sayılar eski v9 davranışına gider. Aynı tam kod ve seçim geçmişinde kartlar, seçilmeyen yollar, reroll sıraları, kaynak konumları ve miktarları tekrarlanabilmeli. Bütün yolları önceden üretme. Dekor rastgeleliği kaynak üretimini etkilememeli.

`DefaultRegionGenerationSettings.asset` içindeki biome sırası maskenin bit sırasıdır. Mevcut sırayı değiştirme. Profilde yeni biome açmak mevcut run’ın havuzunu değiştirmemeli. Üretim değişirse eski seed ve Continue davranışını ayrıca test et.

## Kod haritası

- `Assets/Scenes/MainMenu.unity` ve `SampleScene.unity` ana sahneler.
- `Assets/Scripts/World/RegionGeneration` içinde RunSeed, RegionCandidateGenerator, RegionFactory. Satın alma ve geri yükleme için World/Expansion/ExpansionSystem.
- GameSystems altında PlayerProfile, RunSaveStore, RunSaveSession ve GameCompletionSystem. Continue oyuncu, süre, coin, yük, yükseltmeler, hex’ler, reroll, hasat ve yerdeki parçaları kapsar. Eski kayıtlardaki unlocks alanı yok sayılır.
- Player altında ResourceHarvester ve CarryStackVisual. Economy altında SellZone ve ResourceValueCalculator. UI altında RunInterface ve RegionSelectionUI.
