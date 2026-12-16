# 產品工程用語與工作記錄規範

> 跨產品共用規範。用於產品討論、程式分析、需求追蹤、待辦事項與工作記錄；不依賴特定程式語言、框架或儲存庫結構。

> 追蹤項目（T）與待辦事項（D）的編號、狀態以文末「追蹤項目與待辦事項總表（唯一依據）」為準。

## 目的與適用原則

本規範統一產品工程溝通中的核心名詞，減少「專案」、「頁面」、「程式」及「連結」等詞語的歧義。討論時應先依本規範判斷所指層級；若使用者採用不同慣用說法，應尊重其原意，並在需要時確認對應的工程層級。

「產品／交付標的」描述要交付的整體；「儲存庫」、「方案」與「專案」描述來源碼管理及建置組織；「操作頁面」描述使用者可見的功能介面；「View」、「ViewModel」及其他模組描述實作責任。這些層級彼此相關，但不可互相替代。

## 用語定義

| 用語 | 英文對應 | 定義與使用方式 |
|---|---|---|
| **產品／交付標的** | Product / Deliverable | 預期維護、驗證並發布給使用者或部署環境的整體應用程式、系統或產品。若「專案」可能與 IDE 建置專案混淆，應使用此詞。 |
| **儲存庫** | Repository | 由版本控制系統管理的一組檔案、版本歷史及分支。可包含一個或多個產品、方案或共用元件。 |
| **方案** | Solution | IDE 用來組織一個或多個建置專案的工作區或方案檔，例如 Visual Studio `.sln`。方案本身不必然等同於可發布產品。 |
| **專案** | Project | IDE／建置系統中的建置單位，例如 .NET `.csproj`；可產生執行檔、函式庫或其他輸出。除非語境明確，避免用「專案」泛指產品或整個儲存庫。 |
| **功能區／功能模組** | Feature Area / Module | 為完成一項使用者或系統能力而協作的一組 UI、邏輯、服務、資料或設定。功能模組可能跨越多個專案。 |
| **操作頁面** | User-facing UI / Screen | 使用者可辨識並操作的一個介面範圍。實作形式可能是 Window、Page、UserControl、Tab、面板或其組合；不預設一個操作頁面只對應一個檔案或類別。 |
| **View／介面實作** | View | 負責呈現 UI 的實作；可能由 XAML、程式碼後置、資源與其他 UI 元件共同構成。WPF 中的 XAML 也是重要的介面原始碼。 |
| **ViewModel／介面狀態與命令層** | ViewModel | 在 MVVM 等架構中，提供介面狀態、資料繫結、命令及必要協調邏輯的層。它通常不等同於 View，也不應直接稱為整個操作頁面。 |
| **程式碼／原始碼** | Source Code | 實作或建置產品所需的程式及相關描述檔案。依技術而定，可包含 `.cs`、`.xaml`、`.js`、`.json`、專案檔及其他格式；`.cs` 僅指 C# 原始碼檔。 |
| **服務／領域邏輯／資料層** | Service / Domain Logic / Data Layer | 執行業務規則、系統能力或資料存取的程式層。應按實際架構描述，不預設所有產品都使用相同分層。 |
| **頁面導覽／切換** | Navigation | 使用者或程式從一個操作頁面／視圖區域切換到另一個區域，例如選單、Tab、路由或導覽命令。 |
| **頁面組合／承載** | Composition / Hosting | 將一個 View 或操作頁面放入另一個 View 的內容區域；這不一定是使用者主動導覽。 |
| **資料繫結** | Data Binding | View 與其資料來源（例如 ViewModel）之間，依框架機制顯示或更新資料的關係。 |
| **命令流程** | Command Flow | UI 或其他元件透過命令、事件或控制器觸發功能邏輯的關係。 |
| **訊息／事件流程** | Message / Event Flow | 元件透過訊息、事件或發布／訂閱機制通知其他元件或模組的關係。 |
| **外部依賴／整合** | External Dependency / Integration | 產品與外部函式庫、硬體、服務、程序或其他產品之間的使用或通訊關係。 |

## 關係描述的選詞規則

不要以含糊的「連結」同時描述不同技術關係。依實際行為選用：

- 使用者切換畫面：**頁面導覽／切換**。
- 一個介面包含另一個介面：**頁面組合／承載**。
- 畫面顯示或更新 ViewModel 資料：**資料繫結**。
- 按鈕或操作觸發程式邏輯：**命令流程**。
- 模組間通知或非同步協作：**訊息／事件流程**。
- 呼叫外部函式庫、硬體或服務：**外部依賴／整合**。

若關係尚未確認，使用「可能涉及」或「待確認」，不要將推測寫成既定架構事實。

## 討論與工作記錄慣例

描述一項功能或問題時，盡可能分開記錄以下資訊：

1. **產品／交付標的**：使用者要修改或交付的整體產品。
2. **儲存庫／方案／專案**：實際涉及的版本控制或建置範圍；未知時標示待確認。
3. **功能區／操作頁面**：使用者看到的功能範圍及頁面名稱。
4. **需求／問題與預期行為**：目前狀況、目標結果及必要的限制。
5. **頁面導覽或元件關係**：依上節用精確名詞描述。
6. **涉及的實作層**：例如 View、ViewModel、服務、資料、設定或外部依賴。
7. **已確認的檔案、類別或元件**：列出已由程式碼或使用者確認的項目；不要只根據檔名推定責任。
8. **驗證方式與結果**：說明如何確認需求已達成，以及實際結果。
9. **狀態與後續工作**：例如待辦、進行中、待確認、已完成，以及下一步。

追蹤項目可使用以下範本：

```text
產品／交付標的：
儲存庫／方案／專案：
功能區／操作頁面：
需求或問題：
預期行為：
頁面導覽或元件關係：
涉及的實作層：
已確認的檔案／元件：
尚待確認：
驗證方式／結果：
狀態／下一步：
```

## 跨產品使用注意事項

- 先確認目前討論的產品和儲存庫，不將某一產品的目錄結構或架構假設套用到其他產品。
- 框架可能不用 View/ViewModel、Solution/Project 等名稱；此時保留本規範所描述的概念差異，並補充該產品實際採用的名稱。
- 檔案名稱是定位線索，不單獨作為模組責任或頁面關係的證據；應以實際引用、導覽、繫結、呼叫及建置關係確認。
- 建立追蹤項目或待辦不等於修改程式。只有在使用者明確要求實作時，才進行程式碼變更；任何範圍限制均須遵守。
- 對使用者以外的讀者撰寫記錄時，優先使用繁體中文名稱，必要時在首次出現補上英文或技術名詞，以便跨團隊搜尋與對照。

## 產品專屬定義：SimpleSuperBIN 座標與 OFFSET（不可違背）

> 僅適用於 SimpleSuperBIN。以下定義依程式碼確認（`MainWindowViewModel.cs`），並經使用者確認為產品定義基礎，後續分析、設計與實作均不得違背。座標皆為 X、Y。

### 座標名稱

| 名稱 | 定義 | 程式依據 |
|---|---|---|
| **Stage 讀值** | ACS 軸控讀到的機台座標。 | `MotionDashboardViewModel.StagePosXValue / StagePosYValue` |
| **加工位置（Stage 絕對值）** | AUTO RUN 要求 Stage 移到的目標讀值。 | `RECIPE 頂點 + RECIPE 原點位置` |
| **RECIPE 座標** | RECIPE 頂點座標（`RecipeManagerList` 的頂點）；DXF 預覽光點（含 `SyncSpotLightToStage` 即時同步）使用。 | `Stage 讀值 − RECIPE 原點位置` |
| **RECIPE 原點位置** | RECIPE 座標 (0,0) 對應的 Stage 絕對值。預設為 `XY_Pos_LaserOffset`；啟用加工中心時為 `加工中心 − 外框中心`。 | 見「加工中心」 |
| **RECIPE 外框** | `RecipeManagerList` 全部頂點的最小與最大 X、Y（RECIPE 座標）。三種 RECIPE（SType、UType、載入的 JSON／DXF）皆可計算；目前程式沒有此計算。 | 待實作 |
| **外框中心** | RECIPE 外框的幾何中心（RECIPE 座標）：`((minX+maxX)/2, (minY+maxY)/2)`。 | 待實作 |
| **RECIPE 頁 Position X/Y（現況）** | RECIPE 頁「Position X/Y (mm)」輸入框（`RP_PositionX/Y_Value`）。進入 RECIPE 頁時被設為 `XY_Pos_LaserOffset` 的 X、Y；可手動修改，但目前**沒有任何程式讀取它做運算**，S 型／U 型路徑產生與 AUTO RUN 都不使用。與 CANVAS 頁的「Position X/Y」（綁 `AddtoChuckOffsetX/Y`）是不同欄位。 | 決定 CC-A 將改為唯讀顯示加工中心 |

