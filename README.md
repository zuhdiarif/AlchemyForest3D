# AlchemyForest3D

Proyek Akhir Mata Kuliah **Komputer Grafis** — Program Studi Teknik Informatika, Fakultas Ilmu Komputer, Universitas Brawijaya (2026).

Game petualangan & alkimia 3D bergaya *stylized low-poly* di mana seluruh aset geometri, *rig* karakter, animasi skeletal, tekstur prosedural, material, dan 12 shader URP HLSL dibangun dari kode C# & HLSL.

## Tim Pembuat

- **Zuhdi Arif Azizi** (`245150207111095`)
- **Jason Manuel** (`245150201111050`)
- **Joshua Nathanael Purba** (`245150201111001`)
- **Dosen Pengampu:** Agi Putra Kharisma, S.T., M.T.

---

## 1. Cara Langsung Main (Tanpa Unity)

1. Buka halaman **GitHub Releases** repository ini, lalu unduh `AlchemyForest3D_Win64.zip`.
2. **Ekstrak seluruh isi ZIP** ke satu folder (pastikan folder `AlchemyForest3D_Data`, `UnityPlayer.dll`, dan `MonoBleedingEdge` berada di sebelah `AlchemyForest3D.exe`).
3. Jalankan `AlchemyForest3D.exe`. Jika muncul peringatan **Windows SmartScreen** (*Windows protected your PC*), klik **More info** -> **Run anyway**.

### Kontrol Utama

- **W / A / S / D** (+ **Shift**): Bergerak / Sprint
- **Mouse**: Arahkan kamera orbit 3D (`Left Alt` untuk toggle kursor bebas)
- **Left Click (LMB)**: Serang dengan *Staff-Blade* (kombo 3-hit)
- **Ctrl / C**: *Arcane Dash*
- **Middle Click / V**: *Lock-On* target musuh
- **1 – 8 / Scroll Wheel**: Pilih slot *Potion Belt*
- **F**: Minum ramuan (*Drink*) / Lapisi senjata (*Tool Coat*)
- **Hold RMB atau Hold R**: Bidik lemparan ramuan (*LMB* saat Hold R untuk lempar cepat ke tengah layar; **Q** untuk batal)
- **E**: Interaksi (pintu pondok, panen herba, tambang bijih, 6 Stasiun Pre-Processing, Cauldron, Pedagang Karavan, tidur)
- **I / B**: Buka Tas (*Bag & Equipment*)
- **G**: Buka *Grimoire* & Resep Alkimia
- **H**: Tampilkan / sembunyikan panduan kontrol HUD
- **Esc**: Pause Menu, Audio/Kamera, Save Game, & tombol **Credits** (juga tersedia langsung di *Title Screen*)

---

## 2. Cara Membuka & Mengembangkan di Unity

1. Install **Unity Hub** dan **Unity Editor `6000.3.29f1`** (URP `17.3.0`).
2. Clone repository ini atau ekstrak `AlchemyForest3D_SourceProject.zip`:
   ```bash
   git clone https://github.com/zuhdiarif/AlchemyForest3D.git
   ```
3. Buka **Unity Hub** -> klik **Add** -> **Add project from disk** -> pilih folder `unity/` di dalam repository ini.
   - Folder `unity/Library/` tidak disertakan di Git agar repo tetap ringan; Unity akan meng-generate ulang secara otomatis saat proyek pertama kali dibuka.
4. Di dalam Unity Editor, buka scene `Assets/Scenes/AlchemyForest.unity`, lalu tekan **Play**.

---

## 3. Struktur Proyek

- `unity/Assets/` — Script C# (`Core`, `Data`, `Gameplay`, `Procedural`, `UI`, `Editor`, `Tests/EditMode`), 12 Custom URP HLSL Shaders, 42 procedural prefabs, 38 skeletal animation clips, dan scene `AlchemyForest.unity`.
- `unity/Packages/` & `unity/ProjectSettings/` — Manifest dependensi URP/InputSystem/Cinemachine/TestFramework dan konfigurasi Unity 6.
- `tools/scan_rules.py` — Pemindai kepatuhan aturan kode (0 komentar pada `.cs`/`.shader`/`.py`, karakter UI TMP-safe, dan 0 aset Blender).
- `docs/` — Dokumentasi akademik & roadmap pengembangan:
  - [LAPORAN_PROYEK_AKHIR_KOMGRAF.md](docs/LAPORAN_PROYEK_AKHIR_KOMGRAF.md)
  - [Laporan_Proyek_Akhir_Komgraf_AlchemyForest3D.pdf](docs/Laporan_Proyek_Akhir_Komgraf_AlchemyForest3D.pdf)
  - [Laporan_Proyek_Akhir_Komgraf_AlchemyForest3D.docx](docs/Laporan_Proyek_Akhir_Komgraf_AlchemyForest3D.docx)
  - [GAME_POLISH_AND_FEATURE_ROADMAP.md](docs/GAME_POLISH_AND_FEATURE_ROADMAP.md)

---

## 4. Perintah Verifikasi Developer (CLI)

Jalankan dari root repository (`D:\projectKomgraf` atau folder clone):

- **Pemindaian aturan kode & aset:**
  ```bash
  python tools/scan_rules.py
  ```
- **EditMode Unit Tests (63 tests):**
  ```bash
  Unity.exe -batchmode -nographics -projectPath unity -runTests -testPlatform EditMode -testResults unity/Logs/editmode_results.xml
  ```
- **Visual & Integrity Audit (jangan gunakan `-nographics`):**
  ```bash
  Unity.exe -batchmode -quit -projectPath unity -executeMethod AlchemyVisualVerifier.RunVisualAudit
  ```
- **Build Standalone Windows 64-bit (jangan gunakan `-nographics`):**
  ```bash
  Unity.exe -batchmode -quit -projectPath unity -executeMethod AlchemyForestSceneBuilder.BuildWindowsPlayer
  ```
