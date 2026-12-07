# Roadmap Transformasi *AlchemyForest3D*: Dari Vertical Slice Menjadi Game Komersial Utuh

> **Tujuan Dokumen:** Blueprint terstruktur untuk meningkatkan kualitas gameplay, rasa bermain (*game feel*), arsitektur dunia, narasi reaktif, audio, visual URP, dan kesiapan rilis pada **proyek versi Blender** (`AlchemyForest3D` original).  
> **Lingkup Audit:** Seluruh diagnosis kondisi saat ini diaudit langsung dari struktur skrip, shader, dan tangkapan layar verifikasi visual di workspace `D:\projectKomgraf`, lalu dibandingkan dengan benchmark lintas-genre dari game indie dan AAA yang terbukti sukses secara desain maupun komersial.

---

## Ringkasan Eksekutif

*AlchemyForest3D* sudah memiliki fondasi yang jauh melampaui prototipe mahasiswa rata-rata: mesin alkimia HPAE (8 esensi, 6 *delivery form*, 6 *process station*, relasi fase harmonik), sistem kontroler 3D lengkap dengan *coyote time* & *input buffer*, kamera *orbit* ber-*SphereCast*, siklus siang-malam, antarmuka Grimoire bergaya perkamen-zamrud, serta alur 4 *chapter* + *freeplay*.

Namun, secara pengalaman bermain (*player experience*), game ini masih terasa seperti **vertical slice / prototipe** karena lima jurang pemisah utama terhadap game jadi lintas-genre:
1. **Dunia masih pasif & reaktif rendah:** Belum ada *Chemistry Engine* lintas-elemen di lingkungan (*Breath of the Wild*), minim vertikalitas & *sightlines* (*A Short Hike*), belum ada cuaca dinamis (*Stardew Valley* / *Animal Crossing*), dan hanya ada 1 NPC pedagang statis.
2. **Alkimia belum punya loop sosial & persiapan berburu:** Ramuan belum menjadi kunci wajib menghadapi ancaman ekologi biom (*Monster Hunter* / *The Witcher 3* / *Subnautica*), belum ada counter toko dengan pelanggan & negosiasi (*Potionomics* / *Moonlighter* / *Dave the Diver*), dan ke-6 stasiun alkimia masih memakai satu bar *timing* yang sama (*Potion Craft*).
3. **Pertarungan belum memiliki kedalaman ritmis & klimaks:** 4 spesies musuh (*SporeSlime*, *ShadowWolf*, *StoneGolem*, *MireBeetle*) berbagi pola serangan *telegraphed lunge* tanpa *parry/deflect*, tanpa *breakable weak points* (*Kena* / *Tunic* / *Monster Hunter*), dan tanpa *multi-phase Biome Boss*.
4. **Presentasi visual & audio masih terasa "developer build":** HUD selalu penuh teks kontrol permanen (terutama kotak tombol di kanan atas & *pill* tengah atas pada layar luar ruangan), audio 100% sintesis prosedural (`AudioClip.Create`), pencahayaan malam memiliki *spotlight* teras yang terlalu keras terhadap sekeliling yang gelap, dan belum ada *skybox* berawan dinamis / *god rays* / *height fog* berlapis.
5. **Kesiapan rilis (*Release Readiness*) masih minimal:** Nol dukungan *gamepad*/rebind, menu pengaturan baru mencakup 4 opsi dasar, hanya tersedia 1 slot *save*, dan belum ada *onboarding* organik 5 menit pertama (*FTUE*).

---

## Bagian 1 — Diagnosis Kondisi *AlchemyForest3D* Saat Ini

### 1.1 Kekuatan Fondasi yang Sudah Solid (Pertahankan!)
Berdasarkan audit skrip di `Assets/Scripts/` dan `Assets/Shaders/`:
- **Core Alkimia Mendalam (HPAE):** `AlchemyEnums.cs`, `EssenceSpectrum.cs`, `HarmonicBrewResolver.cs`, dan `AlchemicalOperators.cs` sudah memodelkan 8 `EssenceType` (*Ignis, Cryo, Terra, Vitalis, Aether, Venom, Feral, Flux*), 6 `DeliveryForm` (*Drink, ThrowSplash, GasCloud, StickyPool, ClusterBomb, ToolCoat*), 6 `ProcessStationType` (*Ablution, Trituration, Calcination, Maceration, Distillation, Crystallization*), 3 `HeatLevel`, 3 `StirMode`, dan `PhaseRelation` (*InPhase, QuarterPhase, AntiPhase*).
- **Fondasi Kontroler & *Game Feel* Dasar Sudah Ada:**
  - `PlayerAlchemistController.cs` sudah mengimplementasikan `CoyoteTime`, `JumpBufferTime`, `DashBufferTime`, `DashStrikeWindow`, pratinjau lintasan lempar Bezier (`ComputeBezierControlPoints`, `RenderBezierPreview`), dan indikator cincin AOE (`AimAoeTargetRing`).
  - `AlchemistWeaponController.cs` sudah memiliki *lock-on* (`ToggleLockOn`), pelapisan elemen bilah (`UpdateCoatedBladeParticles`), pembatalan ayunan ke *dash* (`CancelSwingForDash`), *slash arc VFX*, serta pemanggilan *hitstop* (`GameFeelManager.TriggerHitStop`) dan *camera shake* (`ThirdPersonOrbitCamera.AddShake`).
  - `ThirdPersonOrbitCamera.cs` sudah memakai `SphereCastNonAlloc` untuk kolisi dinding, perubahan `fieldOfView`, mode *cutscene*, dan *title orbit*.
  - `EnemyCreatureAI.cs` sudah memiliki *state machine* (`Patrol`, `Chase`, `AttackWindup`, `Attack`, `AttackRecovery`, `Frozen`, `Polymorphed`, `Dissolving`) lengkap dengan cincin *telegraph* (`BuildTelegraphRing`), efek beku *Cryo*, ubah jadi katak (*PolymorphFrog*), dan shader `EnemyDissolve.shader`.
- **UI & Struktur Progresi Awal Sudah Kohesif:** Identitas visual perkamen + zamrud konsisten di seluruh panel (`AlchemyHudPresenter.cs`, `GrimoireAndMerchantUi.cs`, `WorkstationAndCauldronUi.cs`), Grimoire mendukung muat resep 1-klik & *Field Guide*, `AlchemyQuestController.cs` menyediakan 4 *chapter* bertahap plus *Master Alchemist Freeplay*, dan `AlchemySaveSystem.cs` otomatis menyimpan di titik penting.

### 1.2 Sembilan Gap Kritis yang Membuatnya Masih Terasa Prototipe (Terverifikasi)

| # | Area | Kondisi Saat Ini (Hasil Audit Kode & Visual) | Dampak ke Pemain |
|---|---|---|---|
| **1** | **HUD & Informasi Kontekstual** | `AlchemyHudPresenter.cs` menampilkan kotak keybind hitam permanen di kanan atas, *pill* kontrol tengah atas, serta kartu deskripsi item kiri bawah secara terus-menerus di layar eksplorasi (terlihat pada `verify_cottage_exterior.png` dan `verify_night_forest.png`). | Terlihat seperti *debug overlay* / layar prototipe, mengurangi imersi pemandangan hutan. |
| **2** | **Audio & Soundscape** | `AlchemyAudioManager.cs` memakai 7 panggilan `AudioClip.Create` (100% sintesis prosedural), `Resources.Load = 0`, dan hanya 1 stem dinamis tambahan (`_combatSource`). | Suara langkah kaki, denting kaca, angin hutan, gemericik sungai, dan reaksi kuali belum terdengar organik/taktil. |
| **3** | **Input, Gamepad & Rebinding** | 0 file skrip mereferensikan `Gamepad` atau `InputAction` (.inputactions); seluruh input masih *polling* langsung `Keyboard.current` / `Mouse.current`. | Tidak bisa dimainkan dengan *controller* / Steam Deck; tombol tidak bisa diatur ulang. |
| **4** | **Topografi, Cuaca & Pencahayaan** | Bukti visual (`verify_slime_mire.png`, `verify_merchant_shop.png`) memperlihatkan lereng bukit halus yang polos minim vertikalitas, reruntuhan, atau *ground clutter*; `DayNightCycleController.cs` belum memiliki sistem cuaca (*rain/storm/fog event*); pencahayaan malam (`verify_night_forest.png`) menumpuk *spotlight* oranye keras di pintu teras sementara interior/jendela pondok kurang memancarkan kehangatan keluar. | Dunia terasa seperti arena kotak pasir kecil alih-alih lembah hutan yang hidup & misterius. |
| **5** | **Interaksi Elemen di Dunia** | `AlchemicalGroundZone.cs` hanya menerapkan efek area lokal (mis. kolam *Venom* atau *Water*) tanpa reaksi berantai antar-elemen maupun modifikasi lingkungan/eksplorasi. | Pemain jarang terdorong bereksperimen melempar ramuan ke objek dunia di luar sekadar HP bar musuh. |
| **6** | **Komba, AI & Ancaman Biom** | `EnemyCreatureAI.cs` mencakup 5 spesies (`SporeSlime`, `ShadowWolf`, `StoneGolem`, `PassiveFrog`, `MireBeetle`) tanpa *weak point* spasial, tanpa mekanik *parry / flask-deflect*, tanpa *multi-phase Biome Boss*, dan tanpa bahaya lingkungan biom yang memaksa persiapan ramuan. | Pertarungan di semua biom terasa berulang; ramuan defensif/situasional menjadi opsional. |
| **7** | **Ekosistem Sosial & Dual Loop** | `MerchantInteractable.cs` adalah 1 NPC pedagang statis dengan 10 item toko di `AlchemyForestSceneBuilder.cs`; tidak ada penduduk desa, jadwal harian, pelanggan berjalan ke konter apotek, maupun kebun herba aktif di pondok. | Dunia terasa sepi setelah misi selesai; uang & ramuan berlebih kurang punya tempat penyaluran jangka panjang. |
| **8** | **Diferensiasi Stasiun & Kuali** | `WorkstationAndCauldronUi.cs` mengandalkan satu mekanik tahan-dan-lepas (`BeginRitualHold` -> `OnRitualHoldRelease`) untuk seluruh 6 stasiun proses. | Memproses lusinan bahan terasa mekanis/repetitif dibanding sensasi fisik alkimia. |
| **9** | **Settings, Save & FTUE** | `GameShellUi.cs` hanya memiliki kontrol Music, SFX, Mouse Sensitivity, dan Invert Look Y; `AlchemySaveSystem.cs` memakai 1 berkas tunggal `alchemy_forest_save.json`; layar kemenangan (*victory*) statis; belum ada *onboarding* organik tanpa tembok teks. | Belum memenuhi ekspektasi dasar game rilis PC/Steam saat ini. |

