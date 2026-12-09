# 佈建與部署指南（Deployment Guide）

> SimpleSuperBIN 從開發機建置 Release 後，佈建到最終機台的完整步驟與注意事項。
> 更新日期：2026-12-09。

## 1. 前置：建置 Release 版

1. 在 Visual Studio 把方案組態從 `Debug` 切到 `Release`，平台確認是 `x64`。
2. 選單「建置 → 建置方案」（`Ctrl+Shift+B`），輸出視窗確認 `0 Error`。
3. 產出位置：`SimpleSuperBIN_472\bin\x64\Release\`。

> ⚠️ 建置前務必關閉執行中的 `SimpleSuperbIN_472`。若程式仍在背景執行，會鎖住
> `bin\x64\Release\` 內的 DLL，出現「file is being used by another process」而建置失敗。

## 2. 要複製的程式檔

來源目錄：`...\SimpleSuperBIN_472\bin\x64\Release\`

整包複製以下內容（Release 輸出**不含** `Files\`，正好符合「不帶開發機測試資料」）：

| 項目 | 內容 |
|---|---|
| `SimpleSuperbIN_472.exe` + `SimpleSuperbIN_472.exe.config` | 主程式與組態 |
| 同層所有 `*.dll` | 主程式依賴：ACS.SPiiPlusNET、Basler.Pylon、OpenCvSharp、System.Data.SQLite、Newtonsoft.Json、OxyPlot、Intel.RealSense、realsense2、SciCamSDK 等，以及各 `Win_*_DLL.dll`（ACS、Laser、BeamView、EnergyMax、IO、Vision、RealSense、RemoteControl、Serial、SuperBBase、DXFConverter） |
| `DLL\` 子資料夾 | `OPTController.dll`、`DLL\x64\OpenCvSharpExtern.dll`、`DLL\x64\opencv_videoio_ffmpeg4130_64.dll` |
| `x64\` 子資料夾 | `SQLite.Interop.dll`（必備） |
| `x86\` 子資料夾 | `SQLite.Interop.dll` |
| 選用 `*.pdb` | 需要錯誤行號時才帶 |

> 佈建時**只放 x64 版**（`bin\x64\...`），不用 x86 版。

## 3. 機台目標資料夾結構

```
C:\安裝資料夾\
├── SimpleSuperbIN_472.exe
├── SimpleSuperbIN_472.exe.config
├── (所有 DLL、選用 pdb)
├── DLL\        ← OPTController.dll、x64\OpenCvSharpExtern.dll、opencv_videoio_ffmpeg4130_64.dll
├── x64\        ← SQLite.Interop.dll
├── x86\        ← SQLite.Interop.dll
├── Files\      ← 機台專屬資料（見第 4 節）
└── Logs\       ← 執行期自動建立
```

## 4. `Files\`：機台專屬資料（絕不可用開發機測試資料）

程式啟動會讀 `Files\*.ini` 決定哪些設備功能可用；檔案不存在 = 該設備不啟用，程式**不會自建**這些 ini。因此 `Files\` 必須在機台準備好。

| 檔案 | 來源 | 說明 |
|---|---|---|
| `superbcon.dat` | 機台既有，或從舊機台複製 | 帳號、軸位置、LaserOffset 資料庫 |
| `LaserControl.ini`、`IOCard.ini`、`BeamView.ini`、`EnergyMax.ini`、`OPT.ini`、`Vision.ini`、`Basler.ini`、`PressureMeter.ini`、`DXF.ini`、`BeamViewProfile.ini`、`StartupFeatureSelection.ini` | 機台既有 | 各設備 IP／Port／型號等設定 |
| `Files\Recipes\` | 機台既有 | `Initialize.xaml`、`AutoRun.xaml`、`BeamView.xaml` 等 |

- **既有機台升級**：保留機台原本的 `Files\`，只覆蓋程式檔（exe／DLL）。
- **全新機台**：`Files\` 從舊機台整包複製（帳號、軸位置、設備設定都在裡面），再逐項確認設備設定與這台機台相符。
- **不可**從開發機 `bin\x64\Debug\Files\` 複製——那是測試資料（測試帳號、測試 Recipe、測試 ini）。

## 5. 環境與驅動（機台需先裝好）

- .NET Framework 4.7.2（含）以上。
- ACS SPiiPlus 驅動（軸控）。
- Basler Pylon（相機）。
- SciCamSDK／SciCamera（雷射相機，如有使用）。
- Intel RealSense 驅動（深度相機，如有使用）。
- 執行時通常需以「系統管理員」身分執行（硬體／驅動存取）。

## 6. 佈建與驗證順序

1. 建立機台資料夾，複製程式檔（第 2 節）。
2. 放入／保留機台的 `Files\`（第 4 節）。
3. 以系統管理員身分啟動 `SimpleSuperbIN_472.exe`。
4. 驗證：登入 → 軸位置讀值正常 → 各設備連線（Laser／BeamView／EnergyMax／IO／Vision）→ 選 Recipe → AUTO RUN 實測。

## 7. robocopy 指令（在開發機執行）

```powershell
$src = "C:\cs_projects\SimpleSuperBIN_20261204\SimpleSuperBIN\SimpleSuperBIN_472\bin\x64\Release"
$dst = "\\機台IP或磁碟\目標資料夾"   # 或先複製到本機暫存再搬
robocopy $src $dst /E /XD Files /NFL /NDL /NP
```

`/XD Files` 會排除 `Files\`，確保機台專屬資料不會被覆蓋。

## 8. 常見問題

| 問題 | 原因與處理 |
|---|---|
| 建置時「file is being used by another process」 | 有 `SimpleSuperbIN_472` 程式／偵錯工作階段未關閉。停止偵錯（■）或結束該程序後重試。 |
| 機台上設備全部不啟用 | `Files\*.ini` 不存在。程式不自建 ini，需從舊機台複製 `Files\`。 |
| 啟動缺 `SQLite.Interop.dll` 錯誤 | `x64\`、`x86\` 子資料夾沒複製完整。 |
| 登入後軸位置、LaserOffset 不對 | `Files\superbcon.dat` 被開發機測試資料覆蓋。應保留機台原檔。 |

## 9. 版本管理提醒

- 每次修改程式後，commit 與 push 由使用者自行輸入。
- 佈建前檢查工作目錄與 commit 是否一致（`git status -sb`、`git diff --stat`）。
