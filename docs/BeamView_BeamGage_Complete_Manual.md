# Coherent BeamView 與 MKS BeamGage 並存整合與網路設定操作手冊

本手冊針對同一台 Windows 工控機（PC）同時安裝 **Coherent BeamView** 與 **MKS（Ophir-Spiricon）BeamGage** 的應用環境，提供預設路徑與執行檔辨識、雙軟體 IP 衝突隔離架構、兩套軟體的 IP/Port 介面查看對照步驟，以及系統層快速排查指令。

---

## 一、 軟體基礎資訊：預設安裝路徑與執行檔名稱

| 軟體品牌與名稱 | 常見版本 | 預設安裝路徑 | 主程式執行檔名稱 |
| :--- | :--- | :--- | :--- |
| **Coherent BeamView** | BeamView.NET 5.x | `C:\Program Files (x86)\Coherent\BeamView.NET\` 或 `C:\Program Files\Coherent\BeamView.NET\` | `BeamView.exe` |
| **Coherent BeamView** | BeamView / BeamView-USB 4.x | `C:\Program Files (x86)\Coherent\BeamView\` 或 `BeamView-USB\` | `BeamView.exe` / `BeamViewUSB.exe` |
| **MKS BeamGage** | v5.x / v6.x (Standard / Pro) | `C:\Program Files\Spiricon\BeamGage Professional\`（或對應版本資料夾） | `Spiricon.Version5.exe`（或 `BeamGage.exe`） |

> **防呆提醒**：若電腦中出現 `PC-Beamage.exe`，該程式為另一光學品牌 **Gentec-EO**（型號 Beamage）的軟體，並非 MKS BeamGage。

---

## 二、 雙軟體並存時的 IP 衝突隔離架構

在整個光束量測系統中，通訊分為前後兩段獨立連線：
1. **硬體對軟體（相機端）**：Beam Profiler 相機（GigE 機種）將未壓縮原始光斑數據傳入工控機網卡。
2. **軟體對軟體（控制端）**：BeamView 或 BeamGage 計算光斑參數後，透過本機或區網通訊埠提供給外部主控程式（如 PLC、運動控制器、LabVIEW、C#）。

為避免兩套軟體在並存時發生網段重疊或驅動互搶，建議執行以下三層隔離：

### 1. 硬體層：為兩台 GigE 相機分配獨立子網段（雙網卡隔離）
若兩台分析儀皆為 **GigE（乙太網路）介面**，請勿接在同一個未隔離的 Switch 並使用預設自動 IP（`169.254.x.x`）。建議在工控機配置兩張獨立的 Gigabit 網卡（或雙埠工業網卡），設定不同固定子網段（Static IP）：
* **網卡 A（專接 Coherent 相機）**：
  * 工控機網卡 IP：`192.168.10.1`（子網路遮罩 `255.255.255.0`）
  * Coherent 相機 IP：`192.168.10.2`
* **網卡 B（專接 MKS 相機）**：
  * 工控機網卡 IP：`192.168.20.1`（子網路遮罩 `255.255.255.0`）
  * MKS 相機 IP：`192.168.20.2`（透過 `eBUS Player` 寫入固定 IP）
* *(註：若使用 **USB 介面相機**，資料走 USB 匯流排，無 IP 衝突問題，僅需確保插在不同組主機板 USB 3.0 控制器上以維持頻寬。)*

### 2. 通訊埠層：外部遠端控制 Port 隔離
| 軟體名稱 | 遠端控制機制 | 預設 Port 範圍 | 衝突預防建議 |
| :--- | :--- | :--- | :--- |
| **Coherent BeamView** | TCP/IP Socket Server | **`1024`**（可自訂） | 於 `Remote Mode` 視窗確認使用 `1024`（或改為 `5024` 避開系統低位埠） |
| **MKS BeamGage** | .NET Automation 服務 | **`10100 ~ 11100`** | 預設區段與 BeamView 完全錯開；如需限制範圍可修改 `PortFinder.config.xml` |

### 3. 驅動層防呆：切斷 GigE 濾波驅動互搶
MKS BeamGage 底層使用 **Pleora eBUS** 網路濾波驅動程式，有時會誤掃描到同為 GigE Vision 協定的 Coherent 相機：
1. **網卡協議勾選隔離**：開啟 Windows「網路連線」→ 對「專接 Coherent 相機的網卡」按右鍵「內容」→ **取消勾選 `eBUS Universal Pro for Ethernet`**（僅保留在 MKS 專用網卡上）。
2. **關閉啟動自動連線**：在兩套軟體中皆取消勾選「啟動時自動搜尋並連接第一台相機（Auto-connect）」，改為指定相機序號／固定 IP 並儲存為獨立設定檔。

---

## 三、 Coherent BeamView（beamview.exe）IP 與 Port 查看步驟

### 1. 查看「軟體遠端控制介面」IP 與 Port
此位址（預設 `127.0.0.1:1024`）是 `beamview.exe` 與其他外部主控軟體對話的介面，**並非相機 IP**：
1. 開啟 **BeamView**，點選上方選單列的 **`Setup`**（部分版本為 `Configure`）→ **`Remote Mode`**（或 `TCP/IP Setup`）。
2. 在跳出的設定視窗中，檢視目前的 **Local Host IP（本機 IP）** 與 **Port Number（預設 `1024`）**。
3. 確認 **`Enable Remote Mode`** 核取方塊已勾選，遠端伺服器才會正式啟動監聽。

### 2. 查看「Beam Profiler 相機」IP（僅限 GigE 網路型號）
1. 點選上方選單列的 **`Camera`** → **`Select Camera`**（或工具列相機選取圖示）。
2. 在「可用相機清單（Available Cameras）」中檢視偵測到的相機名稱與序號：
   * **GigE 網路機種**：序號後方會顯示該相機目前的 **IP Address**。
   * **USB 介面機種**：僅顯示相機型號與序號，**不會有任何 IP 欄位**。

---

## 四、 MKS BeamGage 介面與 `eBUS Player` 圖文對照步驟

MKS BeamGage 將「軟體自動化通訊埠」與「相機硬體連線」分開管理，操作步驟如下：

### 1. 方式一：在 BeamGage 主程式介面中查看相機 IP（快速確認）
| 操作步驟 | 介面位置與按鈕名稱 | 畫面顯示內容與確認重點 |
| :--- | :--- | :--- |
| **步驟 1** | 上方功能區（Ribbon）切換至 **`Source`** 分頁 | 展開相機控制與資料擷取工具列 |
| **步驟 2** | 點擊左側 **`Sources`**（或 `Local Detector`）下拉選單 | 列出目前偵測到的可用相機型號與序號，選取你的 GigE 相機（如 SP920G、SP504S、SP1203 等） |
| **步驟 3** | 展開相機設定側邊欄（`Properties` / 屬性） | 若為 GigE 介面機種，在屬性清單中可檢視目前連線的 **IP Address** 與連線狀態；若為 USB 機種（如 SP932U）則僅顯示序號，無 IP 欄位 |

### 2. 方式二：透過隨附的 `eBUS Player` 查看與設定固定 IP（最完整）
> **操作前注意**：開啟 `eBUS Player` 前，**請務必先關閉 BeamGage（以及 Coherent BeamView）**，避免 GigE Vision 單一控制權鎖定（Control Channel Lock）導致無法修改參數。

| 操作步驟 | 介面位置與操作動作 | 畫面顯示內容與設定重點 |
| :--- | :--- | :--- |
| **步驟 1** | Windows 開始功能表搜尋並開啟 **`eBUS Player`**（位於 Spiricon / Pleora 資料夾內） | 進入 Pleora GigE Vision 裝置管理主畫面 |
| **步驟 2** | 點擊主畫面左側的 **`Select / Connect`** 按鈕 | 跳出 **`Device Selection`（裝置選擇）** 視窗，列出所有網卡掃描到的 GigE 相機 |
| **步驟 3** | 在 `Available Devices` 清單中點選目標相機 | 右側資訊欄會直接顯示：<br>• **IP Address**：相機目前的動態／自動 IP（例如 `169.254.x.x`）<br>• **MAC Address**：相機實體網卡位址<br>• **NIC（網路卡）**：工控機對應網卡的 IP 與子網路遮罩<br>*(註：若相機圖示旁出現**紅色驚嘆號**，代表相機與工控機網卡不在同一子網段或發生 IP 衝突)* |
| **步驟 4** | 點擊視窗左下角的 **`Set IP Address`** 按鈕 | 跳出對話框，輸入與工控機網卡同網段的臨時 IP（例如工控機網卡設 `192.168.20.1`，相機設 `192.168.20.2`，遮罩 `255.255.255.0`），點擊 `OK` 後紅色驚嘆號即會消失 |
| **步驟 5** | 若要讓相機重開機後仍永久記住該 IP：<br>1. 點擊 `OK` 連上相機<br>2. 點擊右側 **`Device control`**<br>3. 展開 **`TransportLayerControl`** | 設定以下三個關鍵參數寫入相機記憶體：<br>• **`GevCurrentIPConfigurationPersistentIP`**：設為 **`True`**<br>• **`GevPersistentIPAddress`**：輸入固定 IP（如 `192.168.20.2`）<br>• **`GevPersistentSubnetMask`**：輸入遮罩（如 `255.255.255.0`） |

* **儲存獨立組態檔**：完成 IP 固定並連回 BeamGage 後，建議在 BeamGage 左上角選單點選 **`Save Setup`** 存成專屬的 `.bgSetup` 設定檔，避免每次啟動軟體重新掃描網段。

### 3. 查看 MKS BeamGage 外部自動化連線（.NET Automation）Port
1. 前往安裝目錄（預設為 `C:\Program Files\Spiricon\BeamGage Professional\`）。
2. 使用記事本開啟 **`PortFinder.config.xml`**（或同目錄下的 `.config` 設定檔）。
3. 檢視檔案內記載的 `StartPort` 與 `EndPort` 區間（預設為 `10100 ~ 11100`）。

---

## 五、 Windows 系統層快速排查指令（100% 確認實際佔用 Port）

當兩套軟體皆在工控機上運行時，可透過 Windows 內建指令精準核對兩者當下監聽的 IP 與 Port：

1. 在 Windows 搜尋列輸入 `cmd`，開啟 **命令提示字元**。
2. 輸入以下指令並按 `Enter`：
   ```cmd
   netstat -ano | findstr LISTENING
   ```
3. 開啟 **工作管理員** → 切換至 **「詳細資料」** 分頁，查看 **`BeamView.exe`** 與 **`Spiricon.Version5.exe`** 各自的 **PID（處理程序識別碼）**。
4. 將工作管理員的 PID 與命令提示字元輸出結果最右側的 PID 數字對照，即可確認兩套軟體目前實際綁定的本機 IP 與通訊埠號。
