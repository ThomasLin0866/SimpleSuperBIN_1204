# Coherent BeamView 與 MKS BeamGage 網路設定（IP 與 Port）查看與排查指南

當 Coherent BeamView 與 MKS BeamGage 安裝在同一台工控機（PC）上時，可透過以下步驟分別從兩套軟體介面及 Windows 系統指令，確認各自的相機 IP 與遠端控制 Port 設定。

---

## 1. Coherent BeamView（查看遠端控制與相機 IP/Port）

BeamView 的網路設定整合在主選單內，可直接查看與修改：

### 查看遠端控制（Server）IP 與 Port
1. 開啟 **BeamView**，點選上方選單列的 **`Setup`**（或 `Configure`）→ 選擇 **`Remote Mode`**（或 `TCP/IP Setup`）。
2. 在跳出的設定視窗中，查看目前的 **Local Host IP（本機 IP）** 以及 **Port Number**（預設為 `1024`，可在此直接修改並套用）。
3. 確認 **`Enable Remote Mode`** 已勾選，該 IP 與 Port 才會正式啟動監聽。

### 查看相機端 IP（若使用 GigE 型號相機）
* 點選選單 **`Camera`** → **`Select Camera`**，在裝置清單中即可看到偵測到的相機型號及其分配的 IP 位址。

---

## 2. MKS BeamGage（查看遠端 Port 與 GigE 相機 IP）

BeamGage 將「相機硬體連線」與「軟體自動化控制」分成兩個位置查看：

### 查看相機端 IP（若使用 GigE 相機）
* **方法 A（在 BeamGage 內查看）**：
  1. 開啟 **BeamGage** → 點選 **`Sources`**（或 `Data Source`）面板。
  2. 在相機列表中展開詳細資訊（Properties），即可看到相機目前的 IP 與電腦網卡的 IP。
* **方法 B（使用內建工具 `eBUS Player`，最完整）**：
  1. 在 Windows 開始功能表搜尋並開啟隨附的 **`eBUS Player`**（由 Pleora 提供）。
  2. 點選 **`Select / Connect`**，即可檢視網卡上所有 GigE 裝置的 **目前 IP（Current IP）**、**固定 IP（Persistent IP）** 與 MAC 位址（也可在此直接修改相機 IP）。

### 查看外部自動化連線（.NET Automation）Port
* BeamGage 預設不會在主畫面上直接顯示通訊埠，系統會從預設池（**`10100 ~ 11100`**）動態抓取可用 Port 供外部程式（如 C# / LabVIEW）透過 DLL 呼叫。
* **查看或鎖定 Port 範圍方式**：
  1. 前往安裝目錄（預設為 `C:\Program Files\Spiricon\BeamGage Professional\`）。
  2. 使用記事本開啟 **`PortFinder.config.xml`**（或同目錄下的 `.config` 設定檔）。
  3. 檢視檔案內記載的 `StartPort` 與 `EndPort` 區間。

---

## 3. 額外快速排查技巧（Windows 命令提示字元）

若兩套軟體皆已在工控機上啟動，可透過 Windows 內建指令確認兩者當下實際佔用的 IP 與 Port：

1. 在 Windows 搜尋列輸入 `cmd`，開啟 **命令提示字元**。
2. 輸入以下指令並按 `Enter`：
   ```cmd
   netstat -ano | findstr LISTENING
   ```
3. 開啟 **工作管理員** → 切換至 **「詳細資料」** 分頁，查看 **`BeamView.exe`** 與 **`Spiricon.Version5.exe`** 各自的 **PID（處理程序識別碼）**。
4. 將工作管理員的 PID 與命令提示字元最右側的 PID 數字對照，即可確認兩套軟體目前正在監聽的真實 IP 與 Port 號。
