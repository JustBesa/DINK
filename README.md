# DINK

DINK, bir hurda sahasında küçük bir aracı sürdüğün 3D bir Unity oyunudur. Mıknatısla hurda topla, yükünü satış platformuna taşı ve süre dolmadan vardiyanın satış kotasını doldur. Üçüncü vardiyayı tamamlayınca oyunu kazanırsın.

Her vardiyada avlu, konteyner geçidi ve yükleme alanı gibi odalar farklı biçimde bağlanır. Hurdacı robot sahadaki parçaları toplar. Denetçi seni yakalarsa süreden 5 saniye düşer. Beceri dolaplarındaki Yük Sabitleyici, taşıdığın hurdaların salınımını geçici olarak azaltır.

İlk iki vardiyadan sonra **Garaj** ekranında vardiya kredileriyle fren ve mıknatısı geliştirebilirsin. Ana menüdeki **Atölye** ise satışlardan biriken kalıcı coinlerle hız, zıplama ve sessiz sürüş geliştirmeleri sunar.

## Unity’de açma

1. Unity Hub üzerinden **Unity 6.3 LTS (6000.3.21f1)** editörünü kur.
2. Depoyu klonla veya GitHub’da **Code → Download ZIP** ile indir ve ZIP dosyasını çıkar.

   ```sh
   git clone https://github.com/JustBesa/DINK.git
   ```

3. Unity Hub’da **Add → Add project from disk** seçeneğiyle içinde `Assets`, `Packages` ve `ProjectSettings` klasörleri bulunan `DINK` klasörünü aç.
4. Unity’de `Assets/Scenes/MainMenu.unity` sahnesini aç, **Play** düğmesine bas ve oyun içinden **Oyuna Başla**’yı seç.

Windows’ta editörü DirectX 11 ile açmak için Unity’ye `-force-d3d11` başlatma argümanını verebilirsin.

## Kontroller

| Tuş | İşlev |
| --- | --- |
| **W / S** | İleri / geri sür |
| **A / D** | Direksiyonu sola / sağa çevir |
| **Space** | Zıpla |
| **E** | Mıknatısla en yakındaki alınabilir hurdayı çek |
| **Q** | Son bağlanan hurdayı bırak |
| **F** | Yakındaki dolaptan Yük Sabitleyici al |
| **Shift** | Yük taşırken ve şarjın varken Yük Sabitleyiciyi etkinleştir |
| **Sağ fare tuşu + fare hareketi** | Kamerayı çevir. Tuşu bırakınca kamera ortalanır. |
| **Esc** | Duraklat / devam et |
| **1 / 2** | Vardiya arası garajda fren / mıknatıs satın al |
| **N** | Garajdan sonraki vardiyaya geç |

Satmak için yük taşırken satış platformuna sür. Araç platforma girdiğinde satış otomatik gerçekleşir.