- 「視覺座標」不作為獨立名稱，一律稱「**Camera 視角的 Stage 讀值**」。程式不驗證 Stage 實際位置是否處於 Camera 視角，由操作者決定；程式只記錄最後按下的工具（`MotionToolLastMotion`：Camera／Laser／Precitech，由 To Camera／To Laser／To Precitech 按鈕設定；Stage 子頁對 `XY_Pos_LaserOffset` 按 GO 且 Type 為 1 時也設為 Laser）。
- 避免單獨使用「加工座標」一詞，應明確寫「加工位置」或「RECIPE 座標」。

### OFFSET 點位

| 點位 | 性質 | 說明 |
|---|---|---|
| `XY_Pos_LaserOffset` | 絕對值（Stage 讀值） | Set 時直接取 Stage 讀值；預設（未啟用加工中心）時是 RECIPE 座標 (0,0) 的加工位置，即 RECIPE 原點位置。 |
| `XY_Pos_CameraOffset` | 差值 | Set 時為 `Stage 讀值 − LaserOffset`；`CameraOffset = Camera 視角的 Stage 讀值 − 加工位置`。 |
| `XY_Pos_PrecitechOffset` | 差值 | 算法與 CameraOffset 相同。對應的 To Precitech 按鈕目前隱藏（`Visibility=Collapsed`）。 |

### 換算關係

- 加工位置 = RECIPE 座標 + RECIPE 原點位置
- RECIPE 座標 = 加工位置 − RECIPE 原點位置
- 啟用加工中心時，外框中心的加工位置 = 加工中心（外框中心落在加工中心上）
- Camera 視角的 Stage 讀值 = 加工位置 + CameraOffset
- 加工位置 = Camera 視角的 Stage 讀值 − CameraOffset
- To Camera／To Laser 為相對移動：To Camera 為 `Stage 讀值 + CameraOffset`，從 Camera 回 Laser 為 `Stage 讀值 − CameraOffset`。

### OFFSET 作用範圍

- OFFSET 邏輯只作用於 X、Y。`motion_positions` 資料列雖有 Z、R、T1 欄位，OFFSET 三列的這些欄位沒有任何邏輯讀取。
- 驗證規則（**待實作 D6，目前程式沒有任何驗證**；Point 清單 X、Y、Z、R、T1 目前是一般文字輸入）：只限數字、允許負號與小數、無上下限；紅框標示不合法欄位，有錯誤時禁止 Save。

### LaserOffset 使用位置（實作「加工中心」時必須一併處理）

`MainWindowViewModel.cs` 中以 `XY_Pos_LaserOffset` 作為 RECIPE 原點位置的地方共三類（2026-12-16 重新核對），必須同步改用 RECIPE 原點位置（預設仍為 LaserOffset；啟用加工中心時為 `加工中心 − 外框中心`），否則加工位置、預覽與光點會不一致：

| 類別 | 用途 | 位置（2026-12-16 核對；實作 D2 時須再核對） |
|---|---|---|
| AUTO RUN 加工位置 | RECIPE 頂點 + RECIPE 原點位置（外框中心於 AUTO RUN 時以當下頂點重算） | `FlowControl_Insert_AutoRun` 的 `pathProvider`（約 3234–3235 行）；隱藏的連續流程 `FlowControlContinueCommand` 另有一份 `pathProvider`（約 1337–1338），並在首點、各頂點、末點的移動中直接加 LaserOffset（約 1429–1430、1488–1496） |
| DXF 預覽光點（流程移動時） | 位置 − RECIPE 原點位置 | `HandleACSTaskCommandMessage` 的 `MoveTo_Position`、`MoveTo_Position_Axes`（約 4125–4155 行） |
| `SyncSpotLightToStage` | `Stage 讀值 − RECIPE 原點位置` 即時同步光點 | 約 5033–5046 行 |

不屬於上述範圍（維持以 LaserOffset 為準、不改寫）：Stage 子頁 Set／GO／Save、To Camera／To Laser。

另列說明（2026-12-16 讀碼）：

- 進入 RECIPE 頁時 `RP_PositionX/Y_Value` 被設為 LaserOffset（`SelectPageType` 的 Recipe 分支，約 3478–3479 行），但這兩個值目前**沒有任何讀取者**，不影響加工位置，因此不屬於「必須同步改用」的使用處；它與加工中心的關係見 CC-A、D4。
- 功率量測流程（`LaserMeasurementAutoCommand`，約 1539 行）只宣告 `motion_XY_LaserOffset`，後續沒有使用。

### 加工中心（新增，待實作）

- **加工中心** = 切換當下 Stage 讀值 − CameraOffset（即 Camera 視角中心對應的加工位置）。
- **意義**：加工中心是 **RECIPE 外框中心** 要落在的加工位置，不是 RECIPE 座標 (0,0)。RECIPE 座標 (0,0) 不一定是範圍中心：SType 外框對稱，中心約為 (0,0)；UType 的 (0,0) 是左下角，中心在 (PitchX/2, PitchY/2)；載入的 RECIPE 為任意位置。因此 **加工位置 = RECIPE 頂點 + 加工中心 − 外框中心**。
- 為獨立的執行期值，不改寫 `XY_Pos_LaserOffset`，不寫入資料庫；程式重啟後回到 LaserOffset；可用清除按鈕回到 LaserOffset（RECIPE 原點位置恢復為 LaserOffset）。
- 操作順序：Engineer 頁右側移動區按「以 Camera 中心加工」記下加工中心 → 切到 RECIPE 頁選 RECIPE（計算外框）→ 切到 HOME 頁 → AUTO RUN。外框中心在 AUTO RUN 時以當下 `RecipeManagerList` 重算，換 RECIPE 後仍一致。
  - 亦可：RECIPE 頁 LOAD 一個 ARRAY 的 RECIPE 並 APPLY → 切到 Engineer 頁，用 JOG 移到目標位置 → 按「以 Camera 中心加工」記下加工中心 → 切到 HOME 頁 → AUTO RUN。兩種順序皆成立，因為外框中心在 AUTO RUN 時才重算。
- RECIPE 或 HOME 頁需顯示目前使用的加工中心與外框中心。

### 操作前提（絕對不可違背）

CameraOffset 只有在下列順序下才代表 Camera 與雷射的差，程式碼不檢查此前提：

1. 在雷射打到的位置 Set `XY_Pos_LaserOffset`。
2. 移動 Stage，使 Camera 中心對到**同一個工件點**。
3. Set `XY_Pos_CameraOffset`。

任何功能設計（含「以 Camera 中心作為 RECIPE 加工中心」）都必須以此前提為基礎；在雷射視角而非 Camera 視角下使用 Camera 相關功能，結果會偏移一個 CameraOffset。

### 已定案的決定（CC-A～CC-M，加工中心）

> 決定編號格式：`CC-` 為加工中心相關決定，`RT-` 為 RecipeTrace 相關決定；與待辦 D、追蹤項目 T 的編號不混用。

| # | 項目 | 決定 |
|---|---|---|
| CC-A | `RP_PositionX/Y` | 改為唯讀，顯示目前的加工中心；不存 Camera 中心位置。`RP_PositionX/Y` 不是 RECIPE 範圍的角點，不得當作外框使用。 |
| CC-B | DXF 預覽光點 | 跟著 RECIPE 原點位置（啟用加工中心時為 `加工中心 − 外框中心`）。 |
| CC-C | Camera 視角防呆 | 切換時若判斷不是 Camera 視角（或 `MotionToolLastMotion` 為空），彈出警告，仍可繼續，不阻擋。 |
| CC-D | 「上次 RECIPE」 | 本次執行期間 `RecipeManagerList` 載入的內容；重啟後沒有，沿用「製程未選取」提示。 |
| CC-E | 切換按鈕 | 放在 Engineer 頁右側移動區 To Camera／To Laser 旁（`MainWindow.xaml` 約 1825 行，Grid.Column=2，為 Engineer 頁共用，不屬於 Camera 子頁 TabItem），文字「以 Camera 中心加工」；軸移動中停用。 |
| CC-F | 小數點 | 驗證與顯示一律使用 `InvariantCulture`。 |
| CC-G | `ChuckOffset` | 僅用於 DXF 畫布圖形位置，與本需求無關，不動。 |
| CC-H | 要求 1 | 只靠既有 Set／Save 加驗證；Camera 準星顯示不動。 |
| CC-I | OFFSET 三列 `Type` | 機台資料庫與 Debug 副本相同（`Type` 皆為 0），Set／GO 行為維持現況：Set 對三列依名稱處理、不看 Type；GO 只處理 Type 1–4，Type 為 0 時不動作（也不會設定 `MotionToolLastMotion`）。 |
| CC-J | 清除加工中心按鈕 | RECIPE 頁（`RecipeManagePage.xaml` 約 170–172 行）Save As 的右邊。 |
| CC-K | 加工中心顯示 | RECIPE 與 HOME 頁各顯示唯讀的加工中心 X、Y 與外框中心 X、Y，小數 3 位。 |
| CC-L | 加工範圍的中心 | RECIPE 外框的幾何中心，不是 RECIPE 座標 (0,0)。加工位置 = 頂點 + 加工中心 − 外框中心。 |
| CC-M | RECIPE 外框 | 待辦 D3：對 `RecipeManagerList` 全部頂點取最小／最大值；SType 的 `±(xSteps × PitchX)` 只是上限，以剔除後剩下的點為準。 |

