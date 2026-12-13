# 機台 superbcon.dat 分析記錄

- 日期:2026-12-13
- 來源檔案:`D:\GoogleDrive\上儀\Projects\SPDA01 半導體研究院\test 20261210\superbcon.dat`(使用者提供,2026/12/10 測試機台)
- 檔案性質:**SQLite 資料庫**(檔頭 `SQLite format 3`),88 KB,即程式執行期 `Files\superbcon.dat`
- 讀取方式:因原始路徑含中文,先複製到 `%TEMP%\superbcon_probe.dat` 再用 Python `sqlite3` 讀取;中文欄位為 **Big5(繁中)** 編碼

---

## 1. 資料表總覽(13 張)

| 表 | 筆數 | 內容 |
|---|---|---|
| `Account` | 6 | 帳號/密碼/權限(密碼明文) |
| `AuthorityByUserLevel` | 13 | 13 個按鈕的 Admin/Engineer/Operator 可見性 |
| `motion_positions` | 26 | **軸位置資料(關鍵)** |
| `Laser_Setting` | 3 | 355/532/1064nm 三組雷射參數 |
| `PWMeasurement` | 4 | 三波長 + TestMeasurement 功率掃描設定 |
| `recipe_list` | 4 | 配方清單(含 SPDA01-S / SPDA01-U) |
| `error_list` | 75 | 完整錯誤碼表(中英對照) |
| `motion_setting` | 45 | X/Y/Z/R/T1 軸 encoder 與 limit 暫存器定義 |
| `dio_setting` | 96 | DI/DO/FLAG 點位定義 |
| `gauge_limits` | 28 | 溫度/壓力等量測上下限 |
| `statistics` | 9 | 雷射/開機/加工/待機時數計數 |
| `LCI_Galvo_Control` | 4 | LCI 振鏡控制參數 |
| `SuperbCON2.0_parameter` | 0 | 空表 |

---

## 2. 與進行中追蹤項目直接相關的發現

### 2.1 motion_positions 證實 RECIPE 頁 Position 來源

```
XY_Pos_LaserOffset      = (235.0064, 338.2903, 77.1468)   ← 即截圖 Position X/Y
XY_Pos_LaserOriginal    = (235.0864, 339.8303)
Pattern Origin reference= (225.0064, 328.2903)            ← LaserOffset − (10, 10)
Pattern center          = (235.0064, 338.2903)            ← 同 LaserOffset
XY_Pos_CameraOffset     = (144.925, -1.78)
XY_Pos_Camera_Chuck_Center = (391.07635, 338.1653, 77.1468)
Chuck_Left/Right        = (291.4861 / 490.6666, 338.8893)
Chuck_Top/Bottom        = (392.8336, 437.9498 / 238.3808)
XY_Pos_PrecitechOffset  = (-188.7922, 87.3232)
T1_Pos_P0               = t1 = 0
T1_Pos_P1               = t1 = 6900
Z_Pos_Scanner_WorKDis   = z = 362.71
Z_Pos_CCD_WorkDis       = z = 77.1468
```
- 這是**真機實測資料**,非 Debug 假資料。
- `XY_Pos_LaserOffset` 即 RECIPE 頁「Position X/Y」的來源(`XY_Pos_LaserOffset` 由 `MainWindowViewModel.SelectPageType` 帶入,不參與 CHIP 計算)。

### 2.2 recipe_list 確認 CHIP 分析的配方條件

```
ABC            : dxf_num=5,  obj_num=162
Recipe_003     : dxf_num=1,  obj_num=78
SPDA01-S       : path_type=1, diameter=200.0, pitch 10×10, posx=70, posy=270, delay=1000, laserSetting='SPDA01_001'
SPDA01-U       : path_type=2, diameter=10.0, pitch 10×10, posx=70, posy=270, delay=1000, laserSetting='SPDA01_001'
```
- `SPDA01-S` 的 `diameter=200 / pitch 10×10` = 先前算 277 顆的 200mm wafer、10mm chip 條件,完全吻合。