---

## Bagian 2 — Riset & Matriks Benchmark Lintas-Genre

Agar peningkatan tidak terjebak di dalam kotak "game alkimia biasa", riset ini membandingkan *AlchemyForest3D* terhadap tolok ukur lintas 5 keluarga genre yang telah terbukti di GDC postmortem, studi desain, dan penerimaan pemain.

| Pilar Desain | Benchmark Utama (Lintas-Genre) | Prinsip Emas yang Terbukti Berhasil | Posisi *AlchemyForest3D* Saat Ini | Target Evolusi di Versi Blender |
|---|---|---|---|---|
| **1. Eksplorasi & Navigasi Organik** | *Breath of the Wild*, *A Short Hike*, *Outer Wilds*, *Ghost of Tsushima* | **Triangle Rule & Sightlines:** bukit/reruntuhan memancing rasa ingin tahu lalu membuka kejutan di baliknya. **Curiosity Loop:** pengetahuan membuka cara baru memahami dunia. **Diegetic Wayfinding:** angin/partikel/cahaya memandu mata tanpa ketergantungan HUD. | Ada kompas HUD dan penanda lokasi; terrain masih cenderung datar & terbuka sekali pandang. | Topografi bertingkat dengan *vista point*, reruntuhan sebagai *landmark*, serta *Guiding Wisp / Essence Breeze* ke arah resep atau bahaya. |
| **2. Interaksi Dunia Sistemik** | *Breath of the Wild* (Chemistry Engine), *Slime Rancher* | **Multiplicative Gameplay:** aturan elemen konsisten berlaku pada pemain, musuh, tumbuhan, air, dan rintangan. AI sederhana + fisika melahirkan cerita emergen. | 8 esensi sudah kuat di dalam kuali, namun baru menjadi angka status/pool terisolasi di lapangan. | *Ignis* membakar semak duri & meledakkan awan *Venom*; *Cryo* membekukan sungai jadi jembatan; *Vitalis* menumbuhkan jamur pegas; *Slime* menyerap genangan ramuan. |
| **3. Komba & Persiapan Berburu** | *Kena: Bridge of Spirits*, *Tunic*, *Monster Hunter: World*, *The Witcher 3* | **Readable Rhythm + Preparation:** *telegraphing* tegas, *hitstop* berbobot, *parry* berisiko-imbalan tinggi, *weak points* yang bisa dihancurkan, plus riset *Bestiary* + ramuan khusus sebelum masuk zona berbahaya. | Sudah ada *telegraph ring*, *hitstop* dasar, dan *Bestiary* deskriptif; belum ada *parry*, *part break*, ekologi biom, maupun *Boss*. | Tambah *Alchemical Deflect/Parry*, *break point* fisik (tanduk/inti kristal), jejak buruan (*tracks*), efek racun/toksisitas ramuan taktis, dan 3 *Biome Boss*. |
| **4. Dual-Loop & Dunia Hidup** | *Dave the Diver*, *Cult of the Lamb*, *Hades*, *Stardew Valley*, *Animal Crossing* | **Palate Cleanser Pacing:** fase berburu/eksplorasi bertegangan tinggi bergantian dengan fase manajemen toko/kampus yang rileks; progresi manajemen mempercepat eksplorasi. **Reactive Hub:** NPC berkomentar atas kematian, kemenangan boss, cuaca, & punya rutinitas harian. | Berburu -> Meracik -> Klik jual di Merchant statis -> Tidur opsional. Tidak ada antrean pelanggan atau rutinitas penduduk. | Konter Apotek Sore/Malam dengan pelanggan berdialog; 4–5 NPC berjadwal + *priority-queue dialogue* ala *Hades* saat karakter pingsan (*rescue*) atau menaklukkan boss; kebun herba hibrida. |
| **5. Alkimia Taktil & Ekonomi** | *Potion Craft*, *Atelier Ryza*, *Potionomics*, *Moonlighter*, *Recettear* | **Micro-Tactility + Trait Morphing:** menghaluskan/mengaduk/meniup api terasa fisik; sifat bahan (*traits*) diturunkan dan memicu *Recipe Morph*; penjualan punya nilai layanan, ekspresi karakter, & negosiasi ringan. | UI klik resep/slot sudah fungsional, namun seluruh 6 stasiun berbagi 1 bar *timing* seragam. | 6 interaksi mikro cepat (2–4 detik) + tombol *Auto-Refine Mastery*; sistem *Trait Inheritance* & *Recipe Morph*; sistem *Apothecary Reputation & Light Haggling*. |
| **6. Atmosfer, Audio & Polish Rilis** | *Hollow Knight*, *Subnautica*, *Celeste* + Checklist *Steam Next Fest* | **Audio Stems & Biome Gating:** musik beradaptasi per zona/ancaman, suara foley berlapis, dan bahaya biom (*heat/miasma/darkness*) mendorong progresi alat. **Frictionless UX:** kontrol penuh gamepad, opsi aksesibilitas, dan *onboarding* 10 menit pertama tanpa tembok teks. | 100% synth audio; 1 slot save; 4 opsi menu jeda; HUD penuh teks tombol permanen. | Foley asli + multi-stem audio; menu *Graphics/Input/Accessibility* lengkap; 3 slot save + *Photo Mode*; 5 menit awal sepenuhnya "tunjukkan, jangan ceramahi". |

---

## Bagian 3 — Roadmap Upgrade Terprioritas (P0 sampai P3)

Setiap item di bawah disusun agar dapat dieksekusi langsung di proyek Unity + Blender Anda tanpa kebingungan mana tanggung jawab **Unity/C#/Shader** dan mana aset **Blender**.

---

### Tier P0 — High-Impact Quick Wins (Mengubah Kesan Pertama Secara Instan)

