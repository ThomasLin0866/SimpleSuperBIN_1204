# 佈建與部署指南（Deployment Guide）

> SimpleSuperBIN 從開發機建置 Release 後，佈建到最終機台的完整步驟與注意事項。
> 更新日期：2026-12-16。

---

## ⚠️ 重要提醒：ini 內的外部程式路徑與 Release 資料夾位置無關

**換路徑不會自動修正 ini 內容。** `Files\*.ini` 內指向**外部程式**的絕對路徑，
必須在新機台上自行確認／修改，否則設備會連不到外部程式：

| ini 設定 | 指向 | 需確認 |
|---|---|---|
| `Files\BeamView.ini` → `BeamViewAppPath` | BeamView.exe 安裝路徑 | 依機台實際路徑修改 |
| `LaserConf.ini`（exe 同層）→ `[SYS] APP_PATH` | SuperbCON.exe 安裝路徑 | 依機台實際路徑修改 |

---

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
| 同層所有 `Win_*.exe`（及其 `.config`） | `Win_ACSController_472.exe`、`Win_BeamView_DLL.exe`、`Win_EnergyMax_DLL.exe`、`Win_LaserControl.exe`、`Win_SuperBBase_472.exe`，也是依賴，不可漏 |
| 同層所有 `*.dll` | 主程式依賴：ACS.SPiiPlusNET、Basler.Pylon、OpenCvSharp、System.Data.SQLite、Newtonsoft.Json、OxyPlot、Intel.RealSense、realsense2、SciCamSDK 等，以及各 `Win_*_DLL.dll`（ACS、Laser、BeamView、EnergyMax、IO、Vision、RealSense、RemoteControl、Serial、SuperBBase、DXFConverter） |
| `DLL\` 子資料夾 | `OPTController.dll`、`DLL\x64\OpenCvSharpExtern.dll`、`DLL\x64\opencv_videoio_ffmpeg4130_64.dll` |
| `x64\` 子資料夾 | `SQLite.Interop.dll`（必備） |
| `x86\` 子資料夾 | `SQLite.Interop.dll` |
| 選用 `*.pdb` | 需要錯誤行號時才帶 |

> 佈建時**只放 x64 版**（`bin\x64\...`），不用 x86 版。

> **➕ 補充（實際 Release 輸出）**：`OpenCvSharpExtern.dll`、`opencv_videoio_ffmpeg4130_64.dll` 在根目錄與 `DLL\x64\` **兩處都有**；`SciCamSDK.dll`（PostBuild 從 `DLL\` 移到根目錄）、`SciCamera.Net.dll` 也在根目錄。「同層所有 `*.dll`」已涵蓋，整包複製即可，勿漏 `SciCamSDK.dll`。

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
├── supports\   ← *.pfc（機台專屬，見第 4 節）
└── Logs\       ← 執行期自動建立（另 LogMessageControl 可能寫入 Files\ 或 Files\Logs\）
```