### 2.3 error_list 直接對應 T14/D11 與 T15/T16

- **`20801` = BeamView 未連線**(`BeamView 未連線`,Warning - Stop)→ 正是 T14/D11 追蹤的 BeamView 連線問題。
- **`20701` = Energy Max 未連線**(Warning - Stop)。
- **`15303`~`15356`** = X/Y/Z/R/T1/T2 軸硬體/軟體極限錯誤(分「加工中」與一般)→ 對應 T15(Stage 超程)、T16(220mm 當機)的推論。
- **`15309`/`15319`** = X/Y 軸尚未 HOME。
- **`20101` 雷射未連線、`20201` 振鏡未連線、`20301` 平移台控制器未連線、`20401` 相機未連線、`20601` I/O Board 未連線** — 完整連線檢查清單。
- 完整 75 筆錯誤碼見第 3 節。

---

## 3. error_list 完整解碼(75 筆)

| code | level | type | descriptions |
|---|---|---|---|
| 10601 | 嚴重異常 Alarm | I/O Board | 觸發緊急停止按鈕 |
| 10602 | 嚴重異常 Alarm | I/O Board | 解除緊急停止按鈕,尚未重置 |
| 10603 | 嚴重異常 Alarm | I/O Board | 已重置,尚未 POWER ON |
| 15102 | 警告停機 | 雷射 | 雷射 Key Switch 未開啟 |
| 15303/15304 | 警告停機 | Stage | X 軸硬體負/正極限 |
| 15305/15306 | 警告停機 | Stage | X 軸軟體負/正極限(加工中) |
| 15313/15314 | 警告停機 | Stage | Y 軸硬體負/正極限 |
| 15315/15316 | 警告停機 | Stage | Y 軸軟體負/正極限(加工中) |
| 15323/15324 | 警告停機 | Stage | Z 軸硬體負/正極限 |
| 15325/15326 | 警告停機 | Stage | Z 軸軟體負/正極限(加工中) |
| 15333/15334 | 警告停機 | Stage | T1 軸硬體負/正極限 |
| 15335/15336 | 警告停機 | Stage | T1 軸軟體負/正極限(加工中) |
| 15343/15344 | 警告停機 | Stage | T2 軸硬體負/正極限 |
| 15345/15346 | 警告停機 | Stage | T2 軸軟體負/正極限(加工中) |
| 15353/15354 | 警告停機 | Stage | R 軸硬體負/正極限 |
| 15355/15356 | 警告停機 | Stage | R 軸軟體負/正極限(加工中) |
| 15309/15319 | 警告停機 | Stage | X/Y 軸尚未 HOME |
| 15610 | 警告停機 | I/O Board | 門板開啟 |
| 15631 | 警告停機 | I/O Board | 夾爪氣壓異常 |
| 20025~20034 | 警告不停機 | 軟體 | 加工暫停(未知/逾時/人員/顏色/角度/面積/尺寸/跨線/起始點/塑膠頭) |
| 20101 | 警告停機 | 軟體 | 雷射尚未連線 |
| 20201 | 警告停機 | 軟體 | 振鏡控制器尚未連線 |
| 20301/20302 | 警告停機 | 軟體 | 平移台控制器/驅動器尚未連線 |
| 20401/20402 | 警告停機 | 軟體 | 相機/調光器尚未連線 |
| 20501 | 警告停機 | 軟體 | 測距儀尚未連線 |
| 20601 | 警告停機 | 軟體 | I/O Board 尚未連線 |
| 20701 | 警告停機 | 軟體 | **Energy Max 未連線** |
| 20801 | 警告停機 | 軟體 | **BeamView 未連線** |
| 30011 | 警告不停機 | 軟體 | 機台尚未復歸完成 |
| 30090/30091 | 警告不停機 | 軟體 | 檔案儲存/讀取失敗 |
| 30305~30307 | 警告不停機 | Stage | X 軸軟體負/正極限、尚未激磁 |
| 30315~30317 | 警告不停機 | Stage | Y 軸軟體負/正極限、尚未激磁 |
| 30325~30327 | 警告不停機 | Stage | Z 軸軟體負/正極限、尚未激磁 |
| 30335~30337 | 警告不停機 | Stage | T1 軸軟體負/正極限、尚未激磁 |
| 30345~30347 | 警告不停機 | Stage | T2 軸軟體負/正極限、尚未激磁 |
| 40022 | 製程進行 | 軟體 | 製程進行中 |
| 50023 | 完成待機 | 軟體 | 製程完成 |
| 50024 | 完成待機 | 軟體 | 機台復歸完成(加工中止) |
| 50610 | 完成待機 | I/O Board | 門板開啟 |
| 50611 | 嚴重異常 Alarm | 通訊Meter | 壓力錶頭壓力異常 |