另：切到 HOME 時彈窗提示沿用的 RECIPE；Operator 無法進入 Engineer 頁，不能使用切換按鈕。

### 已定案的決定（CC-N～CC-T，外框、行程檢查與按鈕架構）

| # | 項目 | 決定 |
|---|---|---|
| CC-N | 外框範圍顯示 | RECIPE 頁顯示外框範圍（寬 × 高）。 |
| CC-O | 半個 Pitch | SType 與 UType 的外框要加半個 Pitch（點是單元中心）；載入的 JSON／DXF 沒有 Pitch，只用實際頂點外框。 |
| CC-P | DXF 與 `ChuckOffset` | DXF 頂點座標不含 `ChuckOffset`；AUTO RUN 維持只加 RECIPE 原點位置，不加 `ChuckOffset`。 |
| CC-Q | Stage 行程檢查 | 查證：程式目前沒有加工前檢查，只有 `MainWindowViewModel.CheckStatusAsync()`（經 `UpdateAxisLimitError`）對控制器限位旗標（`*_R_LIMIT`、`*_L_LIMIT`、`*_SRLIMIT`、`*_SLLIMIT`）做事後報錯。需新增加工前檢查；行程上下限從 ACS 控制器讀軟體限位（`SLLIMIT`、`SRLIMIT`）。 |
| CC-R | 檢查不通過 | 阻擋 AUTO RUN 並彈窗。 |
| CC-S | 檢查時間點 | 按 AUTO RUN 時與切到 HOME 頁時都檢查。 |
| CC-T | 「以 Camera 中心加工」按鈕的架構（2026-12-14） | 採**提案 1**：按鈕只做「記下加工中心」（如同 Set 的校正命令），**不自動切頁、不自動啟動製程**；使用者記完後自行切到 HOME 頁按 AUTO RUN。理由：符合現有責任分離（Set 記錄／HOME 頁 AUTO RUN 啟動分開），避免在一個按鈕內複製 `SelectPageType(Home)` 副作用與 AUTO RUN 前置檢查，且雷射製程應明確二次啟動。 |

### 新增需求：HOME 頁恢復綠點追蹤（D12 已實作，待實測）

> 現況以總表為準：D12 已實作（`ee2f663`），待實測。以下為原始需求。

AUTO RUN 執行期間切換離開 HOME 頁，再切回 HOME 頁時，預覽重設後必須重新開啟綠點，並依目前製程進度顯示追蹤點；不得從 RECIPE 起點重新顯示。此需求只修復畫面追蹤顯示，不應因切換頁面而停止或重啟製程。

### 已轉入總表的歷史背景

> 原本此處的「待辦」背景說明已移除，內容全部轉入總表：加工行啟用／停用＝D8；Snap Windows＝D13；BeamView 20801＝T14、D11、D11a；登入後 HOME 出現執行中＝D14、D15 與 T7–T11。以下兩項尚未完成，保留細節：

- 既有問題 1（D9）：UType 分支以舊的 `SnakeRows` 建立加工單位（`RecipeManagePageModel.cs` 的 UType 分支）。**已修正**：UType 分支改傳當下剛算好的 `rows`（與 SType 一致）。
- 既有問題 2（D10）：Pitch 為負時警告文字誤寫 Diameter 且不中止。

## 產品專屬定義：SimpleSuperBIN 執行層用語

> 僅適用於 SimpleSuperBIN。以下定義依程式碼確認，用於消除「服務／任務／腳本步驟／設備介面」等執行層名詞的歧義。通用「用語定義」表中的「服務／領域邏輯／資料層」是跨產品通稱；本節以 SimpleSuperBIN 實際分層為準。

| 用語 | 英文對應 | 定義 | 程式依據 |
|---|---|---|---|
| 任務／裝置任務 | Device Task | 可排入排程器佇列的執行單元，統一實作 `IDeviceTask` | `IDeviceTask`；`FlowTask`／`DelayTask`／`LaserTask`／`AcsMoveTask`／`BeamViewTask`／`EnergyMaxTask` |
| 任務排程器 | Task Flow Control | 依序執行 Task 的佇列；`AddTask()` 排入、`Stop()` 清空佇列、`Cancel()` 中止 | `FlowControl/TaskFlowControl.cs` |
| 腳本／Recipe 步驟 | Recipe / RecipeStep | XAML 序列化的 Step 清單；`BuildTasks()` 只組裝 Task，不直接執行硬體 | `Recipes/RecipeDefinition.cs`、`RecipeStep.cs` |
| 設備介面 | Adapter | 薄硬體通訊客戶端（TCP／COM），負責連線與收送 | `IBeamViewAdapter`、`IEnergyMaxAdapter` |
| 服務／控制 | Service | 提供控制能力的硬體服務層 | `IAcsControllerService`、`ILaserService`、`IIOControl` |

### 執行鏈與責任界線

```
RecipeStep.BuildTasks(ctx)  →  IEnumerable<IDeviceTask>
        └─ FlowControl.AddTask(task)  →  依序執行
```

- **腳本步驟（Step）**：只組裝 Task，不碰硬體（`RecipeRuntimeContext` 只拿來建 Task 參數）。
- **任務（Task）**：執行單元，實作 `IDeviceTask`，執行時才呼叫硬體。
- **設備介面（Adapter）**：Task 底下的通訊實作（TCP／COM 收送）。
- **服務（Service）**：提供控制能力（軸控、雷射指令、DIO）。
- **`RecipeRuntimeContext`**：執行期硬體服務注入容器（`Acs`／`Laser`／`IOControl`／`BeamView`／`EnergyMax`／`IsAbortRequested`）。

### 使用提示（與待辦事項的對應）

- 待辦中凡提到「佇列」「收尾動作」「排入任務」，指的都是**任務排程器**的佇列語意（例如 D14／D15 初始化與 AUTO RUN 任務混在同一佇列、D16–D18 STOP 清空佇列導致已排入的收尾 Task 不執行）。
- 提到「Recipe」「腳本」時，指 **Recipe／RecipeStep**（如 D8 加工行啟用停用、D19–D22 RecipeTrace 的載入／執行記錄；D25 為 HOME 頁顯示）。
- 提到「連線」「未連線」時，指**設備介面（Adapter）**或**服務（Service）**的連線狀態（如 D11／D11a BeamView 20801）。


## 新需求：RECIPE 使用追蹤記錄（RecipeTrace）

### 需求
增加 log 檔，記錄：
1. 使用者使用了哪些 RECIPE。
2. 載入 RECIPE 的行為。
3. 具體載入的 RECIPE 檔名。
4. 執行製程使用的 RECIPE。

### 現況（查證自程式碼，尚未修改）
- `LogMessageControlModel`（`ViewModel\LogMessageControlModel.cs`）只把 `LogMessage` 放進記憶體清單，最多 100 筆（`MaxLogCount`），預設 `RemoveOldest` 會丟掉最舊的。
- 只有按 `SaveLogFileCommand`（`MainWindowViewModel.cs` 約 1690 行）才寫到 `Logs\SystemLog-yyyy-MM-dd-HH.log`；存檔時超過 100 筆的舊記錄已不在清單裡。
- 下列行為目前都沒有 log：`RecipeManagePageModel.LoadRecipe()`（約 432 行，`.para`）、`SaveRecipe(path)`（約 399 行）、`FlowControl_Insert_AutoRun()`（約 3095 行，由約 1500 行觸發）。AUTO RUN 的 log 只有逐步的 `AddTask`，沒有記錄是哪個 RECIPE。
- RECIPE 來源有多種：`.para`、`.rcp`（`Files\Recipes`，`SelectedRecipeItem`）、Recipe Editor 的 XAML（`RecipeEditorViewModel` 約 402 行）、DXF 載入；`RecipeManagerList` 在約 3584–3607 行會重建。
- 帳號名稱：`LoginWindowViewModel` 登入成功時只在 `LoginWindowMessage` 的 `Detail` 傳 `Account:{帳號}`，之後 `AccountInput` 會被清空；接收端 `MainWindowViewModel.HandleLoginWindowMessage`（約 4145 行）已確認不保存帳號：只依權限設定 `UserMode`，並把 `_Message` 放進 `LogMessage` 文字（約 4170、4180 行），`_Message` 在專案內沒有其他用途。登出（`"LogoutCommand"`）與取消登入（`"Default Operator login"`，以 `Login` 動作送出）的訊息沒有帳號。專案內也沒有 `CurrentAccount` 之類的欄位。因此 RECIPE 載入或 AUTO RUN 時，程式取不到目前帳號。

