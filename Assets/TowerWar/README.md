# Tower War – Kurulum ve Yapı

## 1. Hızlı kurulum (önerilen)

1. Unity Hub > New project > **Universal 2D** (2022.3'te adı *2D (URP)*). Unity **2022.3 LTS** veya **Unity 6** hedeflendi.
2. `TowerWar.unitypackage` dosyasını Project penceresine sürükle > **Import**. (Zip kullanıyorsan `Assets/TowerWar` klasörünü projenin `Assets` klasörüne kopyala.)
3. Üst menü: **Tower War > Projeyi Kur**. TMP kaynakları eksikse kendisi içe aktarır ve devam eder.
4. Açılan `Assets/TowerWar/Scenes/Game.unity` sahnesinde **Play**. Game penceresini 16:9 yap.

Menü tekrar çalıştırılabilir: `Levels/*.asset`, `TowerVisuals.asset`, materyal ve animasyonlara dokunmaz; **prefab'ları ve sahneyi baştan üretir** (oralarda elle değişiklik yaptıysan kaybolur). Değiştirdiğin bir bölümü ilk haline döndürmek için ilgili `.asset` dosyasını silip menüyü yeniden çalıştır.

Eski Input Manager da yeni Input System da desteklenir. Active Input Handling ayarını sonradan değiştirirsen menüyü bir kez daha çalıştır (EventSystem modülü değişir).

### Android APK

1. Unity Hub > Installs > dişli simgesi > **Add modules**: *Android Build Support*, *OpenJDK*, *Android SDK & NDK Tools*.
2. **Tower War > Projeyi Kur** çalıştırılmış olmalı.
3. **Tower War > Android APK Olustur**. Çıktı: proje klasöründe `Builds/TowerWar.apk`. İlk derleme uzun sürer.

APK ARM64'tür ve debug anahtarıyla imzalanır: telefona kurulur, Google Play'e yüklenmez. Uygulama kimliği `Editor/AndroidBuild.cs` içindeki `ApplicationId`.

### GitHub Actions ile APK

`.github/workflows/android.yml` (GameCI) boş projeden sahneyi kurup APK'yı derler. Repo > Settings > Secrets and variables > Actions altında üç secret ister: `UNITY_LICENSE` (`C:\ProgramData\Unity\Unity_lic.ulf` dosyasının tüm içeriği), `UNITY_EMAIL`, `UNITY_PASSWORD`. APK, Actions > ilgili çalışma > Artifacts > `TowerWar-apk` altında çıkar.

## 2. Scriptler

| Script | Görev |
|---|---|
| `GameManager` | Akış, kazanma/kaybetme, ilerleme kaydı |
| `LevelManager` | `LevelData`'yı sahneye kurar, kuleleri tutar, sonucu bildirir |
| `LevelData` | Bölüm verisi (ScriptableObject) |
| `Tower` | Takım, seviye, üretim, kule görünümü |
| `ConnectionLine` | Tek hattın çizimi |
| `ConnectionManager` | Hat açma/kesme/ters çevirme ve kapasite kuralları (oyuncu ve AI ortak) |
| `Unit` / `UnitPool` | Asker / pooling, hareket, çarpışma, varış |
| `InputController` / `PointerInput` | Sürükle-bırak, kesme, sağ tık / fare-dokunmatik okuma |
| `EnemyAI` | Düşman kararları |
| `UIManager` / `CameraFitter` | Üst bar ve paneller / ekran oranı uyumu |
| `GameRules` | Seviye, kademe, kapasite ve hız formüllerinin tek kaynağı |
| `TowerVisualSet` | Takım renkleri ve 3 aşamalı sprite setleri (ScriptableObject) |
| `Editor/TowerWarBuilder`, `Editor/LevelCatalog` | Otomatik kurulum ve 8 bölümün ilk tanımı |

## 3. Kuralların yorumlandığı yerler

- **Ele geçirme:** Kule 0'a inince hâlâ sahibinindir; sonraki darbede ("0'ın altı") el değiştirir ve 1'den başlar.
- **Birim göndermek seviye düşürmez**; kuleler kendiliğinden büyümez, yalnızca dost birimle büyür.
- **Üretim hızı:** dalga aralığı 1. seviyede 1,20 sn, 60. seviyede 0,65 sn; dalga başına 1/2/3 asker, her hat için ayrı.
- **Hat kopunca** yoldaki askerler yürümeye devam eder. Kule el değiştirince yalnızca onun *giden* hatları silinir.
- **Ters çevirme** de bir slot ister: yeni kaynağın slotu doluysa hat dönmez, önizleme kırmızı olur.
- **Yol çarpışması** mesafe kontrolüyle yapılır; Rigidbody/Collider gerekmez, düşük FPS'te askerler birbirinin içinden geçmez.
- **Kazanma:** kırmızı kule kalmayınca (gri kule kalabilir).

## 4. Ayar yerleri

- Üretim hızı, kademe sınırları: `GameRules.cs`
- Asker hızı, çarpışma mesafesi: sahnede `World/Units` (UnitPool)
- Bölüm yerleşimi ve AI zorluğu: `Levels/Level_XX.asset`. `aiThinkInterval` düşük = hızlı, `aiActionsPerThink` yüksek = çok hamle, `aiRandomness` yüksek = çok hata
- Yeni bölüm: Create > Tower War > Level Data, sonra `Systems/LevelManager > Levels` listesine ekle
- Kule yerleşim alanı: x -8…8, y -4.6…2.2 (üstte etiket ve bar payı var)

## 5. Elle kurulum (menüyü kullanmadan)

### Sprite import ayarları (Sprite, Single, Mesh Type: Full Rect)
| Dosya | Pixels Per Unit | Pivot |
|---|---|---|
| `Towers/*` | 300 | Custom (0.5, 0.087) |
| `Units/*_Walk` | 250; Multiple, 8 sütun × 1 satır (192×192) | Custom (0.4375, 0.073) |
| `Backgrounds/*` | 102.4 | Center |
| `UI/FlowArrow` | 100, **Wrap: Repeat** | Center |
| `UI/SlotFull`, `SlotEmpty` | 300 | Center |
| `UI/SelectRing` / `LevelBadge` | 140 / 190 | Center |
| `UI/Panel` | 100, Border 40-40-40-40 | Center |

### Materyaller
- `SpriteUnlit`: shader `Universal Render Pipeline/2D/Sprite-Unlit-Default`
- `FlowLine`: shader `TowerWar/FlowLine`, doku `FlowArrow`

### Prefab'lar
- **Unit_Blue / Unit_Red:** `SpriteRenderer` + `Animator` (tek state, döngülü 8 karelik yürüyüş, 14 fps) + `Unit`
- **ConnectionLine:** `LineRenderer` (FlowLine materyali, genişlik 0.34, Texture Mode **Stretch**, World Space) + `ConnectionLine`
- **Tower:** kökte `Tower`; çocuklar:
  - `SelectionRing` (SpriteRenderer, kapalı, order 50)
  - `Body` (SpriteRenderer)
  - `Label` > `Badge` (SpriteRenderer, order 5000) + `LevelText` (TextMeshPro 3D, 1.2×0.4, font 2.8, kalın, ortalı, order 5001)
  - `Slot_1..3` (SpriteRenderer, y = -0.3, order 5000)

### Sahne
```
World
 ├ Background      SpriteRenderer, order -100
 ├ Towers          boş (LevelManager.towerRoot)
 ├ Connections     ConnectionManager  (linePrefab, visuals)
 └ Units           UnitPool           (bluePrefab, redPrefab)
Main Camera        Orthographic, size 5.625, CameraFitter (background)
Systems
 ├ LevelManager    8 LevelData, towerPrefab, towerRoot, background, connections, unitPool
 ├ EnemyAI         levelManager, connections
 ├ InputController worldCamera, levelManager, connections, previewLine, cutTrail
 │  ├ PreviewLine  LineRenderer (FlowLine, 0.34, kapalı)
 │  └ CutTrail     LineRenderer (SpriteUnlit, 0.09, kapalı)
 └ GameManager     levelManager, enemyAI, input, ui
Canvas             Screen Space Overlay, UIManager
 │                 Canvas Scaler: Scale With Screen Size, 1920×1080, Match 0.5
 ├ SafeArea > TopBar > LevelText, HintText, RestartButton
 ├ WinPanel        "Bölüm Tamamlandı" + "Sonraki Level" (kapalı)
 └ LosePanel       "Bölüm Başarısız" + "Tekrar Dene" (kapalı)
EventSystem        Input ayarına uygun UI Input Module
```
Build Settings'e `Game.unity` eklenir; Player > Orientation yalnızca Landscape.