#### P0.1 Real Foley, Layered Soundscape & Adaptive Multi-Stem Audio
- **Masalah Saat Ini:** `AlchemyAudioManager.cs` menghasilkan semua audio via 7 fungsi matematika `AudioClip.Create` dengan `Resources.Load = 0` dan hanya memakai 1 stem sekunder (`_combatSource`). Akibatnya tekstur material (rumput, batu tambang, kaca botol, cairan mendidih) tidak terdengar meyakinkan.
- **Referensi Lintas-Genre:** *Subnautica* (stem audio per kedalaman/bahaya), *Hollow Knight* (foley renyah & *pitch variation*), *Potion Craft* (suara gerusan alu & letupan kuali sebagai inti kepuasan taktil).
- **Solusi Unity (C#/Audio):**
  - Tambahkan bank `AudioClip` berbasis aset `.wav`/`.ogg` di `AlchemyAudioManager.cs` dengan variasi acak 3–5 klip per aksi + modulasi *pitch* (+/- 6%) untuk langkah kaki berbasis material permukaan (rumput, kayu teras, batu tambang, genangan air).
  - Pisahkan musik menjadi 4 stem sinkron (`Base Pad`, `Cozy Melody / Cottage`, `Exploration Rhythm`, `Combat / Boss Percussion`) dengan *crossfade* 1.5–2.5 detik dan *audio ducking* otomatis saat berdialog atau berada di kuali.
  - Tambahkan *3D spatialized ambient emitters* (`spatialBlend = 1f`) di aliran sungai (*Misty Creek*), gelembung rawa (*Slime Mire*), api tungku pondok, dan kicau burung/jangkrik siang-malam.
- **Tugas Khusus Blender / Pipeline:** Tidak ada perubahan mesh; tambahkan *Animation Events* pada klip animasi langkah kaki (*Walk/Run/Land*), ayunan tongkat (*Swing_Impact*), dan proses stasiun di Blender/Unity agar pemicu SFX presisi di frame kontak.
- **Target File/Sistem:** `Assets/Scripts/Gameplay/AlchemyAudioManager.cs`, `PlayerAlchemistController.cs`, `AlchemistWeaponController.cs`.
- **Definition of Done:** Minimal 85% SFX berasal dari klip audio non-sintesis dengan variasi multi-klip; transisi antar biom, siang/malam, dan komba menggeser lapisan musik tanpa jeda terputus; langkah kaki terdengar berbeda di atas kayu, batu, dan rumput.

#### P0.2 Contextual Auto-Hiding HUD & Diegetic "Guiding Wisp"
- **Masalah Saat Ini:** `AlchemyHudPresenter.cs` menampilkan kotak keybind hitam besar di kanan atas, *pill* petunjuk di tengah atas, serta panel kartu deskripsi kiri bawah secara permanen sehingga menutupi estetika dunia 3D.
- **Referensi Lintas-Genre:** *Ghost of Tsushima* (*Guiding Wind* / navigasi diegetik), *Breath of the Wild* (HUD minimal yang memudar saat eksplorasi tenang), *Tunic* (UI bersih & ikonografi universal).
- **Solusi Unity (C#/UI):**
  - Sembunyikan kotak kontrol kanan atas secara *default* dan pindahkan ke *toggle* cepat (`[H]` / *D-Pad Down*) atau hanya tampilkan saat 3 menit pertama / ketika tutorial aktif.
  - Ganti *pill* tombol permanen dengan *floating contextual prompt* 1 ikon + 1 kata hanya saat mendekati objek interaktif atau saat *inventory slot* baru diganti (memudar halus setelah 2.5 detik).
  - Buat kartu deskripsi potion kiri bawah memadat menjadi ikon + badge ringkas saat bergerak bebas, dan melebar otomatis saat `Aiming` / membuka sabuk ramuan.
  - Tambahkan mekanik **Essence Breeze / Guiding Wisp** (tombol `[Tab]` atau tekan *Right Stick*): partikel kunang-kunang alkimia mengalir dari arah pemain menuju *Chapter Objective*, resep yang sedang di-*pin*, atau lokasi herba langka terdekat.
- **Tugas Khusus Blender / Aset:** Buat sprite/mesh ringan daun melayang & kunang-kunang bersinar halus untuk partikel angin penunjuk arah; rapikan prop papan penunjuk arah kayu (*signpost*) di persimpangan hutan sebagai petunjuk fisik permanen.
- **Target File/Sistem:** `Assets/Scripts/UI/AlchemyHudPresenter.cs`, `GameStateHub.cs`.
- **Definition of Done:** Saat berjalan santai di hutan, minimal 80% area layar bebas dari kotak teks kontrol; menekan tombol penunjuk arah memicu aliran partikel diegetik akurat menuju target aktif tanpa membuka peta menu.

#### P0.3 Night Lighting Rebalance, Height Fog, Stylized Clouds & God Rays
- **Masalah Saat Ini:** Pada tangkapan layar `verify_night_forest.png`, lampu teras pondok memancarkan *spot* oranye terlalu terang dan keras di sekitar papan pintu, sementara sekeliling hutan terasa datar kurang kedalaman atmosfer; langit perlu awan volumetrik/berlapis serta siluet bulan/bintang yang kuat saat malam.
- **Referensi Lintas-Genre:** *A Short Hike*, *Subnautica*, *Kena: Bridge of Spirits* (pemisahan nilai terang-gelap antara siluet karakter, *midground*, dan kabut latar belakang).
- **Solusi Unity (C#/URP/Shader):**
  - Haluskan *falloff* dan kurangi intensitas `LanternPost_Hut_Light` di `DayNightCycleController.cs`; tambahkan *warm interior bounce light* lembut dari jendela pondok dan asap cerobong yang tampak hidup dari kejauhan saat senja/malam.
  - Terapkan kurva warna atmosfer 4 waktu (*Dawn Gold*, *Day Azure*, *Dusk Amber-Violet*, *Night Indigo*) dengan *Height-Based Atmospheric Fog* agar bukit jauh dan lembah rawa memiliki pemisahan lapisan jarak (*aerial perspective*).
  - Tingkatkan `SunlitGradientSky.shader` dengan lapisan awan bergaya *stylized painted clouds* yang bergerak pelan, halo matahari saat fajar/senja, serta bulan purnama & konstelasi bintang yang jelas di malam hari.
  - Pastikan kontras baca (*Value Readability*): tambahkan *subtle Fresnel rim tint* berbasis bulan pada karakter & musuh di malam hari agar siluet tetap tajam terbaca tanpa mengorbankan suasana gelap hutan.
- **Tugas Khusus Blender:** Pastikan seluruh jendela pondok, lentera gantung, dan kristal tambang memiliki **UV Emissive Mask** terpisah (tidak sekadar satu warna material) sehingga bagian kaca/kristal bisa menyala hangat di malam hari tanpa menerangi bingkai kayu di sekitarnya.
- **Target File/Sistem:** `Assets/Scripts/Gameplay/DayNightCycleController.cs`, `Assets/Shaders/SunlitGradientSky.shader`, URP `Volume` Profile & Prefab Pondok/Lentera.
- **Definition of Done:** Pondok di malam hari tampak mengundang (*cozy warm beacon*) tanpa *hotspot* terlampau terang di papan nama; lapisan bukit jauh memudar anggun ke kabut atmosfer; pemain dan musuh mudah dibedakan pada kondisi *grayscale screenshot*.

#### P0.4 Pengaturan Rilis Penuh, Unity Input System (.inputactions), Gamepad & 3-Slot Save
- **Masalah Saat Ini:** `GameShellUi.cs` hanya menyediakan slider Music/SFX, Mouse Sensitivity, dan Invert Y. Tidak ada opsi grafis, resolusi, *key rebinding*, *gamepad*, atau *multiple save slots* (`AlchemySaveSystem.cs` terkunci di `alchemy_forest_save.json`).
- **Referensi Lintas-Genre:** *Celeste* (aksesibilitas & remapping fleksibel), *Steam Next Fest* standard release checklist (dukungan penuh *controller*/Steam Deck & opsi grafis).
- **Solusi Unity (C#/UI/Input):**
  - Migrasi polling `Keyboard.current` / `Mouse.current` di `PlayerAlchemistController.cs`, `ThirdPersonOrbitCamera.cs`, `AlchemistWeaponController.cs`, dan navigasi UI ke **Unity Input System `.inputactions`** (*Gameplay*, *Aiming*, *UI Navigation* action maps).
  - Tambahkan deteksi perangkat aktif otomatis (*Keyboard+Mouse* vs *Xbox/PS/Generic Gamepad*) dengan pertukaran ikon tombol dinamis (*Auto Glyph Swapping*), *Controller Rumble* halus saat hantaman/ledakan kuali, serta *Selectable navigation* D-Pad penuh di semua menu (Inventory, Grimoire, Stasiun, Merchant).
  - Lengkapi `GameShellUi.cs` dengan tab **Graphics** (Fullscreen/Borderless/Windowed, Resolution, VSync, Quality Low/Med/High, Shadow Distance, FPS Cap), **Controls** (Rebinding, Camera Shake Intensity 0–100%, Sensitivity Terpisah Mouse/Stick), dan **Accessibility** (UI Scale, High-Contrast Telegraph, Auto-Hold Toggle bagi yang sulit menahan klik lama).
  - Upgrade `AlchemySaveSystem.cs` menjadi **3 Save Slots + 1 Rolling Auto-Save** lengkap dengan metadata waktu main, *Chapter*, lokasi terakhir, dan jumlah emas di menu judul.
- **Tugas Khusus Blender:** Tidak ada perubahan mesh; siapkan set ikon vektor/PNG resolusi tinggi untuk *Xbox / PlayStation / Keyboard glyphs* yang selaras dengan bingkai perkamen UI.
- **Target File/Sistem:** `PlayerAlchemistController.cs`, `ThirdPersonOrbitCamera.cs`, `GameShellUi.cs`, `AlchemySaveSystem.cs`, seluruh skrip `Assets/Scripts/UI/*.cs`.
- **Definition of Done:** Seluruh game—mulai dari *Title Screen*, meracik di kuali, hingga melawan musuh—dapat diselesaikan 100% hanya menggunakan *Gamepad* tanpa menyentuh mouse; pengaturan resolusi, grafis, rebind, dan 3 slot *save* bertahan antar-sesi.

---

### Tier P1 — Core Gameplay & Combat Elevation (Membuat Jantung Permainan Nagih)

#### P1.1 Systemic World "Chemistry Engine"
- **Masalah Saat Ini:** 8 esensi alkimia sudah kompleks di dalam pot, tetapi saat dilempar ke dunia luar lewat `BezierPotionProjectile.cs` dan `AlchemicalGroundZone.cs`, efeknya berhenti sebagai lingkaran damage/slow terpisah tanpa interaksi lingkungan.
- **Referensi Lintas-Genre:** *The Legend of Zelda: Breath of the Wild* (GDC *Chemistry Engine* / *Multiplicative Gameplay*), *Slime Rancher* (reaksi fisik & AI emergen).
- **Solusi Unity (C#/Gameplay):**
  - Bangun `ElementalReactionMatrix` di `AlchemicalGroundZone.cs` dan `BezierPotionProjectile.cs`:
    - **Ignis + Venom / GasCloud -> *Detonate Conflagration*:** meledakkan awan racun menjadi ledakan api radius luas + *stagger* musuh di sekitarnya.
    - **Cryo + Water (`Misty Creek` / genangan hujan) -> *Glacial Stepping Stones*:** membekukan permukaan air selama 12 detik agar pemain bisa melintasi sungai atau membekukan musuh yang basah 2x lebih lama.
    - **Ignis + Cryo -> *Thermal Shock Steam*:** menimbulkan kabut uap tebal yang membutakan jarak pandang musuh (*Stealth/Reset Aggro*) + bonus *armor crack* pada *Stone Golem*.
    - **Vitalis + Withered Forest Pods -> *Spore Bounce Pad*:** menumbuhkan jamur raksasa elastis sementara untuk melontarkan pemain ke tebing tinggi yang berisi herba langka.
    - **Ignis + Bramble Thicket -> *Burn Secret Passage*:** membakar semak duri kering yang menghalangi gua tersembunyi atau jalan pintas antar-biom.
  - **Ekologi Emergensi AI:** Jika *SporeSlime* menyentuh kolam ramuan sisa (*Ignis*, *Cryo*, *Aether*), slime tersebut menyerap elemennya selama 15 detik—berubah warna, memancarkan aura elemen itu, dan menjatuhkan *mutated crystal essence* langka saat dikalahkan!
- **Tugas Khusus Blender:** Modelkan aset lingkungan reaktif yang punya 2 *state* visual/animasi: *Thorny Bramble Wall* (punya varian terbakar/hangus + *burn dissolve*), *Dormant Bounce Mushroom* (dengan animasi mengembang *springy* saat disiram *Vitalis*), serta variasi tanduk/inti *Slime* yang mudah berganti material emissive.
- **Target File/Sistem:** `AlchemicalGroundZone.cs`, `BezierPotionProjectile.cs`, `EnemyCreatureAI.cs`, komponen baru `EnvironmentalChemistryNode.cs`.
- **Definition of Done:** Setiap pemain melempar minimal 5 kombinasi elemen ke objek dunia (air, semak duri, jamur layu, awan racun, atau slime), dunia memberikan respons fisik/visual nyata yang membuka strategi baru di eksplorasi maupun komba.

#### P1.2 Biome Hazards, Ekologi Monster & Persiapan Berburu
- **Masalah Saat Ini:** Pemain bisa langsung berlari ke *Slime Mire*, *Crystal Mine Cavern*, atau *Shadow Den* dengan perlengkapan sama tanpa persiapan ramuan khusus. `PlayerStatusController.cs` belum terhubung ke ancaman iklim/ekologi biom.
- **Referensi Lintas-Genre:** *Monster Hunter: World* (persiapan logistik sebelum berburu, jejak monster, *turf interaction*), *The Witcher 3* (toksisitas/minyak senjata sebelum kontrak, Bestiary sebagai buku taktis wajib), *Subnautica* (*biome hazards* sebagai gerbang progresi organik).
- **Solusi Unity (C#/Gameplay):**
  - Tambahkan **Biome Hazard System** di `PlayerStatusController.cs`:
    - *Slime Mire:* **Toxic Miasma** menurunkan kecepatan pemulihan stamina/dash bila tanpa ramuan *Vitalis/Cryo Cleansing Tonic*.
    - *Shadow Den:* **Umbral Chill** mempersempit jarak pandang & menggerogoti fokus jika tidak membawa *Ignis Warmth Draught* atau obor bilah berlapis *Ignis/Aether*.
    - *Deep Crystal Mine:* **Seismic Pressure / Dust** memperlambat ayunan tanpa *Terra Steadiness Elixir*.
  - Tambahkan **Monster Ecology & Tracking:** Musuh meninggalkan jejak bercahaya samar (tetesan lendir berpendar, cakaran di tanah, serpihan kristal); memindai/mengumpulkan 3 jejak mengisi pengetahuan *Bestiary* dan memberi bonus +15% *weakness damage* terhadap spesies tersebut.
  - Tambahkan **Alchemical Toxicity / Saturation Meter** ringan (maks 3 *active buff* simultan, atau kelebihan dosis memicu *Harmonic Overload* visual sejenak) agar memilih 2–3 ramuan sebelum ekspedisi terasa seperti keputusan taktis bermakna, bukan sekadar meminum semuanya sekaligus.
- **Tugas Khusus Blender:** Buat prop indikator bahaya lingkungan (spora beracun mengepul di rawa, kristal ungu pengganggu di tambang, kabut pekat bertanduk akar di *Shadow Den*) dan model aksesori sabuk botol/masker kain ringan (*Alchemist Respirator / Mantle*) yang tampak di karakter saat upgrade terbuka.
- **Target File/Sistem:** `PlayerStatusController.cs`, `DayNightCycleController.cs`, `DiscoveryJournalModel.cs`, `GrimoireAndMerchantUi.cs`, `EnemyCreatureAI.cs`.
- **Definition of Done:** Masuk ke inti biom berbahaya tanpa persiapan ramuan memicu penalti jelas namun adil; meracik & meminum/mengoleskan ramuan penangkal dari petunjuk *Bestiary* meniadakan penalti tersebut dan memberi keunggulan terukur dalam perburuan.

#### P1.3 Kedalaman Komba: Timed Parry / Flask Deflect, Weak Points & 3 Multi-Phase Biome Boss
- **Masalah Saat Ini:** Seluruh musuh di `EnemyCreatureAI.cs` memakai siklus `Patrol -> Chase -> AttackWindup -> Attack -> AttackRecovery`. Tidak ada sistem tangkisan terampil (*skill expression*), tidak ada titik lemah tubuh, dan tidak ada puncak klimaks *boss fight* per biom.
- **Referensi Lintas-Genre:** *Kena: Bridge of Spirits* & *Tunic* (ketegangan ritmis serangan ber-telegraph, *parry* berhadiah *stagger* besar, *hitstop* tegas), *Monster Hunter: World* (*breakable parts* yang mengubah perilaku monster).
- **Solusi Unity (C#/Gameplay):**
  - **Alchemical Guard / Timed Parry (`[RMB]` atau `[L1/LB]` saat tidak membidik):** Tekan tepat dalam jendela 0.22 detik sebelum serangan musuh mendarat untuk memicu *Arcane Ward Deflect* -> *hitstop* khusus 5 frame, kilatan bunyi kristal, membalikkan serangan jarak jauh (seperti semburan *SporeSlime*), dan langsung memecah *stagger gauge* musuh untuk *critical finisher*.
  - **Breakable Spatial Weak Points:** Pisahkan *Hitbox Collider* pada bagian kunci monster:
    - *Stone Golem:* **Exposed Back/Chest Crystal Core** — mengeras terhadap tebasan biasa di depan, rapuh 2.5x jika disiram *Cryo+Ignis* atau dipukul dari belakang saat masa *recovery*. Memecahkan *shell*-nya menjatuhkan `RoughDiamond` ekstra!
    - *Shadow Wolf:* **Glowing Shadow Crest** — merusak jambul bayangannya menghentikan kemampuannya menerkam berantai (*multi-lunge*).
  - **3 Multi-Phase Biome Bosses (Mini-Boss / Penjaga Chapter):**
    1. **Elder Spore Matriarch (*Slime Mire*):** Fase 1 memanggil *mini-slime* & menyemburkan kolam racun; Fase 2 (HP < 55%) melompat menghentak arena dan menyerap genangan sekitar untuk bermutasi elemen -> rentan terhadap detonasi *Ignis*!
    2. **Obsidian Crystal Colossus (*Crystal Mine*):** Fase 1 perisai batu kebal tebasan fisik (harus dipatahkan dengan bom *ClusterBomb Terra/Cryo* atau *parry* lemparan batu); Fase 2 inti kristal terbuka dengan pola *laser/ground shatter*.
    3. **Umbral Alpha Direwolf (*Shadow Den*, malam hari):** Fase 1 menyelinap di kabut lalu menerkam lewat 2 bayangan umpan; lemparan ramuan *Aether/Ignis* mengungkap tubuh aslinya dan memicu fase murka (*frenzied duel*).
- **Tugas Khusus Blender:**
  - Pisahkan sub-mesh / *bone socket* pada karakter musuh untuk bagian yang bisa hancur (*Breakable_ArmorShell*, *Breakable_CrystalCore*, *Slime_CapCrown*) agar bisa di-hide/swap ke mesh retak + partikel pecahan saat hancur.
  - Buat animasi *Parry Stance*, *Parry Success Recoil*, *Enemy Stagger/Kneel* (durasi 2.5 detik untuk jendela komba), serta set animasi khusus 3 Boss (Roar Fase 2, Slam Arena, Summon/Pounce).
- **Target File/Sistem:** `AlchemistWeaponController.cs`, `EnemyCreatureAI.cs`, `EnemyWorldHudController.cs`, `AlchemyQuestController.cs`.
- **Definition of Done:** Pemain bisa menyelesaikan pertarungan bukan hanya lewat *spam click + dash*, melainkan membaca *telegraph*, melakukan *timed parry* / membidik titik lemah tubuh, dan menghadapi minimal 1 pertempuran Boss multi-fase unik di akhir jalur eksplorasi tiap biom.

#### P1.4 Enam Interaksi Mikro Taktil di Stasiun + Auto-Refine Mastery
- **Masalah Saat Ini:** Keenam `ProcessStationType` di `WorkstationAndCauldronUi.cs` menggunakan satu bar ritme tahan-lepas (*Hold & Release*). Selain cepat membosankan, tidak ada perbedaan rasa antara menumbuk batu keras dan menyaring embun halus.
- **Referensi Lintas-Genre:** *Potion Craft* (kepuasan fisik menumbuk di lumpang & memutar pengaduk), *Atelier Ryza* (progresi efisiensi & *trait transfer*), *Dave the Diver* (otomasi bertahap untuk memangkas *grind*).
- **Solusi Unity (C#/UI):**
  - Diferensiasikan keenam stasiun dengan **mini-interaksi 2–4 detik** yang kontras dan memuaskan (semua tetap mendukung tombol *gamepad* tunggal maupun *mouse*):
    1. **Trituration (Mortar/Alu):** Ketukan ritmis 3x tekan/putar untuk menghancurkan serat keras; setiap tumbukan mengguncang kamera UI mikro & melontarkan serpihan partikel serbuk.
    2. **Calcination (Tungku Api):** Menjaga jarum suhu tetap di zona emas selama 2.5 detik dengan memompa embusan (*tap* berirama) agar tidak gosong.
    3. **Distillation (Labu Sulung):** Menangkap tetesan murni (*tap* saat tetesan berkilau jatuh ke leher labu) untuk mendapatkan bonus kemurnian fase.
    4. **Ablution (Bak Cuci):** Gerakan bilas halus memutar (*hold/drag* lingkaran air) untuk membersihkan kontaminasi negatif.
    5. **Maceration (Bejana Rendam):** Memilih pelarut yang tepat (*Oil/Spirit/Water*) lalu meremas ekstraksi dalam 1 tarik presisi.
    6. **Crystallization (Pembekuan/Garam):** Menghentikan osilasi kristal tepat pada simpul harmonik simetris.
  - **Anti-Grind "Mastery Auto-Refine":** Setelah pemain memproses suatu kombinasi bahan + stasiun sebanyak **5 kali dengan nilai sempurna (Gold)**, terbuka tombol **[Batch Auto-Refine]** agar pemain veteran tidak jenuh melakukan *minigame* berulang kali untuk stok masal.
  - Hubungkan perubahan suhu & pengadukan pot di `CauldronBrewVfxController.cs` secara real-time: cairan kuali berubah viskositas gelombang, warna asap, dan nada suara mendidih sesuai `HeatLevel` dan `StirMode`.
- **Tugas Khusus Blender:** Buat animasi *rig* stasiun mekanis di pondok (alu naik-turun, pompa *bellows* mengempis-mengembang, roda pengaduk berputar, katup kondensor bergoyang) agar proses crafting tidak hanya terjadi di layar 2D melainkan terlihat hidup pada objek 3D pondok jika dijalankan *in-world* atau saat *cutscene preview*.
- **Target File/Sistem:** `Assets/Scripts/UI/WorkstationAndCauldronUi.cs`, `Assets/Scripts/Gameplay/CauldronBrewVfxController.cs`, `Assets/Scripts/Core/DiscoveryJournalModel.cs`.
- **Definition of Done:** Setiap stasiun terasa memiliki kepribadian fisik yang berbeda, respons audio-visual instan di setiap ketukan, dan sistem *Mastery Auto-Refine* mencegah kebosanan saat bermain di *mid/late game*.

---

### Tier P2 — Living World, Dual Loop & Progression Depth (Mengubah Dunia Jadi Hidup)

#### P2.1 Dual-Loop: Konter Apotek Sore/Malam, Pelanggan Berjalan & Light Haggling
- **Masalah Saat Ini:** Saat ini interaksi jual beli terjadi satu arah melalui `MerchantInteractable.cs` -> klik menu menjual botol untuk emas atau memicu tombol kontrak. Tidak ada sensasi *menjadi alkemis desa yang melayani pasien dengan masalah nyata*.
- **Referensi Lintas-Genre:** *Dave the Diver* & *Moonlighter* (siklus Siang Ekspedisi <-> Sore/Malam Kelola Toko sebagai penyegar ritme psikologis), *Potionomics* & *Recettear* (ekspresi pelanggan, kecocokan produk dengan kebutuhan, serta tawar-menawar cerdas).
- **Solusi Unity (C#/Gameplay/UI):**
  - Tambahkan objek **Apothecary Shop Window / Outdoor Counter** di depan pondok (`ApothecaryShopController.cs`). Pemain bisa membalik papan **"OPEN / CLOSED"** saat sore atau malam hari (atau kapan saja ingin rehat dari eksplorasi).
  - Pelanggan berdatangan berjalan menyusuri jalan setapak hutan dengan **gejala/cerita konkret** (mis. *"Penambang: tanganku kram dan dingin menggigil di kedalaman kuari"* -> bukan sekadar minta *Potion X*, melainkan butuh ramuan bertag *Ignis + Vitalis* atau *Drink + Terra Resistance*).
  - **Match Rating & Light Haggling:** Sistem menilai seberapa cocok efek HPAE, kemurnian fase, dan *DeliveryForm* ramuan yang diserahkan pemain (`MerchantAppraisalEngine.cs`), lalu memberi 1–2 ronde **Light Haggling / Care Advice** (menjelaskan dosis atau menambah bonus herba pendamping untuk menaikkan *Tip & Town Reputation* hingga +35%).
  - Membuka pelanggan VIP (*Ranger*, *Guild Scholar*, *Blacksmith*, *Herbalist*) yang kemudian membuka akses upgrade & resep rahasia.
- **Tugas Khusus Blender:** Modelkan papan gantung **"OPEN / CLOSED"** berengsel ayun, konter kayu kecil berkanopi kain di serambi pondok, rak pajangan 4 botol di jendela, serta animasi berjalan + ekspresi antre/senang/kecewa untuk model NPC pelanggan.
- **Target File/Sistem:** `MerchantAppraisalEngine.cs`, `GrimoireAndMerchantUi.cs`, skrip baru `ApothecaryShopController.cs`.
- **Definition of Done:** Pemain bisa menutup hari berburu dengan membuka toko selama 2–3 menit, melayani 3–5 pelanggan dengan diagnosis ramuan dinamis, dan melihat reputasi desa serta dompet berkembang organik dari hasil racikan kreatif sendiri.

#### P2.2 Cast 4–5 NPC Berjadwal, Dialog Reaktif & "Death-as-Narrative"
- **Masalah Saat Ini:** Dunia terasa sunyi karena hanya dihuni 1 Merchant diam di posnya. Saat pemain kehabisan HP dan terbangun di ranjang pondok (`ShowRescueOverlay` -> `WakeUpAtCottageBed` di `GameShellUi.cs`), momen itu hanya berupa tombol UI tanpa dampak cerita.
- **Referensi Lintas-Genre:** *Hades* (GDC Greg Kasavin: Hub sangat reaktif, *Priority Queue Dialogue*, kematian memajukan cerita & hubungan NPC), *Stardew Valley* & *Animal Crossing* (jadwal harian sesuai waktu/cuaca & perilaku NPC berinteraksi dengan prop dunia).
- **Solusi Unity (C#/Narrative):**
  - Hadirkan **4–5 Karakter Tetap dengan Jadwal & Kepribadian Berbeda:**
    1. **Merchant Rowan (Pedagang Karavan):** Menjaga kios siang-sore, menghangatkan diri di api unggun malam hari atau berteduh di teras saat hujan.
    2. **Bram the Quarry Miner:** Pagi menambang di sekitar pintu *Crystal Mine*, sore minum teh / membeli tonik stamina di depan pondok.
    3. **Sera the Forest Ranger:** Berpatroli di perbatasan *Misty Creek* & *Shadow Den*, memberi info cuaca dan jejak monster langka.
    4. **Old Lyra the Botanist:** Memeriksa tanaman di sekitar kebun atau dekat batu lumut pagi hari, menawarkan benih mutasi.
  - **Priority-Queue Reactive Dialogue Engine (`NpcDialogueController.cs`):** Setiap NPC memeriksa *state ledger* (baru saja pingsan karena *Shadow Wolf*? baru membunuh *Stone Golem Boss*? sedang hujan lebat? sedang memegang ramuan legendaris?). Saat pemain pingsan (*Rescue*), satu NPC muncul di teras pondok berkomentar kocak/prihatin sesuai penyebab tumbangnya pemain — mengubah rasa frustrasi kalah menjadi progresi cerita (*Hades* principle).
  - Sistem **Gift & Friendship Rank (Level 1–4):** Menghadiahkan ramuan favorit membuka bonus permanen (mis. diskon vial, lokasi herba rahasia, atau resep warisan keluarga).
- **Tugas Khusus Blender:** Buat 3–4 siluet karakter NPC unik (minimal variasi topi, tas, kapak/busur, jubah, palet warna kontras), *Blendshapes/Shape Keys* ekspresi wajah dasar (*Neutral, Smile, Worried, Surprised*), dan animasi duduk di bangku/menghangatkan tangan di dekat api/memeriksa buku catatan.
- **Target File/Sistem:** `MerchantInteractable.cs`, `GameShellUi.cs`, `AlchemyQuestController.cs`, skrip baru `NpcScheduleAgent.cs` & `NpcDialogueController.cs`.
- **Definition of Done:** Seluruh NPC berpindah posisi logis antara pagi, sore, malam, dan hari hujan; berbicara setelah mengalahkan Boss atau setelah pingsan di hutan selalu memunculkan dialog kontekstual unik yang tidak terasa robotik.

#### P2.3 Cuaca Dinamis & Event Ekologis Malam/Badai
- **Masalah Saat Ini:** `DayNightCycleController.cs` mengubah matahari, bulan, kabut, dan pendaran *nocturnal herbs* (`Mooncap`, `Moondew`), tetapi belum ada sistem cuaca yang mengubah kondisi fisik lingkungan dan jadwal harian.
- **Referensi Lintas-Genre:** *Stardew Valley* (hujan mengubah ritme aktivitas & memunculkan spesies/peluang baru), *Breath of the Wild* (hujan memadamkan api terbuka & memperkuat elemen air/listrik), *Animal Crossing* (nuansa audio-visual & payung/perilaku NPC).
- **Solusi Unity (C#/Gameplay/Shader):**
  - Tambahkan 5 kondisi cuaca di `WeatherController.cs` (terhubung ke `DayNightCycleController.cs`): **Sunny Clear**, **Morning Mist**, **Soft Rain**, **Arcane Drizzle / Storm**, dan **Crimson Harvest / Blood Moon (langka)**.
  - **Dampak Mekanis Nyata:**
    - *Soft Rain:* Memadamkan zona *Ignis* terbuka lebih cepat, memperluas jangkauan *Cryo* & *Aether* di permukaan tanah, memunculkan siput/lumut hujan khusus, dan membuat NPC berteduh di bawah kanopi.
    - *Morning Mist:* Menutupi lembah bawah dengan kabut tebal; meningkatkan jumlah serbuk spora di rawa dan memberi jarak *stealth* lebih mudah.
    - *Blood Moon:* Musuh lebih agresif (+25% kecepatan/agresi) tetapi memicu mutasi herba langka berkualitas tinggi di seluruh hutan (*high risk, high reward*).
  - Tambahkan dukungan *shader* basah (*wetness specular boost + puddle ripple*) pada terrain & atap saat hujan.
- **Tugas Khusus Blender:** Pastikan material terrain/batu/kayu mendukung tekstur *Roughness* yang bisa dimodulasi oleh skrip global (`_GlobalWetness`) agar permukaan tampak basah mengilap secara realistis saat hujan tanpa harus membuat dua versi aset.
- **Target File/Sistem:** `DayNightCycleController.cs`, `StylizedTerrain.shader`, `AlchemyStylizedPhong.shader`, `GatherableResourceNode.cs`, `AlchemyAudioManager.cs`.
- **Definition of Done:** Cuaca berganti halus antar-fase hari disertai perubahan *skybox*, suara hujan di atap pondok vs lapangan terbuka, kilap basah di material tanah, serta perubahan jelas pada ekologi herba dan rutinitas NPC.

#### P2.4 Desain Dunia Vertikal (Triangle Rule & Sightlines), Kebun Herba Hibrida & Upgrade Visual Pondok
- **Masalah Saat Ini:** Lanskap di sekitar pondok dan biom (`verify_slime_mire.png`, `verify_merchant_shop.png`) tampak datar luas dengan bukit perbatasan polos tanpa objek penuntun pandangan (*sightlines*), tanpa kebun aktif untuk membudidayakan bahan langka, dan tanpa perubahan visual nyata pada pondok saat naik level.
- **Referensi Lintas-Genre:** *A Short Hike* & *Breath of the Wild* (dunia kecil terasa luas berkat tebing bertingkat, menara pandang, jembatan, dan rasa penasaran di balik bukit), *Potion Craft* & *Cult of the Lamb* (investasi ulang keuntungan ke taman & fasilitas markas).
- **Solusi Unity (C#/Level Design):**
  - **Restrukturisasi Siluet & Vertikalitas Lembah:**
    - Terapkan *Triangle Rule*: tempatkan tebing batu, lengkungan reruntuhan kuno, dan gugus pohon pinus berundak yang menutup pandangan langsung ke sudut jauh sehingga pemain terdorong mendaki bukit pandang (*Lookout Ridge*) atau menyeberangi jembatan kayu.
    - Beri ciri siluet vertikal unik per area: menara/gerbang lumut miring di *Slime Mire*, bingkai kayu rel tambang di *Crystal Mine*, batu menhir bercahaya redup di *Shadow Den*.
  - **Kebun Herba Hibrida di Halaman Pondok (`HerbGardenPlot.cs`):**
    - 4 hingga 6 petak tanah di samping pondok tempat pemain bisa menanam bibit herba dasar lalu menyiramnya dengan **Ramuan HPAE ber-mutasi** (mis. menyiram *Emberleaf* dengan ramuan *Cryo* menghasilkan varian *Frost-Veined Emberleaf* dengan esensi ganda!).
  - **Visual Cottage Upgrades:**
    - Membeli upgrade toko atau menaklukkan *Chapter* memunculkan prop fisik baru di pondok: rak botol eksterior bertambah, alat destilasi tembaga mengilap di serambi, taman bunga menyala, serta piala kepala kristal/tanduk Boss di atas perapian.
- **Tugas Khusus Blender:**
  - Kit modular arsitektur & alam: 4–5 variasi tebing batu (*cliff modular pieces*) untuk membingkai jalur, lengkungan gerbang batu berlumut (*ruin archway*), jembatan kayu berpagar, pagar kebun kayu, kotak tanam herba (*raised planter bed*), serta prop *upgrade tier* (kompor tembaga tier 2/3, rak botol gantung, piala Boss).
  - Paket *Ground Clutter* instanced: 3 variasi rumput pendek, pakis, batu kerikil, daun gugur, serta jamur kecil penanda tepi jalan setapak agar jalan tanah tidak terlihat seperti pita polos di atas rumput.
- **Target File/Sistem:** Scene utama + `AlchemyForestSceneBuilder.cs` (atau scene prefab versi Blender), skrip baru `HerbGardenPlot.cs` & `CottageUpgradeVisuals.cs`.
- **Definition of Done:** Dari teras pondok, pemain langsung melihat minimal 3 titik rasa penasaran (*vista/landmark*) yang memikat mata; keuntungan menjual ramuan terlihat nyata mempercantik pondok dan kebun herba aktif menghasilkan kombinasi bahan hibrida.

---

### Tier P3 — Onboarding, Curiosity Endgame & Commercial Release Polish

#### P3.1 Organic 5-Minute FTUE ("Tunjukkan, Jangan Ceramahi")
- **Masalah Saat Ini:** Pemain baru langsung masuk pondok dengan banyak elemen UI, peta tombol lengkap, dan kotak misi teks tanpa pengalaman sinematik pembuka yang mengajarkan mekanik secara alami.
- **Referensi Lintas-Genre:** *A Short Hike*, *Breath of the Wild*, *Steam Next Fest* retention benchmarks (menit 0–5 menentukan pemain bertahan atau menutup game).
- **Solusi Unity (C#/Level & UX):**
  - Awali permainan di serambi teras pondok saat fajar hangat (*Title Screen* langsung terintegrasi mulus ke kamera di belakang bahu pemain saat klik *Play* tanpa layar *loading* kasar).
  - **Momen 1 (Detik 10–45):** Seberkas cahaya fajar menyinari setangkai *Sunpetal* tepat di luar pagar + asap mengepul lembut dari kuali di dalam pondok -> memancing pemain memetik 1 bunga lalu masuk meracik ramuan pertama.
  - **Momen 2 (Menit 1–3):** Di depan gerbang pagar, seekor *SporeSlime* kecil memblokir keranjang kiriman pedesaan dengan *telegraph* sangat lambat -> mengajarkan tebasan, *dash*, atau lempar ramuan pertama secara aman sebelum seluruh lembah terbuka.
  - **Momen 3 (Menit 4–6):** Pemain keluar ke bukit pandang pertama kali melihat keseluruhan *Alchemy Valley* (sungai, asap karavan Rowan, gerbang tambang kristal, menara rawa) diiringi judul area lembut -> pemicu emosi *"aku ingin menjelajah ke sana!"*
- **Tugas Khusus Blender:** Pastikan area awal (*Cottage Clearing*) dirangkai dengan *framing* komposisi kamera yang membiarkan puncak bukit & sungai terlihat begitu pemain melangkah keluar gerbang pagar.
- **Target File/Sistem:** `GameShellUi.cs`, `AlchemyQuestController.cs`, skrip baru `FtueDirector.cs`.
- **Definition of Done:** Pemain baru yang belum pernah melihat dokumen kontrol apa pun mampu memetik bahan, meracik ramuan di kuali, menangkis/mengalahkan slime pertama, dan menemukan Merchant tanpa satu pun *popup tutorial* multi-paragraf.

#### P3.2 Curiosity Web & Recipe Morphing Endgame
- **Masalah Saat Ini:** Layar akhir (`verify_ending_victory.png`) menampilkan kartu statis singkat *"All 4 Alchemist Chapters Complete!"* tanpa rangkuman pencapaian atau misteri tersisa yang memancing eksplorasi lanjutan.
- **Referensi Lintas-Genre:** *Outer Wilds* (papan rumor/teka-teki pengetahuan), *Atelier Ryza* (percabangan resep tersembunyi / *Recipe Morph*), *Hades* (alasan bermain puluhan jam setelah kredit awal).
- **Solusi Unity (C#/Core/UI):**
  - Tambahkan **Arcane Rumor Web** di dalam Grimoire: petunjuk setengah terbuka berbasis rasa ingin tahu (mis. *"Ada bunga yang hanya mekar saat terkena kabut Cryo di bawah cahaya Bulan Merah di tepi air terjun..."*), memotivasi eksperimen dunia alih-alih sekadar *checklist* angka.
  - Tambahkan **Recipe Morph / Secret Elixirs** di `HarmonicBrewResolver.cs`: mencapai harmoni fase >= 95% pada resep tertentu dengan katalis rahasia memicu transmutasi ke kategori **Mythic Elixir** (efek unik seperti *Time-Slow Aura*, *Summon Arcane Familiar Wisp*, atau *Golden Midas Touch*).
  - Perbarui layar Victory/Summary (`GameShellUi.cs`) dengan statistik perjalanan lengkap (ramuan paling sering diracik, resep unik ditemukan, tingkat akurasi *parry*, emas diperoleh, peringkat *Alchemist Grade S/A/B*) + pemicu masuk *Endgame Mythic Contracts*.
- **Tugas Khusus Blender:** Buat 3–4 model botol khusus *Mythic Flask* (berbentuk jam pasir, sabit bulan, kristal segi enam, botol bersayap) beserta efek visual unik untuk membedakannya dari vial standar.
- **Target File/Sistem:** `HarmonicBrewResolver.cs`, `DiscoveryJournalModel.cs`, `GrimoireAndMerchantUi.cs`, `GameShellUi.cs`.
- **Definition of Done:** Setelah menyelesaikan 4 *Chapter*, masih tersedia teka-teki alkimia tersembunyi, kontrak level tinggi, dan target *100% Encyclopedia Completion* yang memicu pemain terus bereksperimen.

#### P3.3 Photo Mode, Optimasi GC-Zero & Checklist Siap Rilis
- **Masalah Saat Ini:** Proyek prototipe rentan terhadap *GC spike* saat partikel/proyektil muncul mendadak dan belum memiliki fitur dokumentasi komunitas (*Photo Mode*) maupun optimasi produksi URP penuh.
- **Referensi Lintas-Genre:** *Steam Next Fest* & *Unity URP Production Guidelines*.
- **Solusi Unity (C#/Tech):**
  - **Object Pooling Penuh:** Terapkan *pool* pada `BezierPotionProjectile`, `AlchemicalGroundZone`, teks *floating damage*, `LootPickupOrb`, partikel *FootstepDust*, dan `SlashArcVfx` agar pertarungan ramai bebas *frame drop* akibat *Garbage Collector*.
  - **Photo Mode Sederhana (`[P]` / menu jeda):** Menghentikan waktu, menyembunyikan HUD, memberi kontrol kamera bebas terbatas, pengatur *FOV*, filter warna ringan (*Warm Cozy / Moonlight / Parchment*), dan opsi pose karakter alkemis.
  - **SRP Batcher & URP Budget:** Audit semua custom shader dan material agar 100% kompatibel **SRP Batcher**, aktifkan *GPU Instancing* untuk rumput/bebatuan berulang, dan pangkas *shadow-casting point lights* berlebih di malam hari.
- **Target File/Sistem:** `GameFeelManager.cs`, `ThirdPersonOrbitCamera.cs`, `AlchemyVfxHelper.cs`, seluruh shader di `Assets/Shaders/`.
- **Definition of Done:** Profil `Unity Profiler` pada adegan pertarungan rawa atau malam hari tidak menunjukkan alokasi memori berkelanjutan di *gameplay loop*, dan frame rate stabil >= 60 FPS pada spesifikasi PC menengah.

---

## Bagian 4 — Playbook Khusus Proyek Versi Blender (Art, Rigging, Animasi & URP Lookdev)

Karena seluruh pembaruan ini akan Anda terapkan kembali pada **proyek yang memakai pipeline Blender**, manfaatkan sepenuhnya keunggulan fleksibilitas Blender yang tidak mungkin dicapai lewat mesh prosedural biasa:

### 4.1 Tekstur Stylized Hand-Painted PBR (Jangan Sekadar Flat Color)
- **AO + Curvature Bake:** Dari model *high-poly* atau bevel Blender, *bake* **Ambient Occlusion** dan **Pointiness / Curvature Mask** ke tekstur Albedo: beri gradasi gelap hangat di lipatan baju/sudut kayu dan sorotan terang di tepi tajam (*edge highlights*).
- **Top-to-Bottom Gradient:** Beri warna sedikit lebih hangat & terang di bagian atas topi, bahu, atap, dan kanopi pohon, serta warna lebih dingin/gelap di dekat tanah/sepatu agar karakter otomatis menempel secara visual ke latar tanpa terasa mengambang.
- **Roughness & Emissive Map Terpisah:** Hindari material ber-*gloss* seragam seperti plastik. Atur kain jubah & tanah di *Roughness 0.85–0.95*, kayu di *0.65–0.80*, kulit ikat pinggang di *0.45–0.55*, dan kaca botol/kristal di *0.08–0.20*. Pisahkan *Emissive Mask* khusus untuk jendela pondok, inti kristal golem, dan serbuk herba malam.

### 4.2 Daya Tarik Karakter (*Appeal*), Rigging Wajah & Gerak Sekunder
- **Facial Shape Keys (Blendshapes):** Tambahkan minimal 5 *Shape Keys* pada karakter Alkemis dan NPC utama di Blender: `Blink` (kedip otomatis tiap 3–5 detik lewat skrip ringan), `Happy/Smile`, `Focused/Squint` (saat mengaduk kuali atau membidik), `Hurt/Wince`, dan `Talk_Vowel` (gerak mulut sederhana saat dialog).
- **Secondary Motion (Spring Bones / Physics):** Pasang rantai tulang tambahan pada **ujung topi penyihir/alkemis**, **ujung syal/jubah**, **rambut**, dan **botol-botol di sabuk** lalu gerakkan dengan komponen *Spring Bone* ringan (mis. Magica Cloth / Dynamic Bone / skrip *verlet chain* sederhana di Unity). Gerak melambai saat *dash* dan melompat memberi rasa hidup instan!
- **Liquid Bottle Rig / Shader:** Gunakan shader cairan (`PotionLiquidWobble.shader` atau versi upgrade) pada botol yang digenggam & digantung di sabuk agar level cairan terlihat bergoyang saat pemain berlari.

### 4.3 Paket Animasi Bermutu Tinggi (*Juice & Timing*)
- **12 Prinsip Animasi pada Komba:** Pecah tebasan tongkat menjadi **3-Hit Combo** (*Left Sweep -> Right Diagonal -> Spinning Overhead Slam*) dengan pose *Anticipation* 3–4 frame, *Active Smear* cepat, dan *Follow-through* yang sedikit memantul.
- **Hit-React & Stagger Nyata:** Buat animasi musuh terjungkal ke belakang sesuai arah pukulan dan animasi berlutut terengah-engah (*Kneel/Exhausted*) saat *Stagger Gauge* penuh usai di-*parry*.
- **Idle Fidget & Emosi:** Tambahkan animasi *idle* bervariasi setiap 10–15 detik saat diam (memeriksa botol di tangan, menghela napas, membetulkan topi) serta animasi duduk membaca buku/memanaskan tangan untuk para NPC desa.
- **Per-Station Crafting Loops:** Jika kamera mengarah ke stasiun saat meracik, animasikan karakter benar-benar mengayunkan alu ke lumpang, memompa gagang api, atau memutar tuas pengaduk kuali secara sinkron.

### 4.4 Lingkungan, Kitbashing & Detail Lapisan Tanah
- **Modular Landscape Kit:** Buat 1 set aset *modular* di Blender yang efisien pakai *Texture Atlas*:
  - 4 variasi bongkah tebing & batu berlumut (bisa diputar/di-scale untuk membentuk *Triangle Rule* bukit & lembah).
  - 2 gerbang reruntuhan batu, 1 jembatan kayu, tiang lentera gantung, papan petunjuk kayu, tungku luar ruang, dan kotak kebun tanam.
- **Lapisan Clutter Permukaan Tanah (*Ground Dressing*):** Tempatkan kerikil, akar pohon mencuat, ranting, daun kering berserakan, rumpun rumput ber-*GPU Instancing*, serta **Decal** jejak langkah kaki di lumpur/salju dan bekas hangus/beku pasca-ledakan ramuan.
- **Siluet Pondok Alkemis yang Ikonik:** Tambahkan detail *storytelling* di eksterior pondok: ikatan herba kering tergantung di bawah atap teras, tumpukan peti botol kosong di samping pintu, tong penampung air hujan, dan asap tipis keluar dari cerobong batu.

### 4.5 URP Lighting, Baking & Optimasi Performa
- **Baked GI untuk Arsitektur Statis:** Tandai struktur pondok, pagar, jembatan, dan batu besar sebagai `Contribute GI` lalu *bake* **Mixed Lighting / Subtractive** dengan *Directional Light* tunggal agar bayangan sudut teras, bawah atap, dan ruang dalam pondok punya *Ambient Occlusion* lembut dan performa jauh lebih ringan.
- **Perbaikan Malam Hari:** Ganti satu *spot light* menyilaukan di pintu pondok dengan kombinasi: *Emissive Glass Shader* hangat pada jendela + 1 *Point Light* berjangkauan sedang lembut (`Shadow = None` atau lunak) di lentera teras + *Light Probes* padat di sekitar halaman agar karakter yang lewat terlihat disinari hangat secara natural.
- **LOD Groups & Kompresi:** Pasang `LOD0 / LOD1 / LOD2` pada pepohonan, semak, dan model karakter yang muncul banyak; pakai *Texel Density* seragam, aktifkan **Mipmaps** dan kompresi **BC7/DXT5** di Unity Import Settings.

---

## Bagian 5 — Rencana 4 Sprint Implementasi (Blueprint Eksekusi)

Urutan ini dirancang agar setiap akhir sprint langsung terasa peningkatannya ketika di-*playtest*:

| Sprint | Fokus Utama | Daftar Pekerjaan Inti | Gerbang Verifikasi (*Playtest Gate*) |
|---|---|---|---|
| **Sprint 1 (Fondasi Kesan Pertama)** | P0.1 – P0.4 | Audit & hapus HUD teks permanen; tambah *Guiding Wisp*; pasang *Foley* nyata + multi-stem audio; perbaiki pencahayaan malam + *Height Fog* + *Emissive* jendela; migrasi `.inputactions` + dukungan Gamepad & *Settings Menu* penuh + 3 slot save. | Game bisa dimainkan nyaman memakai Gamepad dari *Title Screen*; suasana malam pondok terasa hangat & atmosferik; HUD bersih saat jalan-jalan. |
| **Sprint 2 (Komba, Chemistry & Boss)** | P1.1 – P1.4 | Aktifkan *Elemental Reaction Matrix* (*Ignis+Venom*, *Cryo+Water*, *Vitalis+Pad*, *Slime Mutation*); tambah mekanik *Timed Parry* & *Breakable Weak Points*; integrasikan 3 *Biome Hazard*; implementasi 3 *Biome Boss*; bedakan 6 interaksi stasiun + *Auto-Refine*. | Pemain merasakan kepuasan menangkis serangan, meledakkan racun dengan api, membekukan air sungai untuk menyeberang, dan menaklukkan Boss tiap biom. |
| **Sprint 3 (Dunia Hidup & Dual Loop)** | P2.1 – P2.4 | Tambah 4 NPC berjadwal + *Priority-Queue Dialogue* (termasuk reaksi kalah/menang Boss); buka *Apothecary Shop Counter* dengan pelanggan & *haggling*; tambah cuaca dinamis (Hujan/Kabut/Blood Moon); tambah bukit/reruntuhan *sightlines*, kebun herba hibrida, dan *visual cottage upgrades*. | Siklus *"Pagi berburu -> Sore meracik & menanam -> Malam melayani pelanggan di konter"* berjalan mulus; penduduk desa terasa hidup bereaksi terhadap cuaca & aksi pemain. |
| **Sprint 4 (FTUE, Endgame & Polish)** | P3.1 – P3.3 | Rangkai 5 menit awal tanpa tembok teks (*FTUE Director*); tambah *Arcane Rumor Web* + *Mythic Recipe Morphs* + rekap *Victory Grade*; tambahkan *Photo Mode*, *Object Pooling* penuh, *LOD Groups*, & *Profiler pass* >= 60 FPS. | Penguji baru (*blind playtester*) paham main dalam 3 menit tanpa bertanya; tidak ada *frame stutter* di pertarungan besar; siap dipaketkan sebagai Demo / Vertical Slice publik. |

---

## Bagian 6 — Sumber & Referensi Riset Lintas-Genre

Seluruh prinsip pada roadmap ini diambil dari pembicaraan konferensi pengembang (GDC / CEDEC), postmortem resmi, serta analisis desain game yang terbukti berhasil:
1. **Eksplorasi & Interaksi Dunia:** Nintendo EPD (*The Legend of Zelda: Breath of the Wild* — GDC 2017 *"Breaking Conventions"*: *Chemistry Engine*, *Multiplicative Gameplay*, dan CEDEC *Triangle Rule* & *Sightlines*); Adam Robinson-Yu (*A Short Hike* — GDC 2020 *"Crafting A Tiny Open World"*); Mobius Digital (*Outer Wilds* — *Curiosity Loop & Knowledge-Based Progression*); Sucker Punch (*Ghost of Tsushima* — *Guiding Wind / Diegetic Navigation*).
2. **Desain Komba, Persiapan & Ekologi:** Ember Lab (*Kena: Bridge of Spirits*) & Andrew Shouldice (*Tunic*) — *Telegraphing* tegas, *Hitstop* presisi, & ritme *Parry*; Capcom (*Monster Hunter: World*) & CD Projekt Red (*The Witcher 3*) — *Hunt Preparation*, *Monster Ecology/Tracks*, *Toxicity*, & *Spatial Breakable Weak Points*.
3. **Narasi Reaktif & Dual-Loop Manajemen:** Supergiant Games / Greg Kasavin (*Hades* — GDC *Priority-Queue Narrative & Reactive Hub / Death-as-Narrative*); Mintrocket (*Dave the Diver*) & Massive Monster (*Cult of the Lamb*) — ritme *Exploration <-> Management Dual Loop* & otomasi bertahap; ConcernedApe (*Stardew Valley*) & Nintendo (*Animal Crossing*) — jadwal NPC & dampak mekanis-emosional cuaca; Monomi Park / Nick Popovich (*Slime Rancher* — GDC 2017 *"Preemptive Postmortem"* & *"Emergent Storytelling"*).
4. **Atmosfer, Game Feel & Alkimia Taktil:** Team Cherry (*Hollow Knight*) & Unknown Worlds (*Subnautica*) — *Environmental Storytelling*, *Biome Hazards*, & *Adaptive Music Stems*; Maddy Makes Games (*Celeste*) — *Game Feel*, aksesibilitas, & *input responsiveness*; Niceplay Games (*Potion Craft*), Gust (*Atelier Ryza*), Voracious Games (*Potionomics*), Digital Sun (*Moonlighter*), EasyGameStation (*Recettear*), MassHive Media (*Potion Permit*).
5. **Kesiapan Rilis Indie 3D:** Panduan optimasi & peluncuran *Steam Next Fest* untuk Unity URP (*SRP Batcher*, *Baked Mixed Lighting*, *Object Pooling*, *Input Device Glyph Swapping*, *Settings & FTUE First-10-Minutes Retention*).

---

## Bagian 7 — Log 6 Perubahan Core Gameplay & Eksperimen (Siap Porting ke Versi Blender)

Seluruh perubahan di bawah ini sudah diimplementasikan dan diverifikasi di workspace Pure-Code Komgraf (`D:\projectKomgraf\unity`), sekaligus disiapkan sebagai spesifikasi presisi agar mudah di-port ke repo proyek utama yang memakai aset `.blend`/`.fbx`:

### 7.1 Perbaikan Stack Solvent/Reagen & Konsumsi Bahan Habis Pakai
- **Akar Masalah Sebelumnya:** `AblutionOperator.Apply` menyalin semua tag dari *solvent* (termasuk tag `"Solvent"`) ke herba yang dicuci sehingga herba seperti *Emberleaf* muncul palsu di daftar *Owned Solvent*; UI stasiun membaca `GetSolventIndices()` mentah dengan label `(Slot #N)` tanpa tumpukan; serta pemilihan *Cauldron* tidak langsung me-reset indeks setelah penyeduhan.
- **Implementasi & Konstanta:**
  - `Scripts/Core/AlchemicalOperators.cs`: abaikan tag `"Solvent"` saat menyalin properti *solvent* di `AblutionOperator.Apply`.
  - `Scripts/Core/PlayerInventoryModel.cs`: tambahkan `IsIntrinsicSolventId` dan `SanitizeCorruptedSolventTags()`, kuantisasi kunci pengelompokan (*Coherence* per 5 poin, *Entropy* per 5 poin, *PhaseAngle* per 15 derajat, + `PreferredForm`), sehingga `BuildStackedGroups(requireSolvent: true/false)` menumpuk item identik menjadi satu baris `xN Name`.
  - `Scripts/Gameplay/AlchemySaveSystem.cs`: panggil `inv.SanitizeCorruptedSolventTags()` saat memuat save lama (`ApplySaveData`).
  - `Scripts/UI/WorkstationAndCauldronUi.cs`: render *solvent* bertumpuk (tanpa teks `(Slot #...)`), tampilkan jumlah sisa bahan setelah proses/seduh, serta bersihkan `_chosenReagentIndices` dan `_selectedCauldronBaseIdx = -1` begitu penyeduhan selesai agar stok benar-benar berkurang sampai `0`.
- **Porting ke Proyek Blender:** Cukup salin 4 file C# di atas (`AlchemicalOperators.cs`, `PlayerInventoryModel.cs`, `AlchemySaveSystem.cs`, `WorkstationAndCauldronUi.cs`) — nol ketergantungan ke aset mesh prosedural.

### 7.2 Rebalance Komba — Memaksa Loop Persiapan Ramuan Sebelum Duel
- **Akar Masalah Sebelumnya:** Kombo tongkat awal terlalu kuat dan armor monster rendah sehingga musuh bisa dikalahkan tanpa pernah meracik ramuan penguat (*Strength*/*Blade Coat*/*Flask*).
- **Implementasi & Tuning Konstanta:**
  - `Scripts/Gameplay/AlchemistWeaponController.cs`: turunkan *base melee combo* menjadi **`6.5f / 8.5f / 13.5f`** (diteruskan bersama `ArmorPenetration`), tambahkan umpan balik *"Weak Hit! Brew Strength / Coat / Flask!"* ketika memukul musuh ber-armor `>= 1.50f` tanpa *buff*, plus percikan emas saat serangan diperkuat ramuan.
  - `Scripts/Gameplay/PlayerStatusController.cs`: tambah properti `ArmorPenetration` dan perkuat efek buff: **`TitanStrength`** (`3.25x` Attack, `0.45` Pen), **`FeralSurge`** (`2.25x` Attack, `0.25` Pen), **`Ember Surge`** (`PyroBlast`: `1.85x` Attack, `0.20` Pen, `16s`), **`Thermal Surge`** (`ThermalShatter`: `2.20x` Attack, `0.35` Pen, `16s`), **`Frost Ward`** (`1.55x` Armor, `14s`).
  - `Scripts/Gameplay/EnemyCreatureAI.cs` & `Editor/AlchemyForestSceneBuilder.cs`: naikkan armor **`SporeSlime = 1.65f`** (HP `95`, DMG `18`), **`MireBeetle = 2.0f`** (HP `125`, DMG `22`), **`ShadowWolf = 1.75f`** (HP `145`, DMG `26`), pertahankan **`StoneGolem = 2.5f`** (HP `220`, DMG `34`), tambah *overload* `TakeMeleeDamage(..., float armorPenetration)`, serta percepat ritme serangan (`Wolf 1.05s`, `Slime/Beetle 1.35s`, `Golem 1.55s`).
  - `Scripts/Gameplay/AlchemyQuestController.cs` & `Scripts/UI/InventoryUi.cs`: perbarui deskripsi Chapter 2 & kartu staf (*6.5 / 8.5 / 13.5 Base DMG*).
- **Porting ke Proyek Blender:** Terapkan skrip gameplay di atas dan sesuaikan *serialized* `MaxHealth` / `ContactDamage` pada prefab/scene musuh `.fbx` sesuai tabel angka baru.

### 7.3 Perbaikan Kaki Melayang Saat Jalan + Efek Kontak Tanah
- **Akar Masalah Sebelumnya:** `CharacterController.skinWidth` default `0.08f` + spawn `y = 0.02f` + gerak pantul naik pada animasi `BakeAlchemistGait` dan `CharacterMotionJuice` mengangkat telapak sepatu di atas permukaan tanah.
- **Implementasi:**
  - `Editor/AlchemyForestSceneBuilder.cs`: atur `playerRoot.position.y = 0.0f` dan `cc.skinWidth = 0.015f`; tambahkan objek `AlchemistContactShadow` (material `M_Alchemist_ContactShadow` dengan `ParticleSoftGlow` radial alpha).
  - `Editor/ProceduralAnimationFactory.cs`: buat `Hips` turun sedikit saat fase ayunan kaki terbuka (`hy - bobAmp * 0.68f`) alih-alih melayang naik, dan kurangi sudut ungkit ujung kaki.
  - `Scripts/Gameplay/CharacterMotionJuice.cs`: ganti bob naik menjadi bob kompresi beban langkah (`-Mathf.Abs(nextSin) * 0.012f`), pasang *raycast* tanah ke bawah (`_smoothedGroundSnapY` ke `groundY - 0.003f`), kelola `AlchemistContactShadow` agar menempel rata mengikuti normal permukaan tanah, dan picu emisi debu/bunyi langkah kiri-kanan bergantian.
  - `Scripts/Gameplay/AlchemyVfxHelper.cs` & `GameFeelManager.cs`: tambahkan `GetContactShadowMaterial()`, `EmitFootstepDust(worldPos, moveDir, isSprint, isLand)` dengan percikan air di *Misty Creek*, dan `SpawnGroundRingRipple`.
- **Porting ke Proyek Blender:** Di karakter rig `.fbx` Blender, pastikan titik asal (*origin*) berada tepat di telapak bawah sepatu (`y = 0`), set `cc.skinWidth = 0.015f`, pasang `CharacterMotionJuice.cs` (yang men-*snap* visual root dan meng-update `AlchemistContactShadow`), dan sesuaikan kurva root/hips animasi jalan Blender agar turun saat *passing stride* daripada naik di udara.

### 7.4 Sweet Spot Dinamis & Jarum Ping-Pong pada Pre-Processing
- **Akar Masalah Sebelumnya:** *Sweet spot* ritual statis di posisi yang sama setiap kali proses dan jarum berhenti/mentok ketika menyentuh ujung kanan bar.
- **Implementasi (`Scripts/Core/RitualTimingGauge.cs` & `Scripts/UI/WorkstationAndCauldronUi.cs`):**
  - Bangun kelas murni `RitualTimingGaugeState` dengan 4 zona (`Coarse`, `SweetSpot`, `Bullseye`, `OverProcessed`) beserta `ResetAndRollTarget` (mengacak pusat & kecepatan *sweet spot* per stasiun), `BeginHoldSweep`, `Tick(dt)` (jarum memantul mulus `[0..1]` ke kanan-kiri dan menghitung `BounceCount`, sementara zona *sweet spot* ikut bergeser/memantul lembut dengan inti *Gold Bullseye* di tengah), serta `Evaluate` & `ApplyEvaluationBonuses` yang memberi atribut dinamis (`PerfectRefined` / `MasterRefined` / `LongDuration` / `VolatileOvercharge`).
  - UI memperbarui `RectTransform` untuk `_sweetSpotBandRt`, `_bullseyeCoreRt`, dan `_sweetSpotBadgeRt` secara *real-time* tiap *frame* saat menahan tombol proses.
- **Porting ke Proyek Blender:** Murni logika C# + UI; salin `RitualTimingGauge.cs` dan bagian gauge di `WorkstationAndCauldronUi.cs`.

### 7.5 Menonjolkan Alat *Crystallizer Press* (Pencetak Bentuk Ramuan)
- **Mengapa Penting:** *Crystallizer Press* menentukan `DeliveryForm` ramuan (*Drink*, *ThrowSplash*, *GasCloud*, *StickyPool*, *ClusterBomb*, *ToolCoat*), namun sebelumnya tersembunyi di sudut dalam pondok dengan bentuk prop datar.
- **Implementasi:**
  - `Scripts/Procedural/ProceduralPropFactory.cs`: rombak `BuildCrystallizerPress` menjadi altar oktagonal obsidian + cincin kuningan, empat cakar penahan, lengkung ganda, roda atas, kristal inti besar (`CrystalCorePivot`), dan 3 pecahan pengorbit (`OrbitShardsPivot`).
  - `Scripts/Gameplay/CrystallizerHeroFx.cs`: animasikan rotasi berlawanan kristal inti & pecahan pengorbit, nyalakan mandala lantai (`GroundRingAura`), `CrystallizerHeroLight`, partikel kilau, dan *preview tint* dinamis sesuai `DeliveryForm` yang dipilih (`SetPreviewFormTint`).
  - `Editor/AlchemyForestSceneBuilder.cs`: pindahkan `Station_Crystallization` ke halaman depan kanan (`(4.20f, 0.0f, -1.85f)`, menghadap pemain `-128°`), sambungkan `Path_Crystallizer`, serta tambahkan `CrystallizerFloorMandala` dan `CrystallizerHeroLight`.
  - `Scripts/UI/AlchemyHudPresenter.cs` & `WorkstationAndCauldronUi.cs`: tambah penanda kompas `PRESS`, tema panel cyan-emas eksklusif untuk *Crystallizer Press*, serta kartu pilihan `DeliveryForm` 2 baris dengan penjelasan efek masing-masing bentuk.
- **Porting ke Proyek Blender:** Di proyek Blender, pindahkan prefab `Station_Crystallization` ke halaman depan (`(4.20, 0, -1.85)`), buat *empty child* `CrystalCorePivot` & `OrbitShardsPivot` pada model `.blend` agar `CrystallizerHeroFx.cs` dapat memutar kristal secara otomatis, lalu tempel `CrystallizerHeroFx` dan kompas `PRESS`.

### 7.6 Overhaul Mekanik Lemparan + Eksperimen Reaksi Lintas-Elemen
- **Akar Masalah Sebelumnya:** Jarak lemparan terlalu pendek, kamera tetap lebar saat membidik sehingga sulit memperkirakan titik jatuh, klik kiri saat membidik berisiko memicu ayunan tongkat, dan belum ada pembatalan bersih.
- **Implementasi & Eksperimen:**
  - `Scripts/Gameplay/PlayerAlchemistController.cs`: perluas jangkauan **`MinThrowRange = 1.8f`** hingga **`MaxThrowRange = 24.0f`**, arahkan bidikan tepat ke pusat layar (`(0.5, 0.5)`), aktifkan magnetisme ringan ke musuh yang di-*lock*, tampilkan lengkung parabola & cincin dampak yang berhenti di halangan pertama (`_effectiveAimImpactPoint`) lengkap dengan jumlah target dalam radius ledak (`AimedEnemyCount`), kecepatan gerak `0.78x` saat membidik, tombol **`[Q]` batal** tanpa membuang ramuan, dan tombol cepat **`[R] + [LMB]` lempar langsung** tanpa mengayunkan tongkat.
  - `Scripts/Gameplay/ThirdPersonOrbitCamera.cs`: aktifkan mode kamera bahu *over-the-shoulder* saat `IsAimingThrow` (FOV `45.5f`, offset bahu `0.68f`, batas jarak `3.35f`, pitch luar ruangan `-18..56`).
  - `Scripts/UI/AlchemyHudPresenter.cs`: reticle bidik tepat di tengah `(0.5, 0.5)` yang membesar dan menyala emas saat musuh berada di area ledak, serta tombol **`[H]` toggle** panel petunjuk (`HudHintsCard`).
  - `Scripts/Gameplay/AlchemicalGroundZone.cs` & `BezierPotionProjectile.cs`: tambahkan efek riak cincin saat pecah (`SpawnGroundRingRipple`) serta eksperimen **Reaksi Berantai Lintas-Elemen** antar zona tanah (`Ignis + Venom/GasCloud -> IGNITION CHAIN!`, `Ignis <-> Cryo -> STEAM SHOCK!`).
- **Porting ke Proyek Blender:** Salin `PlayerAlchemistController.cs`, `ThirdPersonOrbitCamera.cs`, `AlchemicalGroundZone.cs`, `BezierPotionProjectile.cs`, dan `AlchemyHudPresenter.cs`; seluruhnya kompatibel penuh dengan model karakter dan arena proyek Blender.