### 已定案的決定（RT-T～RT-Z）

| # | 項目 | 決定 |
|---|---|---|
| RT-T | 使用者 | 記錄帳號名稱（不是只有權限等級）。 |
| RT-U | 記錄的載入種類 | `.para`、`.rcp`、Recipe Editor 的 XAML、DXF 載入，全部記錄。 |
| RT-V | 執行製程的內容 | 不只名稱或路徑，要連同參數（如 Pitch、直徑、加工中心、外框）。 |
| RT-W | 存檔方式 | 即時寫檔，使用專用的 RECIPE 追蹤檔 `RecipeTrace-yyyy-MM-dd.log`，不依賴 100 筆記憶體清單。 |
| RT-X | 保存期限 | 不自動清理舊檔；每天建立一個新的追蹤檔。 |
| RT-Y | 記錄時間點 | 按下 AUTO RUN 時記一次；實際開始與結束也各記一次。 |
| RT-Z | 未登入的帳號 | 未登入或取消登入（以 Operator 預設登入）時，記錄中的帳號寫成 `Operator`。 |

### 實作狀態（D19–D21 已實作，實測 OK；D22 未做）
- 檔案：`<exe 目錄>\Logs\RecipeTrace-yyyy-MM-dd.log`（UTF-8，每日一檔，不清理，即時追加）。
- 格式：`yyyy-MM-dd HH:mm:ss.fff | 帳號 | 事件 | 內容`。
- 事件：`LOGIN`、`LOGOUT`、`LOAD_PARA`、`SAVE_PARA`、`LOAD_XAML`、`SAVE_XAML`、`LOAD_DXF`、`SET_RCP`、`AUTORUN_PRESS`、`AUTORUN_CANCEL`、`AUTORUN_START`、`AUTORUN_END`、`STOP`。
- 帳號：`Model\RecipeTrace.cs` 靜態保存；登出、登入失敗、取消、預設 Operator 登入皆為 `Operator`。
- `AUTORUN_START` 內含 `.para` 路徑、Pitch、直徑、Delay、雷射參數與各加工單元摘要。
- HOME 頁顯示（D25）：HOME 頁右側 Log 視窗下方有 RECIPE 視窗（`View\UserControls\RecipeTraceView`、`ViewModel\ControlModel\RecipeTraceListModel`），欄位 TimeStamp／Account／Event／Detail；`RecipeTrace.Write` 寫檔成功後觸發 `EntryWritten` 即時同步；僅保留最近 100 筆（新的在上）；啟動時載入今日記錄最後 100 筆；Detail 欄截斷並可水平捲動；僅 HOME 頁、Operator 也可見。尚待實機確認。
- 已知限制：DXF 載入對話框取消時可能誤記舊路徑；按 STOP 會清空佇列，故不會有 `AUTORUN_END`（改記 `STOP`）；寫檔失敗只輸出 Debug，不影響操作。

### 待辦（等使用者指示才動手）
- （D19 已實作）RecipeTrace 的記錄格式與欄位（時間、帳號、事件、檔名／路徑、參數）。
- 設計目前登入帳號的保存方式（供記錄使用）：登入成功時保存帳號；登出與登入失敗時清除。`MainWindowViewModel` 與 `LoginWindowViewModel` 目前都沒有保存。
- 帳號保存的預設值為 `Operator`（登出、登入失敗、取消登入時皆回到此值，決定 RT-Z）。
- 在載入（`.para`、`.rcp`、XAML、DXF）、儲存與 AUTO RUN 的按下、開始、結束處加入記錄。
- 外框與加工中心的參數記錄，依賴 D3 與加工中心功能；未實作前先記錄 RECIPE 參數與檔名。

## 問題查證：STOP 或製程結束後雷射能量不歸零（D16–D18 已實作，待實機驗證）

### 使用者描述
- 操作一：執行 RECIPE 後中途按「暫停」。使用者確認按的是 **STOP**。
- 操作二：讓整個製程完整跑完。使用者確認沒歸零的是**實測功率**。
- 兩種情況下，雷射能量都不會歸零。

### 查證結果（來自程式碼，未在實機驗證）
- 程式沒有任何地方呼叫 `TaskFlowControl.Pause()` 或 `Resume()`，HOME 頁也沒有暫停按鈕。「暫停」實際就是 STOP。
- **STOP 的處理**（`FlowControlStopCommand`，`MainWindowViewModel.cs` 約 1228–1248 行）：停軸（`HaltAllSystemAxes`）、`_FlowControl.Stop()` 清空任務佇列，1 秒後重新啟動排程器。沒有排入雷射 OFF 或 Stop 任務。
- 收尾的 `Energy OFF` 在 `AutoRun.xaml` 的 `MovePathStep` 之後，編譯時已和其他任務一起排入佇列。STOP 會清掉佇列，所以收尾 OFF 不會執行。`LaserStep.BuildTasks` 在 `IsAbortRequested()` 為真時也會 `yield break`。
- **完整跑完**：`AutoRun.xaml` 結尾有 `LaserStep Energy / SetEnergyLevel / OFF`（描述 "Finish, Laser OFF"），之後 `FlowStep Stop`、`Reset`。
- `SetEnergyLevel` 在 `Win_LaserControl_DLL` 的 `EKSPLAService` 是對雷射控制器送出的真實指令（`/?EXE/SetEnergyLevel`，值為 `OFF`、`Adjustment`、`Maximum`）。
- 完整跑完的收尾只送 `Energy OFF`，沒有關閉雷射（`/?EXE/Stop`），也沒有把衰減值歸零。`AutoRun.xaml` 結尾沒有 `AddLaserShutdownTask`（Energy OFF、PGConfig、Attenuator 0）那一組動作。
- 程式沒有檢查 OFF 指令的回傳值，也沒有讀回實測功率確認已歸零。

### 修正紀錄（2026-12-15，已實作、待實機驗證）
- **D16（STOP 收尾）**：`FlowControlStopCommand` 在 `_FlowControl.Stop()` 清空佇列後，立即 `AddLaserShutdownTask(...)` 排入雷射關閉，1 秒後重啟的排程器會執行它。
- **D17（完整跑完收尾）**：`FlowControl_Insert_AutoRun` 在編譯 `AutoRun.xaml` 後，於 `FlowStep Stop` 前插入整組雷射收尾（Energy OFF、衰減 0、Stop），再寫 `AUTORUN_END`。
- **方案 A**：`AddLaserShutdownTask` 抽出 `BuildLaserShutdownTasks(...)`，並新增「雷射 Stop」；連帶使連續流程結束、功率量測結束、離開程式、門檢也一併送 Stop。
- **D18（其他中斷路徑收尾）**：重啟 `CheckStatusAsync` 結尾被 `&& false` 停用的 `FlowControlStopCommand` hook，使所有中斷路徑（急停、門檢、未連線、未回 Home、軸極限等）都複用 D16 的完整 STOP 收尾（停軸＋清佇列＋關雷射＋重啟排程器）；並讓 `hasSafetyCriticalError` 改由 `ErrorCodeAlertWindowVM.ErrorCodeDatas`（目前啟用錯誤碼）以 `IsSafetyCriticalErrorCode` 推導，補上軸極限安全錯誤在初始化期間被遮蔽的缺口。

---

## 問題追蹤：產品開啟後第一次 AUTO RUN 雷射未激發（調查中）

### 使用者描述
- 產品第一次開啟後，登入 → RECIPE 頁 APPLY → HOME 頁 AUTO RUN，UI 看起來正常執行製程。
- 用雷射原廠 TOOL 檢查，雷射沒有收到產品的能量設定（EnergyLevel 衰減值或 Burst 很低），雷射沒有激發，第一個製程空跑。
- 第二次 AUTO RUN 正常激發。
- 第一次 AUTO RUN 前沒進過 LaserPage、沒按過雷射 Run；HOME 雷射連線燈號是亮的；沒有 log。