---

## 4. 其他關鍵表內容

### Account(密碼明文)
```
Admin/1234(ADM)  Engineer/4567(ENG)  Operator/7891(OP)
OP1/456(OP)      ENG/846(ENG)        TEST5/456(OP)
```

### Laser_Setting
```
SPDA01_355nm : RepRate=5, pfc=SPDA01_355nm.pfc, Attn=0,    Energy=100, 355nm
SPDA01_532nm : RepRate=5, pfc=SPDA01_532nm.pfc, Attn=7.71, Energy=30,  532nm
SPDA01_1064nm: RepRate=5, pfc=SPDA01_1064nm.pfc, Attn=0,   Energy=300, 1064nm
```
(EnergyLevel 皆 OFF)

### PWMeasurement
```
Measurement355nm : 0→100 step 10, Emitted=100,   Meas=10000, Cooling=100
Measurement532nm : 0→100 step 10, Emitted=10000, Meas=10000, Cooling=10000
Measurement1064nm: 0→100 step 10, Emitted=100,   Meas=10000, Cooling=100
TestMeasurement  : 0.01→0.001 step 1
```

### motion_setting(45 筆)
X/Y/Z/R/T1 各一組 `STAGE_*` ENCODER + `*_R_LIMIT/_L_LIMIT/_SRLIMIT/_SLLIMIT/_ACCELE/_ENABLED/_INPOS/_MOV` STATUS 暫存器;`axis_idx` 標示對應軸。

### dio_setting(96 筆)
- DI:急停、門檢、平移台電源啟動、Z軸Alarm、DI004~DI031(未命名)
- DO:三色燈紅/黃/綠/BZ、DO004~DO015、CHUCK吸真空、DO017~DO031
- FLAG00~FLAG31(32 個內部旗標)

### gauge_limits(28 筆)
溫度錶1~8、壓力錶1~3、BT/CPUMT/CPUT/LDT/SHGT/THG1T/TSTL/C/CWE/SHGD/D1H/HH/UH/EXTP/RMSM(0,2,4)。

### LCI_Galvo_Control(4 筆)
`LCI_Contorl_001`、`LCI_Galvo_Control_001`、`ERTRE`、`1111`(測試資料,含重複資料)。

---

## 5. 觀察與待辦

1. **密碼明文儲存** — `Account.Password` 直接存明文,屬既有設計,先不動,可列入日後資安追蹤。
2. **BeamView 20801 已有正式錯誤碼** — `error_list` 內建 20801「BeamView 未連線」,確認這是預期錯誤,呼應 T14/D11 的修法方向(見 `docs/HANDOFF_2026-12-10.md`)。
3. **T15/T16 仍待機台實測資料** — 本 DB 的 `motion_positions`/`recipe_list` 提供座標與配方條件,但 220mm 當機的實際觸發錯誤碼需看機台當下 log(程式 Log 非此 DB)。
4. **編碼注意** — DB 中文欄位為 Big5;若日後用程式讀取分析,需以 Big5 解碼,UTF-8 終端會顯示亂碼。
