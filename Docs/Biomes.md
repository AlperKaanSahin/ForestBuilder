# Biome ve kaynaklar

Güncel üretim havuzu, `Assets/ScriptableObjects/DefaultRegionGenerationSettings.asset` sırasıyla. Bit numaraları seed uyumluluğu için sabit. Kaynaklar ilgili biome’un cluster havuzunu gösterir. Her hex’te hepsinin çıkacağı garanti edilmez.

| Bit | Biome | Kaynaklar | Başlangıç |
|---:|---|---|---|
| 0 | Forest | Odun, taş | Açık |
| 1 | Rocky | Taş, bakır, demir | Açık |
| 2 | Desert | Taş, bakır, altın | Kilitli |
| 3 | Crystal Caverns | Taş, demir, kristal | Kilitli |
| 4 | Farm | Buğday, balkabağı | Açık |
| 5 | Creek | Balık, kil | Açık |
| 6 | Autumn Grove | Yabani mantar, kestane | Kilitli |
| 7 | Snowfield | Buz taşı, kozalak | Kilitli |
| 8 | Volcanic Fields | Obsidyen, sülfür | Kilitli |
| 9 | Coast | İnci, hindistan cevizi | Kilitli |
| 10 | Swamp | Saz, turba | Kilitli |
| 11 | Bamboo Forest | Bambu, bambu filizi | Kilitli |
| 12 | Tropical Jungle | Muz, kauçuk | Kilitli |
| 13 | Orchard | Elma, bal peteği | Kilitli |
| 14 | Salt Flats | Tuz, alçı taşı | Kilitli |
| 15 | Mushroom Forest | Dev mantar, parlayan spor | Kilitli |
| 16 | Coral Lagoon | Deniz yıldızı, deniz yosunu | Kilitli |
| 17 | Canyon | Gümüş, turkuaz | Kilitli |
| 18 | Blossom Garden | Kiraz, çiçek | Kilitli |
| 19 | Ancient Ruins | Antik mermer, yeşim | Kilitli |

## Görsel kararlar

- Dekorları hasat kaynaklarından ayırt edilebilir tut. Rocky’de gömülü kaya sırtları, volkanik alanda bazalt, Ancient Ruins’te sarmaşıklı kemer ve duvarlar var.
- Canyon için katmanlı kızıl kumtaşı yalnızca denendi. Oyuna uygulanmadı.
- Sırtta odun ve küçük kaynaklar ayrı derinlikte, kristaller üçlü sırada, buğday ve balık kalça yanında taşınır. Satışta türler ayrı yığılır.
- Kehribar, kaktüs lifi, kumtaşı ve mercan önceki içerik fikirleriydi. Yeni içerik şimdilik ertelendi. Diğer öneriler [Ideas](Ideas.md) içinde.
