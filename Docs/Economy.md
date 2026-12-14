# Ekonomi ve karşılaştırma

`SampleScene.unity` içinde genişleme 30 coin ile başlar, her satın alımda 22 artar. Dokuz genişleme 1.062 coin. Kazanmak için elde ayrıca 500 gerekir. Kaynak fiyatı, can, drop ve taşıma ayarları ilgili ResourceDefinition asset’lerinde. Mermer tek parça düşer ve 5 kapasite kullanır.

| Upgrade | İlk fiyat | Seviye başına artış |
|---|---:|---:|
| Carry Capacity | 15 | 12 |
| Movement Speed | 20 | 18 |
| Harvest Power | 26 | 20 |
| Pickup Range | 20 | 15 |
| Sale Speed | 25 | 20 |
| Sale Value | 38 | 25 |

## Kaynak kilitleri kaldırılmadan önce ve sonra

İki tam seed kodu `v12:12345:00033` ve `v12:74291:00033`. Aynı stratejilerle altışar başarılı Unity Play Mode simülasyonu. Süreler simüle edilen oyun zamanı, gerçek kullanıcı veya Windows FPS ölçümü değil.

| Seed | Strateji | Eski bitiş | Yeni bitiş | Yeni 6. hex |
|---|---|---:|---:|---:|
| 12345 | Dengeli | 15:48 | 14:05 | 06:49 |
| 12345 | Genişleme | 20:52 | 18:39 | 05:31 |
| 12345 | Upgrade | 17:40 | 15:58 | 11:13 |
| 74291 | Dengeli | 11:54 | 10:30 | 04:02 |
| 74291 | Genişleme | 16:36 | 14:52 | 04:15 |
| 74291 | Upgrade | 12:38 | 11:04 | 06:24 |

Ortalama 15:55’ten 14:11’e indi. Yeni 6. hex ortalaması 06:22. İki seed genelleme için yetersiz. Bot Rocky ve Forest tercih ediyor, dolu çantayla dönüyor, satışın bitmesini bekliyor. Dengeli rota altı, upgrade rotası on iki yükseltme hedefliyor. Genişleme rotası karakter yükseltmesi almıyor. Kilitlerin kalkması rotayı da değiştirebilir.

Rocky erken geldiğinde gelir sıçrayabiliyor. Bazı satışlar art arda iki genişlemeye yetiyor. Sonraki testte çanta değeri / sonraki hex fiyatı, ilk satış, altıncı hex, geri dönüş ve satış süresi, softlock ve bitiş anındaki yükü izle. Hız ve hasat hissini koru.

Önceki bot yalnızca yerel `Library/SecondaryProject/Assets/Editor/RunBot.cs` altında. Git’e dahil değil, Library temizlenince kaybolabilir. Ölçüm için 0,05 saniyelik simülasyon adımı ve oyun zamanı kullanıldı. Hızlandırılmış run’ın kişisel rekor süresini ölçüm olarak kullanma.