### 已確認的程式事實
1. 啟動時 `InitializeLaserControls()` 背景執行 `ConnectAsync()`，失敗只記一筆「連線失敗」log。
2. 專案 bin 內 `LaserControl.ini`：`DeviceModel=Default`、`ConnectionType=2`（HTTP）、`HWDevice=169.254.163.235`、`Port=8081`。`LaserManager` 將 `Default` 對應 `DefaultService`，不是 `EKSPLAService`。機台實際 ini 未確認。
3. APPLY（`ApplyRecipe`）只重算 `Attenuators`、`BurstCounts` 並建立 RecipeManager；寫入雷射的 `ApplyConfigAsync` 被註解掉。
4. AUTO RUN 開頭固定寫 Energy `OFF`、Attn `0`、Run、暖機 5 秒，全程沒有把 EnergyLevel 設為 `Adjustment` 或 `Maximum`。
5. 逐點的 Burst／Attn 只在該點陣列有值且與上一點不同時才送。
6. LaserPage 的 EnergyLevel／Attn／Burst 是本地初始值，不從雷射讀回，也不會自動套用。
7. `LaserTask` 在 `IsConnected=false` 時整段略過並標示成功；`WriteAsync` 失敗回傳 `-999`，呼叫端不檢查，因此失敗不會有 log。

### 尚未查到

- 第一次與第二次 AUTO RUN 指令序列相同，目前沒有程式證據解釋為何第二次正常（對應 T6）。
- 原「`BeamProfile` 子頁找不到 View／ViewModel」已由 T2 解答（畫面本體為 `Win_BeamView_DLL` 的 `BeamViewUserControl`）。

### 待確認

「5 個問題」已轉為總表 T1–T5；取得答案前不主動提出實作方案，結果回報後更新總表 T6。

## 部署與機台實測注意事項

把新版程式放到有接雷射的設備實測時，必須考慮：