> **➕ 補充**：Release 根目錄另有 `OpenCvSharpExtern.dll`、`opencv_videoio_ffmpeg4130_64.dll`、`SciCamSDK.dll`、`SciCamera.Net.dll`（與 `DLL\x64\` 重複出現），整包複製即可。

### 3.1 路徑解析基準：一律以 exe 同層為準（可任意換路徑）

程式所有執行期資源都**以 exe 所在資料夾為基準**解析（`AppDomain.CurrentDomain.BaseDirectory`），
不依賴硬編碼絕對路徑、也不依賴「目前工作目錄」（`Directory.GetCurrentDirectory()` 於程式碼中**無使用**）。

| 資源 | 解析方式 | 實際位置 |
|---|---|---|
| `Files\*.ini`、`Files\superbcon.dat` | `BaseDirectory\Files`（`IniAppConfiguration.cs` L17/L66） | exe 同層的 `Files\` |
| `Files\Recipes\*.xaml` | `BaseDirectory\Files\Recipes`（`MainWindowViewModel.cs` L1365/L3238 等） | exe 同層的 `Files\Recipes\` |
| `supports\*.pfc` | `BaseDirectory\supports`（L2723/L4861） | exe 同層的 `supports\` |
| `Logs\` | `BaseDirectory\Logs`（L1699、`RecipeTrace.cs` L32） | exe 同層的 `Logs\` |

> ✅ 因此 Release 資料夾搬到**任意路徑**（例：正式機 `C:\work\...\bin\x64\Release`）皆可執行，
> 只要 `Files\`、`supports\` 保持在 **exe 的兄弟資料夾**、且整包 DLL/`DLL\`/`x64\`/`x86\` 一起搬，
> 不會因「換路徑」本身產生錯誤。

## 4. `Files\`：機台專屬資料（絕不可用開發機測試資料）

程式啟動會讀 `Files\*.ini` 決定哪些設備功能可用；檔案不存在 = 該設備不啟用，程式**不會自建**這些 ini。因此 `Files\` 必須在機台準備好。

| 檔案 | 來源 | 說明 |
|---|---|---|
| `superbcon.dat` | 機台既有，或從舊機台複製 | 帳號、軸位置、LaserOffset 資料庫 |
| `LaserControl.ini`、`IOCard.ini`、`BeamView.ini`、`EnergyMax.ini`、`OPT.ini`、`Vision.ini`、`Basler.ini`、`PressureMeter.ini`、`DXF.ini`、`BeamViewProfile.ini`、`StartupFeatureSelection.ini` | 機台既有 | 各設備 IP／Port／型號等設定 |
| `Files\Recipes\` | 機台既有 | `Initialize.xaml`、`AutoRun.xaml`、`BeamView.xaml` 等，以及 `*.rcp`（含 `PowerMeter.rcp`，啟動時掃描載入） |
| `Files\dxfTemps\` | 執行期使用 | DXF 暫存，需可寫入 |
| `supports\`（位於安裝資料夾，**不在 `Files\` 內**） | 機台既有，從舊機台保留 | `*.pfc` 檔；Release 輸出不含此資料夾，缺少則 PFC 清單為空、雷射設定的 `PfcFile` 載入失敗 |
| `MotionData.ini` | 機台既有 | **軸控必備**：`[STAGECONTROL] Simulator/IPAddress/Port`（ACS 連線，缺 key 預設 `10.0.0.100:701`）與至少一組 `[AxisData*]`；缺軸資料會使 Motion 初始化例外 |
| `RemoteControl.ini`、`PowerMeter.ini` | 機台既有 | 程式有引用（啟動功能清單），Debug 範本未附；是否必備依機台功能確認 |
| `REMOTECONTROL.ini`（**全大寫**，位於 `Files\`） | 機台既有 | **➕** EKSPLA 雷射（NLL468／NT230）讀的是這個檔（不是 `RemoteControl.ini`）；USB/RS232 原生連線必備 |

> `StartupFeatureSelection.ini` 格式為 `檔名=1`／`true` 啟用，其他值停用。檔案裡沒列的功能保留預設：**MainList 的 8 個主要 ini 存在即啟用**（`BeamView.ini`／`EnergyMax.ini`／`Vision.ini`／`IOCard.ini`／`MotionData.ini`／`LaserControl.ini`／`RemoteControl.ini`／`DXF.ini`）；其餘 ini 屬 **PlusInList，存在但預設不啟用**。明確寫 `=0` 才關閉；ini 檔本身不存在的功能一律停用。
> **全新機台第一次啟動必須用 Admin 登入**並存一次啟動選項；若此檔不存在，Engineer／Operator 按「預設啟動」會被擋下（「找不到 StartupFeatureSelection.ini」），無法進入。

> **➕ 補充（RemoteControl 設定檔在 exe 同層，不在 `Files\`）**：
> - `LaserConf.ini`：`[SYS] APP_PATH`＝`SuperbCON.exe` 完整路徑（預設 `C:\SuperbCON\SuperbCON 1.9.51.1\SuperbCON.exe`）、`[ACS] ACS_IP`（預設 `10.0.0.100`）／`ACS_PORT`（預設 `701`）／`ACS_MOD_BUFFER`、`[LASER]`／`[SYS]` 命令範本。**不存在會自動產生預設值**（路徑恐不符機台）。**正式機請從舊機台 exe 同層複製此檔，不要讓程式自建。**
> - `SettingConf.ini`：量測設定（LASER_ID、StageSpeed、Power、PRR…），不存在自動產生；正式機同樣從舊機台 exe 同層複製。
> - `RemoteControl.ini`（混合大小寫）其實只是**啟動功能旗標**（`FeatureRemoteControl`，靠檔案存在與否決定啟用），本身不是被讀取設定的檔。
> - `LaserControl.ini`：`DeviceModel` 只能 `Default`／`EKSPLA_NLL468`／`NLL497`；`ConnectionType`＝0(USB)／1(RS232)／2(HTTP)。

- **既有機台升級**：保留機台原本的 `Files\`，只覆蓋程式檔（exe／DLL）。
- **全新機台**：`Files\` 從舊機台整包複製（帳號、軸位置、設備設定都在裡面），再逐項確認設備設定與這台機台相符。
- **不可**從開發機 `bin\x64\Debug\Files\` 複製——那是測試資料（測試帳號、測試 Recipe、測試 ini）。

## 5. 環境與驅動（機台需先裝好）

- .NET Framework 4.8（含）以上（csproj 目標為 v4.8）。
- ACS SPiiPlus 驅動（軸控）。
- Basler Pylon（相機）。
- SciCamSDK／SciCamera（雷射相機，如有使用）。
- Intel RealSense 驅動（深度相機，如有使用）。
- 執行時通常需以「系統管理員」身分執行（硬體／驅動存取）。
- 程式為 x64（`PlatformTarget=x64`），ACS、Pylon、SciCamSDK、RealSense、OpenCV 等原生驅動／DLL 必須是 **64 位元版**。
- 安裝資料夾必須**可寫入**（`Logs\`、`Files\`、`Files\dxfTemps\`、exe 同層截圖 `Image-*.png` 都會寫入）；避免裝在 `C:\Program Files`（UAC 虛擬化／寫入失敗）。
- 機台本機需有 RemoteControl／PowerMeter 服務可連 `127.0.0.1`（程式以 loopback 連線），防火牆不可擋。
- `Vision.ini [LightControl] IPAddress`（缺 key 時預設 `192.168.1.20`）所在網段，本機需可連到光源控制器。
- `App.config` 含 bindingRedirect（如 `Microsoft.Bcl.AsyncInterfaces` 10.0.0.5）；升級時覆蓋同名 DLL，勿混留舊版。
- **➕ 補充**：RemoteControl 需外部程式 `SuperbCON.exe`（superbcon2.0）已安裝且 `LaserConf.ini [SYS] APP_PATH` 指向正確；連線走 loopback TCP **port 23**。
- **➕ 補充**：EKSPLA 雷射若走原生連線（`ConnectionType`=0 USB／1 RS232），需原生檔 `REMOTECONTROL.DLL`＋`REMOTECONTROL.CSV`（**Release 輸出不含**，在開發機 `Win_LaserControl\Win_LaserControl\CEKSPLA\` 下），手動放 exe 同層。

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

> ✅ **`supports\` 不用複製、也不用排除**：Release 輸出本來就不含 `supports\`，robocopy（`/E`）不會碰到它。升級時機台上原有的 `supports\*.pfc`（Energy→Attenuator 換算曲線，機台專屬校正資料）會原封不動保留；**勿試圖從開發機複製**（開發機沒有正式機台值）。若機台上 `supports\` 缺檔，Recipe 頁改 Energy 時 Attenuator 會以紅字顯示 0（PFC 未載入）。

> ⚠️ **指令不可改成 `/MIR` 或加 `/PURGE`。** 這兩個參數會刪除目的資料夾中「來源沒有」的檔案。機台 exe 同層有幾個程式第一次執行時自動產生的設定檔（`LaserConf.ini`、`SettingConf.ini`，內含 `SuperbCON.exe` 路徑、ACS IP 等機台設定），Release 輸出沒有它們；用 `/MIR` 或 `/PURGE` 會把它們刪掉，下次啟動被重建成預設值，路徑恐不符機台。照上面的指令（只用 `/E`）不會動到這些檔案。

## 8. 常見問題

| 問題 | 原因與處理 |
|---|---|
| 建置時「file is being used by another process」 | 有 `SimpleSuperbIN_472` 程式／偵錯工作階段未關閉。停止偵錯（■）或結束該程序後重試。 |
| 機台上設備全部不啟用 | `Files\*.ini` 不存在。程式不自建 ini，需從舊機台複製 `Files\`。 |
| 啟動缺 `SQLite.Interop.dll` 錯誤 | `x64\`、`x86\` 子資料夾沒複製完整。 |
| 登入後軸位置、LaserOffset 不對 | `Files\superbcon.dat` 被開發機測試資料覆蓋。應保留機台原檔。 |
| 點 Recipe 頁「S 型／U 型蛇行箭頭」→ 整個程式退出（`ArgumentOutOfRangeException: index`，在 `TransferLaserEnergyToAttenuator`） | 正式機 `supports\*.pfc` 缺檔、或雷射設定 `PfcFile` 為空，導致 **Recipe 頁自己那份** PFC 換算資料為空；舊版對空資料取 `points[0]` 拋例外（啟動 log 不記例外，只有 MessageBox）。已於 `74a2e1a` 修復：改回傳 0 並以紅字顯示 Attenuator。**會退出代表跑的是舊 binary**，重新建置 Release 佈署並確認 `supports\*.pfc` 存在。 |

## 9. 既有機台升級檢核清單

### 9.1 安裝前（舊電腦）
- [ ] .NET Framework 4.8 已安裝；OS 為 64 位元。
- [ ] ACS SPiiPlus 驅動、Basler Pylon、SciCamSDK、RealSense 驅動（有用到者）已安裝。
- [ ] 以系統管理員身分執行；記下舊程式資料夾、捷徑、開機自啟動項。
- [ ] 記下 BeamView.exe、EnergyMax、PowerMeter 等外部程式的實際完整路徑（寫在 `Files\*.ini`，新版不會自動修正）。
- [ ] 網卡 IP／防火牆與雷射、ACS、BeamView 連線一致。PATH 不需改（DLL 以 exe 相對路徑載入）。
- [ ] 完整備份舊資料夾，特別是 `Files\`（`superbcon.dat`、`Recipes\`、所有 `*.ini`）與 `Logs\`，以及 **exe 同層的 `LaserConf.ini`、`SettingConf.ini`**（不在 `Files\` 內，容易漏）。

### 9.2 複製檔案
- [ ] 關閉舊程式，確認無殘留 `SimpleSuperbIN_472`／BeamView process。
- [ ] 以第 7 節 robocopy（`/XD Files`）整包複製，不要按副檔名挑檔。`/E` 不會刪舊版多餘的檔，複製後檢查目的資料夾有無舊版 DLL 殘留。
- [ ] `supports\`（`*.pfc`）保留舊機台原檔，確認存在（Release 輸出不含此資料夾）。缺檔時 Recipe 頁 Energy→Attenuator 換算為空：舊版 binary（`74a2e1a` 之前）點「S 型／U 型蛇行箭頭」會直接 crash（`ArgumentOutOfRangeException: index`）；新版改紅字顯示 0，不會退出。
- [ ] 確認安裝資料夾可寫入（非 `C:\Program Files`）。
- [ ] 確認 exe、`*.dll`、`Win_*.exe`、`DLL\`、`x64\`、`x86\` 皆在；不可複製開發機 `Debug\Files\`。

### 9.3 啟動前 ini 檢查
- [ ] `Files\` 沿用機台原檔；`Recipes\` 有 `Initialize.xaml`、`AutoRun.xaml`、`BeamView.xaml`。
- [ ] `StartupFeatureSelection.ini`：要啟用的功能為 `=1`（開發機版全為 0，勿套用）；對應 ini 必須存在；全新機台第一次須用 Admin 登入存設定。
- [ ] `MotionData.ini`：`[STAGECONTROL] Simulator=0`、`IPAddress`／`Port` 與 ACS 控制器一致（缺 key 預設 `10.0.0.100:701`，連不上時每 10 秒重試、最多 999 次）；各 `[AxisData*]` 的 `No`、`Velocity`、`Acceleration`、`Deceleration`、`Kill_Deceleration`、`Jerk`、`P0`、`P1`、`IsInverse`、`Home_BufferIndex` 與機台一致。
- [ ] `BeamView.ini`：`IsUse=1`；`BeamViewAppPath` **不可空白**（空白 → 自動連線被跳過 → 20801，見 T14）；`HWDevice`／`Port` 與 BeamView.exe 一致；`IPAddress` key 無作用（見 T17）。
- [ ] `BeamViewProfile.ini`：`[Profile]` 節的 `PeakX/PeakY/XProfile/YProfile/ImageName`（`ImageName` 預設 `Default.PNG`，圖檔位於 `Files\`）與圖檔存在；檔名可由 `BeamView.ini` → `[BeamView] ProfileName` 指定（預設 `BeamViewProfile.ini`）。讀取於 `Win_BeamView_DLL`（`BeamViewUserControlModel.cs` L55-80）。
- [ ] `EnergyMax.ini`：`HWDevice`(COM)、`BaudRate`、`Parity`、`DataBits`、`StopBits`、`ConnectionType`、`EnergyMaxAppPath`、`PollingMode/Command`。
- [ ] `LaserControl.ini`：`Module`、`DeviceModel`、`HWDevice`(IP)、`Port`、`ConnectionType`、`PowerMeterAppPath`、`EKSPLAThirdPartyAppPath`。
- [ ] `IOCard.ini`：`BoardName`／`BoardIndex` 與各 `[DIPORTn]/[DOPORTn]`（不可是開發機 `DemoDevice`）。
- [ ] `Vision.ini`、`OPT.ini`、`Basler.ini`：相機型號、`LightControl IPAddress` 與機台一致。
- [ ] `DXF.ini`、`PressureMeter.ini`、`RemoteControl.ini`：存在且與機台一致。
- [ ] 注意：啟動時程式會把 `BeamView.ini`／`EnergyMax.ini` 的 `IsUse` 強制寫成 1（正常行為）。
- [ ] `Recipes\*.xaml` 的 T1 位置（例如 X=7200）依機台實測修改。
- [ ] **➕ RemoteControl**：`LaserConf.ini`、`SettingConf.ini`（exe 同層，**新資料夾須從舊機台複製過來**，不可讓程式自建）存在且 `[SYS] APP_PATH` 指向已安裝的 `SuperbCON.exe`；`RemoteControl.ini` 只是功能旗標，需存在（或在 `StartupFeatureSelection.ini` 列為 1）才會啟用。
- [ ] **➕ EKSPLA 雷射（走原生 USB/RS232 時）**：`Files\REMOTECONTROL.ini`（全大寫）存在；`REMOTECONTROL.DLL`＋`REMOTECONTROL.CSV` 已放 exe 同層。
- [ ] **➕ LaserControl.ini**：`DeviceModel` 只能 `Default`／`EKSPLA_NLL468`／`NLL497`；`ConnectionType`＝0(USB)／1(RS232)／2(HTTP) 與實際連線一致。

### 9.4 啟動驗證與回退
- [ ] 管理員啟動 → 登入 → 查 `Logs\`（特別 BeamView 自動連線訊息）→ 軸位置 → 各設備連線 → 無 20801 → AUTO RUN 實測。
- [ ] 有問題：關閉程式，用備份資料夾還原。

## 10. 版本管理提醒

- 每次修改程式後，commit 與 push 由使用者自行輸入。
- 佈建前檢查工作目錄與 commit 是否一致（`git status -sb`、`git diff --stat`）。