### 部署方式
- 不能只複製單一 exe；它依賴同資料夾的 DLL，以及 `Files`、`DLL`、`x64`、`x86` 資料夾。
- 只改 `SimpleSuperbIN_472` 本身時，只覆蓋 `SimpleSuperbIN_472.exe`（選用 `.pdb`，錯誤訊息才有行號）；覆蓋前先備份機台原本的 exe。
- 若改到其他專案（Win_*_DLL），要一併覆蓋對應的 DLL。
- 檔名沿用機台上的 exe 名稱（AssemblyName 為 `SimpleSuperbIN_472`）。
- 第一次部署或機台資料夾不完整時，複製整個 `bin\x64\Debug`（或 Release），但排除 `Files\`，並在機台保留或建立 `Files\`、`Logs\`。
- 使用 x64 版（`bin\x64\...`），不用 x86。

### 不可覆蓋的機台資料
- `Files\superbcon.dat`：帳號、軸位置、LaserOffset 資料庫。
- `Files\*.ini`：`LaserControl.ini`、`IOCard.ini`、`BeamView.ini`、`EnergyMax.ini` 等機台設備設定。
- `Files\Recipes\`：機台自己的 Recipe 腳本（如 `Initialize.xaml`）。
- 開發機 `bin\...\Files` 內是測試用資料，不要帶到機台。

### 環境需求
- .NET Framework 4.7.2 以上。
- ACS SPiiPlus 驅動、Basler Pylon 或 SciCamSDK 驅動、Intel RealSense 驅動（機台通常已安裝）。
- Debug 版功能相同，但效能較慢、日誌較多；機台用 Debug 或 Release 屬追蹤項目 T11，沿用機台原本的版本。

### 實測流程
1. 覆蓋 exe，保留機台原本的 `Files\`。
2. 啟動後先確認登入、軸位置正常。
3. 依該待辦的實測清單逐項測試；結果回報後才更新總表狀態。
4. RecipeTrace（D19–D21）第一次執行會在機台產生記錄檔，位置依實測時的資料夾確認。

### 版本管理
- commit 與 push 由使用者自行輸入。
- 每次修改後檢查工作目錄與 commit 是否一致（`git status -sb`、`git diff --stat`）。
## 追蹤項目與待辦事項總表（唯一依據）

> 本節是追蹤項目（T）與待辦事項（D）的唯一依據。各章節內的「待辦」「待確認」只是背景說明；編號、狀態、依賴與負責，一律以本表為準。狀態變更時只更新本表。依賴欄與負責欄為推定，非原文件內容。更新日期：2026-12-16。

### 一、追蹤項目（待使用者或機台資料確認）

| ID | 主題 | 待確認內容 | 負責 | 狀態 |
|---|---|---|---|---|
| T1 | 第一次 AUTO RUN 空跑 | 機台 `Files\LaserControl.ini`（DeviceModel、ConnectionType、HWDevice） | 使用者 | 待確認 |
| T2 | 第一次 AUTO RUN 空跑 | BeamProfile 是哪個畫面、設定值存在哪裡（2026-12-15 讀碼確認）：BeamProfile 只是按鈕顯示文字，對應 BeamView（光斑量測）子頁，畫面本體為 `Win_BeamView_DLL` 的 `BeamViewUserControl`。設定值存於 `Files\` 下 INI 檔、非資料庫：①`BeamView.ini` `[BeamView]`（IsUse/Module/DeviceModel/HWDevice=IP/Port/ConnectionType/BeamViewAppPath/ProfileName）；②`<ProfileName>`（預設 `BeamViewProfile.ini`）`[Profile]`（PeakX/PeakY/XProfile/YProfile/ImageName）。讀入＝`BeamViewUserControlModel.Initialize`；寫回＝`SaveConfig()`（Initialize 結尾＋Save 按鈕 `SaveProfileCommand`）。頁面按鈕列 SAVE/SAVE AS 為 `Collapsed` 且 `CommandParameter="Laser.ProfileData"` 在 `SaveParameterCommand` 無對應 case（死按鈕，不參與儲存） | 使用者 | 已確認 |
| T3 | 第一次 AUTO RUN 空跑 | 第一次與第二次的 Attn、Burst（原廠 TOOL） | 使用者 | 待確認 |
| T4 | 第一次 AUTO RUN 空跑 | AUTO RUN 前後的雷射 State、EnergyLevel、HOME 輪詢顯示 | 使用者 | 待確認 |
| T5 | 第一次 AUTO RUN 空跑 | 雷射有沒有 Run 成功並完成 5 秒暖機 | 使用者 | 待確認 |
| T6 | 第一次 AUTO RUN 空跑 | BeamProfile 找不到 View/ViewModel；第二次正常的原因 | Copilot | 待 T1–T5 |
| T7 | 啟動後 HOME 出現執行中 | 機台 `Files\Recipes\Initialize.xaml` **存在**（2026-12-15 使用者附檔確認）。內容：①`FlowStep Start`；②DIO 初始化（DO Index 0＝Port 0, Bit 0=True、DO Index 1＝Port 0, Bit 1=True、Chuck 真空 OFF＝DO Index 16＝Port 2, Bit 0=False）；③`DelayStep 200ms`；④Home X（`RunBufferStep Buffer=ACSC_BUFFER_0`）；⑤Home Y（`RunBufferStep Buffer=ACSC_BUFFER_1`）；⑥`MotionStep Wait_Until_Stop`（X，DependencyAxis=Y）；⑦`MoveAxesStep` (0,0)；⑧`MoveAxesStep` (300,500) 待機位置；⑨`FlowStep Stop`／`Reset`。內容含 `DIOStep`、`RunBufferStep` 兩個 Step 型別（CLAUDE.md 現有 Step 清單未列，需另核對） | 使用者 | 已確認（2026-12-15） |
| T8 | 啟動後 HOME 出現執行中 | 啟動 log 有無 AddTask、Initialize 失敗或逾時 | 使用者 | 待確認 |
| T9 | 啟動後 HOME 出現執行中 | 第二次登入時 `_IsInitialized` 是否略過初始化 | Copilot | 待查程式 |
| T10 | 啟動後 HOME 出現執行中 | RemoteControl 連線後是否自動執行遠端 Recipe | Copilot | 待查程式 |
| T11 | 啟動後 HOME 出現執行中 | 實機用 DEBUG 還是 Release | 使用者 | 已確認：Release（2026-12-09 使用者回覆） |
| T12 | 雷射能量不歸零 | 跑完後實測功率的變化情況：雷射主機仍保持在 EMISSION 狀態（2026-12-15 使用者確認） | 使用者 | 已確認 |
| T13 | 雷射能量不歸零 | 功率從哪裡讀：透過雷射主機原廠軟件直接讀取雷射狀態（2026-12-15 使用者確認） | 使用者 | 已確認 |
| T14 | BeamView 20801 | 讀碼發現（2026-12-09）：<br>①`IsConnected` 是一次性旗標，只在 `Connect()` 成功設 true、`Disconnect()`／`Connect()` 開頭設 false；BeamView DLL 無 timer/heartbeat/重連，`CheckConnectionAsync` 只被 `Connect()` 呼叫一次；<br>②`SendRequestAsync` 吞掉所有例外回傳 ""，量測途中即時斷線不會反映到 `IsConnected`，`BeamViewTask` 仍標記成功；<br>③`CheckStatusAsync` 的 BeamView 段（4633）無「初始化中」保護（對比 EnergyMax `_IsEnergyMaxInitializing` 4616），`BeamViewUserControlModel._IsStarted` 為 write-only 死代碼；<br>④已確認出事機台為 **Release**：`RequestFlowAbortIfNeeded` 於 Release 會設 `_FlowControlAbort=true` 中止進行中流程（DEBUG 只 `Debug.WriteLine`）；<br>⑤`BeamViewAppPath` 為空時（Debug `bin\x64\Debug\Files\BeamView.ini` 即為空），`Call3rdAppCommand("BeamView")` 不啟動 exe、`CheckAppReadyAsync("")` 立即 return false → 自動連線第一關就 return、永不執行 `Connect()` → `IsConnected=false` → 20801，與 BeamView.exe 是否手動開啟無關。<br>⑥補述③（2026-12-10 讀碼確認）：`CheckStatusAsync` 內有 `suppressAbort = _IsInitializingRecipe && !_InitializationRecipeCompleted`（L4368）→ `ShouldAbortForErrorCode`（L5007）會抑制非安全錯誤（含 20801）中止；但 `StartBeamViewAutoConnect` 是背景 `Task.Run`（最長約 16s：`Delay(1000)`＋`CheckAppReadyAsync` 15s），與主流程不同步——一旦 `_IsInitializingRecipe=false`（finally）或 `_InitializationRecipeCompleted=true`（RunInitializeRecipeAsync 內）而 BeamView 連線未完成／已失敗，下個 100ms `CheckStatusAsync` tick 即 20801 + Release 中止；故現有「初始化保護」綁在 recipe 初始化完成、非綁在 BeamView 連線完成，此為 D11 初始化保護要補的缺口。<br>⑦（2026-12-13 讀碼＋實測）`Call3rdAppCommand` 的 `Process.Start(psi)` 直接以含雙引號的 `BeamViewAppPath` 當 `FileName`（未像 `CheckAppAlive`/`CheckAppReadyAsync` 先 `Trim('"')`），**實測確認引號不會導致啟動失敗**；正式機 beamview.exe 是被使用者手動關閉，非啟動失敗。<br>尚缺：<br>①【已確認 2026-12-13】正式機 `Files\BeamView.ini` 的 `BeamViewAppPath` **非空**（=`"C:\Program Files (x86)\Coherent\BeamView\BeamView.exe"`），故 ⑤「路徑空→不啟動」不適用正式機；<br>②【已確認 2026-12-13】20801 跳出時 BeamView.exe **未在執行**（正式機 beamview.exe 被關閉，手動開啟後排除，印證無自動重連缺口）；<br>③【已確認 2026-12-13】220mm AutoRun **未用到 BeamView**（`AutoRun.xaml` 無 `BeamViewStep`；`FlowControl_Insert_AutoRun` 硬編碼 `isUseBeamView=false`，`CheckDeviceConnections` 跳過 BeamView），但 `_CheckMachineStatusTimer`（100ms）→ `CheckStatusAsync` 的 BeamView 段**無條件**偵測 20801（僅判 `_BeamViewControlVM != null`，無 EnergyMax 的 `!_IsEnergyMaxInitializing` 保護）→ AutoRun 期間 20801 仍會 `RequestFlowAbortIfNeeded` → Release 設 `_FlowControlAbort=true` → **誤傷中止 AutoRun** | 使用者＋Copilot | 已確認根因（讀碼＋機台資料 ①②③ 齊全；D11 判不需處理，待 D11a 誤傷 AutoRun 修法） |
| T15 | Engineer Camera Jog shutdown | 讀碼發現（2026-12-07，2026-12-16 依實際 Jog 路徑重寫）：<br>**實際路徑**：Engineer 右側 Jog／Step 輪盤是 `MotionDashboard.xaml` 內的 `MotionUserControl`，送出 `AxisData`／`AxisEventData` 訊息，由 `MotionDashboardControlModel`（`Win_ACSController_472`）的 `Receive(AxisData)` 與 `HandleAxisEventData` 呼叫 `JogAxis`／`HaltAxis`／`MoveToPoint`；Jog 區 Stage Pos 文字框按 Enter 則走 `AxisFunction_MoveToPosition`。`MotionControlPanelModel`（舊版分析對象）全專案沒有建立者，`MainWindow.xaml` 中對應的 DataTemplate 已註解，屬死碼，先前針對它的發現不適用。<br>①`MotionControlService.JogAxis`／`HaltAxis`／`JogAxes`／`HaltAxes` 直接呼叫 ACS（`_acs.Jog`／`Halt`／`JogM`／`HaltM`），無 try/catch，呼叫端 `MotionDashboardControlModel` 也沒有，ACS 例外直接上拋；<br>②`App_DispatcherUnhandledException` 設 `Handled=false`，未處理例外會使程式結束；<br>③未註冊 `AppDomain.UnhandledException`／`UnobservedTaskException`，背景執行緒例外會無訊息消失；<br>④（新）`HandleAxisEventData` 的 Jog／Step 分支以 `AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis)` 取軸資料後直接讀 `axisData.IsEnable`、`axisData.Velocity`，找不到軸時 `axisData` 為 null 會 NullReferenceException；`HandleMotionTaskCommandMessage` 的 Halt 分支也有同樣寫法；<br>⑤速度無下限驗證（`StageSpeed` 為文字框輸入，沒有檢查）；<br>⑥Jog 路徑對所有軸都套用正負號（`StageSpeed` 或 `axisData.Velocity`），先前「X/Z/R 軸未套用方向速度」只針對死碼，不成立；<br>⑦`IsEnabled` 讀 `_axisStatusCache` 字典，與背景狀態掃描是否有鎖待確認；<br>⑧（2026-12-13 讀碼）AUTO RUN 製程進行中可切到 Engineer 頁並連續 Jog：Engineer 頁籤 `IsEnabled` 只綁 `SpPageEnabled_Engineer`（只看使用者權限），`SelectPageType` 切 Engineer 只設 `TabMainSelectedIndex`，無流程檢查（HOME 的註解亦預期製程中切頁）；實際 Jog 路徑只在軸未使能時自動呼叫 `EnableAxis`，**無 `_FlowControl`／`IsBusy`／AutoRun 判斷** → 製程中 Jog 會與 `AcsMoveTask` 同時對同一軸下指令；ACS 對「軸正在執行 Task 移動時收到 Jog」的行為（拒絕、中斷或丟例外）未查（需看 ACS DLL／實機），若丟例外會因①無 try/catch 上拋。<br>尚缺：事件檢視器堆疊、軸／方向、按住時間、速度設定、Debug/Release；是否清除死碼 `MotionControlPanelModel` | 使用者＋Copilot | 調查中（已讀碼，待當機資料） |
| T16 | RECIPE 220mm Wafer 當機 | 測試場景：Diameter=220、Stamp/Pitch=10。推論：①Stage 行程超出（路徑外圈超過軸軟/硬限位）→ ACS 例外→ 無 try/catch 導致程式結束（與 T15 同類型）；②LaserSetting 為 null（找不到 532）→ NullReferenceException；③預覽繪圖超出上限；④點數超過下游緩衝區上限；⑤輸入值無驗證。待確認：①當機時間點（Apply、AUTO RUN 移動、還是其他）；②Windows 事件檢視器 .NET Runtime 錯誤堆疊；③Pitch、Position X/Y、機台軸行程；④Debug/Release。期望結果：增加邊界檢查與例外處理（D23 或新待辦） | 使用者＋Copilot | 待確認（已分析，需當機資料） |
| T17 | BeamView.ini key 矛盾（2026-12-10 更正） | 更正前次描述：不是「兩 key 打架」。實際連線只讀 `HWDevice`／`Port`（`BeamViewUserControlModel.Initialize()` L50-51 → 餵給 `BeamViewAdapter(BeamViewIP, BeamViewPort)`）；`IniAppConfiguration.BeamViewIpAddress`（讀 `IPAddress`，L87）與 `IniAppConfiguration.BeamViewPort`（預設 `5000`，L90）在全 codebase 無任何呼叫者，是孤兒死代碼；`IPAddress` key 不存在於 ini、程式也不寫入。另 `PROJECT_STRUCTURE.md` L181 把 `IAppConfiguration` 描述成 BeamView IP/Port 來源，屬文件誤導 | Copilot | 待確認（是否移除死代碼／更正文件） |
| T18 | CANVAS DXF Position X/Y（`ChuckOffset`）與實際加工位置的關聯性（2026-12-13） | 讀碼發現：①Position X/Y 欄位綁 `AddtoChuckOffsetX/Y`；Add To Chuck 時是**絕對值**（存成該 DXF 的 `ChuckOffset`，`DXF_Settings_AddToChuckCommand`），Set 時是**增量**（`ChuckOffset += 欄位值`，`DXF_Settings_SetToChuckCommand`，欄位不清零），滑鼠拖曳寫入的也是增量（`MainWindow.xaml.cs` 的畫布滑鼠移動處理）。②預覽位置：控制項左緣 = `ChuckOffset − W/2`（`DxfCanvasCenterX − DxfBoundsLeft = W/2`），故 `ChuckOffset` 對應 DXF 外框**中心**，非左上角。③`ChuckOffset` 在程式中只用於畫布預覽位置、Set／Add、Log 顯示；DXF 頂點座標不含 `ChuckOffset`，AUTO RUN 加工位置 = RECIPE 頂點 + RECIPE 原點位置（目前 = `XY_Pos_LaserOffset`），不加 `ChuckOffset`（見決定 CC-G、CC-P）→ **`ChuckOffset` 目前不影響實際加工位置**。④程式無「Chuck 座標系」定義：無 Chuck 原點、尺寸、有效範圍；畫布（`MainWindow.xaml`、`DxfCanvasUserControl.xaml`、DXF DLL）搜尋未見 Chuck／Wafer 外框繪製（依關鍵字搜尋，未逐行讀全部畫布 XAML）；Add 前無範圍檢查，只檢查數量上限 `DXF_Count_Max`（預設 9，來源為設定檔 `DxfCountMax`）；Set 只作用於已 Add 且已選取的 DXF。⑤`ChuckOffset` 與 Stage 座標無換算關係。⑥（2026-12-16 讀碼確認）多張 DXF 在 AUTO RUN 時：`pathProvider` 對所有啟用 `RecipeManager` 的頂點只加 LaserOffset，各 DXF 以自己的 CAD 座標落在同一座標系，`ChuckOffset` 不參與；⑦`OffsetToChuck`（畫面 ToChuck X/Y）全專案沒有任何寫入者，恆為 (0,0)，只用來顯示；⑧Set 後 `AddtoChuckOffsetX/Y` 不會清零（`DXF_Settings_SetToChuckCommand` 沒有重設）。尚缺：使用者實際用途與預期（Position X/Y 是否應影響加工位置） | 使用者＋Copilot | 待確認（已讀碼，待使用者說明預期） |
| T19 | PFC（功率參數檔 `*.pfc`）資料的使用關聯（2026-12-16 讀碼） | 檔案來源：`<exe目錄>\supports\*.pfc`（只掃第一層，清單只存檔名；清單於初始化與 SAVE AS 後重建，非即時監看資料夾）。**三份獨立資料**：①HOME 圖 `MainWindowViewModel.PFCDataSeries_Home`：啟動時載入第一個檔名含 `532` 的檔（L2813–2814，`targetIndex=2`），之後不再更新；②ENGINEER 圖與 ENGINEER 換算 `MainWindowViewModel.PFCDataSeries`：ENGINEER 下拉選檔時載入（`SelectedPFCFileItem` L6400，`targetIndex=1`），只用於 `LaserCurrentAttenuator` 顯示（L6369）與雷射設定 SAVE 寫入 `AttnValue`（L2614）；③Recipe 加工 `RecipeManagePageModel.PFCDataSeries`：選雷射設定時由 `LoadPFCForCurrentLaser`（L397）載入，優先 DB `LaserSetting.PfcFile`，空白時依波長自動解析 `SPDA01_<波長>nm.pfc`；S/U 型蛇行的 Attenuator 由其 `TransferLaserEnergyToAttenuator`（L323）換算，**不跟隨 ENGINEER 下拉與 HOME 圖**。`PFCFileName` 為單一屬性，`LoadPFCFile` 不分 `targetIndex` 一律寫入，造成 HOME 標題與 HOME 圖不同步（實測 2026-12-16：標題 `SPDA01_532nm_20260602-1.pfc`，圖為 `SPDA01_532nm.pfc` 的近直線，100%≈548 mJ；ENGINEER 圖為 `...20260602-1.pfc`，100%≈498.5 mJ）。另 `MainWindowViewModel.TransferLaserEnergyToAttenuator`（L5211）無空資料防護（同 D26 類型）。尚缺：①DB `LaserSetting.PfcFile` 實際值（決定 Recipe 實際用哪個檔）；②已存 Recipe／AUTO RUN 執行時 Attenuator 是用產生當下的 `AttnValue` 還是執行時重算 | Copilot | 已讀碼，待查 DB `PfcFile` |
| T20 | 三色燈（右上角 `AlertTowerUserControl`）與實際控制三色燈的 DO 關係（2026-12-16 讀碼） | **顯示鏈**：硬體 DO 輪詢 → `OnIOControlStatusChanged`（`MainWindowViewModel.cs` L4348，逐 bit 把 `DOPorts[port*8+i].Value` 更新為硬體值）→ `SyncAlertTowerFromDOPorts`（L4993）→ `AlertTowerControlModel.RedState/YellowState/GreenState` → 500ms `DispatcherTimer` 切 `IsXxxLightOn` → `AlertTowerUserControl.xaml`（`MainWindow.xaml` L348）。`DOPorts` 來自 `IOControlService`（只收 `Type=="DO"`，依 DB `Dio_Setting` 順序）；`LoadDioSettings`（L4797）以 `Port=index/8`、`Bit=index%8` 建立，故 **`DOPorts[0..2]`＝Port0 Bit0/1/2＝紅/黃/綠（索引寫死於 L4995–4997，非名稱比對）**；蜂鳴器以名稱 `"三色燈BZ"` 查找（L3863），緊急停止另用 `DOPorts[3]`。**控制鏈**：①真的寫硬體：Recipe `DIOStep`→`IOTask`→`IIOAdapt.WriteBit(port,bit,0/1)`（`FlowStep.cs` L567）、DO 按鈕 `SetValueCommand`→`ToggleDO`→`IOService.WriteDOBit`、Recipe 頁真空（Port2 Bit0，`IOControlEventData`→`HandleIOControlEventMessage` L4244→`ToggleDO`）；②只改模型、不寫硬體：門檢（`CheckStatusAsync` L4504–4507 `DOPorts[0].Value=true`）、緊急停止（L4389–4395、L4466–4469 `DOPorts[3].Value=true`）、`ErrorCodeAlertWindowViewModel` 蜂鳴器（Log `SetIO`→L3858 設 `"三色燈BZ"` 的 `.Value`）。原因：`DioSettingModel.Value` setter（`Win_SuperBBase_DLL\Model\SQLite\SQLiteModel.cs` L183）只 `OnPropertyChanged`，不寫硬體；下次硬體輪詢事件會把模型值蓋回實際硬體值。<br>讀碼發現（皆未修改）：<br>①門檢／緊急停止／蜂鳴器三處只讓畫面變色，實體燈與蜂鳴器是否動作未知；<br>②`Initialize.xaml` 把 DO Index 0、1 設 True（T7），依寫死對應＝紅燈＋黃燈，是否合初始化本意待對照正式機 DO 名稱；<br>③畫面只有 Blink／Off（`SyncAlertTowerFromDOPorts` 只給 Blink 或 Off），`On` 僅測試命令 `AlertTowerTestCommand`（`StateCode` 0–7）會用；<br>④`IOControlModule.ToggleDO`（L43–61）以整個 Port 的位元遮罩當 `value` 呼叫 `WriteDOBit(port, bit, value)`，非 0/1；若驅動把非 0 視為 true，關掉一個 bit 而同 Port 其他 bit 仍為 1 時可能被寫成 ON（Advantech `WriteBit` 的 data 語意未確認）；另 `targetPort` 取該 Port 第一個 cell，Log 名稱可能不是目標 bit；<br>⑤`AlertTowerControlModel` L208、L239 的 Tick else 分支用 `RedState` 判斷黃燈／綠燈（計時器只在 Blink 時跑，實際走不到，屬寫錯）。<br>尚缺：①正式機 `Dio_Setting` 的 DO 000–007 名稱（Bit0/1/2 是否紅/黃/綠、Bit3 是否蜂鳴器；Debug DB 只有預設 `DO000…`）；②實機：開門、按緊急停止時實體燈與蜂鳴器是否動作；③Advantech `WriteBit` 對 data>1 的行為 | 使用者＋Copilot | 已讀碼，待正式機 DB 名稱與實機驗證 |

### 二、待辦事項

| ID | 分類 | 內容 | 依賴 | 狀態 |
|---|---|---|---|---|
| D1 | 加工中心 | 切換、清除、執行期值、「以 Camera 中心加工」按鈕（採提案 1：只記值，不自動切頁／不自動啟動） | 無 | 未開始 |
| D2 | 加工中心 | LaserOffset 三類使用處改用 RECIPE 原點位置 | D1、D3 | 未開始 |
| D3 | 加工中心 | 外框與外框中心計算、顯示寬 × 高 | 無 | 未開始 |
| D4 | 加工中心 | RP_PositionX/Y 唯讀；兩頁顯示加工中心與外框中心 | D1、D3 | 未開始 |
| D5 | 加工中心 | Camera 視角防呆；切到 HOME 彈窗提示 | D1 | 未開始 |
| D6 | 驗證 | Point 清單 X、Y、Z、R、T1 驗證 | 無 | 未開始 |
| D7 | 行程檢查 | 加工前讀 SLLIMIT/SRLIMIT 檢查 | D1、D3 | 未開始 |
| D8 | RECIPE | 加工行個別啟用／停用（RECIPE 頁最左「啟用」勾選欄；停用行變灰；需重新 APPLY；AUTO RUN 與連續模式只用啟用行；全部停用時提示並不啟動） | 無 | 已完成，實測 OK（`1f5a633`） |
| D9 | 既有問題 | UType 分支仍用舊 SnakeRows | 無 | 已修正：UType 分支改傳 `rows`（`RecipeManagePageModel.cs` L188），並將 row1 的 Energies/BurstCounts 由 `row0Pts.Count` 改為 `row1Pts.Count`；待實機驗證 |
| D10 | 既有問題 | Pitch 為負的警告誤寫 Diameter 且不中止 | 無 | 已修正：三項負值檢查各自送出正確欄位名，且任一負值即 `return` 中止；待實機驗證 |
| D11 | 既有問題 | BeamView 20801 自動重連／自動重啟 beamview.exe（根因修法 B，治②「exe 被關閉＋無重連」） | 無（T14 已確認根因） | 已確認無問題，不需處理（2026-12-15） |
| D11a | 既有問題 | BeamView 20801 誤傷修正：`CheckStatusAsync` 的 BeamView 段加「僅在流程真的用到 BeamView 時才中止」保護（或比照 EnergyMax `_IsEnergyMaxInitializing`），避免誤傷 AutoRun | 無（T14 已確認根因；待使用者指示） | 待確認後才進行（使用者指示，與 D11 分開） |
| D12 | HOME 頁 | 切回 HOME 恢復綠點與進度 | 無 | 已實作，待實測（`ee2f663`，已 push） |
| D13 | 介面 | Snap Windows 捲軸 | 無 | 已完成，已 push（`122b830`） |
| D14 | 啟動流程 | 初始化逾時或中止時清佇列 | T7、T8 | 已實作，建置通過，待實測 |
| D15 | 啟動流程 | 初始化完成判斷不受 Reset 影響 | T7、T8 | 已實作，建置通過，待實測 |
| D16 | 雷射收尾 | STOP 時直接排入雷射關閉 | T12、T13 | 已實作，待實測（2026-12-15） |
| D17 | 雷射收尾 | 跑完收尾加 Energy OFF、衰減 0、Stop | T12、T13 | 已實作，待實測（2026-12-15） |
| D18 | 雷射收尾 | 其他中斷路徑的雷射收尾 | D16 | 已實作，待實測（2026-12-15） |
| D19 | RecipeTrace | 記錄格式與檔案 | 無 | 已完成，實測 OK（`a23ce70`，已 push） |
| D20 | RecipeTrace | 保存登入帳號 | 無 | 已完成，實測 OK（同上） |
| D21 | RecipeTrace | 載入、儲存、AUTO RUN 處加入記錄 | D19、D20 | 已完成，實測 OK（同上） |
| D22 | RecipeTrace | 記錄加工中心與外框參數 | D1、D3、D21 | 暫不做（使用者指示） |
| D23 | Camera Jog | Jog／Halt 路徑（`MotionDashboardControlModel`、`MotionControlService`）加入例外處理與記錄，並補上 `AppDomain.UnhandledException`／`UnobservedTaskException` 記錄；修正 `HandleAxisEventData`（Jog／Step）與 Halt 分支 `axisData` 可能為 null；加工前邊界檢查（＝D7）；點數與輸入值驗證；死碼 `MotionControlPanelModel` 是否清除待決定 | T15、T16、D7 | 未開始 |
| D24 | Engineer 頁面 | To Camera／To Laser「有效狀態指示」（位置型）：存在有效工具（`MotionToolLastMotion`）且兩軸 `|Stage 目前讀值 − 錨點| ≤ 0.001` → 綠；偏離 >0.001（Jog／移動中）→ 藍；未按過 → 無色。錨點＝按下時捕捉的目標讀值（`Stage + delta`），避開對加工中心的依賴。Jog 回錨點 ±0.001 內自動回綠；Camera／Laser 互斥（單一有效工具）。UI：`MainWindow.xaml` 兩顆 RadioButton 綁定顏色（`GroupName` 已保證互斥） | 無 | 未開始 |
| D25 | RecipeTrace | HOME 頁右側 Log 視窗下方新增 RECIPE 視窗，即時同步顯示 RecipeTrace（最近 100 筆、啟動載入今日記錄、僅 HOME 頁、內容截斷加水平捲軸、Operator 可見） | D19–D21 | 已實作、建置通過，待實機確認 |
| D26 | 既有問題 | Recipe 頁 S型/U型蛇行 → `TransferLaserEnergyToAttenuator` 對空 PFC 取 `points[0]` 拋 `ArgumentOutOfRangeException`（正式機 crash）：`74a2e1a` 改回傳 0 並紅字顯示 Attenuator、`LoadPFCFile` 缺檔改送 Log；`fd32072` 讓 `PfcFile` 空白時依波長自動解析 PFC | 無 | 已實作，待實機驗證 |
| D27 | 既有問題 | `MotionDashboardViewModel` 未初始化（`MotionData.ini` 停用）時 NRE：`54a1558` 已蓋 `SetAxes` HOME/EnableAxes；尚缺 `CheckDeviceConnections` 與各流程 `SetAxisDataAsDefault()`／`AxesEnabledCommand.Execute(null)` 的 null 防護（見 `docs/ANALYSIS_MotionDashboardViewModel_NullRef.md`） | 待使用者指示 | 部分實作（`54a1558`），待補完整 |
| D28 | PFC 顯示 | 修法 B（使用者 2026-12-16 選定）：ENGINEER 下拉選檔時同步更新 HOME 圖與 `PFCFileName`（`SelectedPFCFileItem` setter 的 `LoadLaserSettingPFC(..., 1)` 改 `targetIndex=0`，`MainWindowViewModel.cs` L6400）。只影響顯示，不改變 Recipe 加工資料（見 T19）。改程式前須先單獨向使用者確認 | T19 | 已實作（L6400 `targetIndex` 1→0），建置通過，待實測（2026-12-16） |

### 三、依賴稽核註記（2026-12-13）

- D5 捆綁兩種不同依賴：「Camera 視角防呆」依賴 D1 的切換按鈕；「切到 HOME 彈窗提示（沿用 RECIPE）」不依賴 D1。項目層級列「D1」仍正確，如需拆細可再分項。
- D14／D15（依賴 T7、T8）與 D16／D17（依賴 T12、T13）的 T 依賴屬「機台情境確認」性質，非硬性程式依賴：D14「逾時不清佇列」、D16「STOP 無收尾」等缺陷在程式碼已可靜態確認，T 項資料用於確認機台實際命中與優先順序。
- D14／D15 已實作（2026-12-15）：D14 在 `RunInitializeRecipeAsync` 的 `!completed` 分支補 `_FlowControl.Stop()` 清殘留佇列；D15 將 `WaitInitializeRecipeFinishedAsync` 的完成判斷改為訂閱 `_FlowControl.TaskCompleted` 獨立累計完成數，不再依賴會被 Flow Reset／Stop 歸零的 `FinishedTaskCount`／`QueueTaskCount`。