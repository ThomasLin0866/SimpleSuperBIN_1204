# Mapping2D_*（2D 精度補償 Mapping）

位置：`MainWindowViewModel.cs` 命令 1992–2249、清單初始化 2694–2700、欄位／屬性 5721–5828、命令宣告 6326–6328；UI 在 `MainWindow.xaml` 約 1501–1629（"2D Mapping Settings"）；Model 在外部 repo `Win_ACSController_472\Model\MappingModel.cs`。

## 結論：目前整組功能是停用狀態（死碼）
三個命令 `Mapping2D_MapFuncCommand`、`Mapping2D_MapStartCommand`、`Mapping2D_MapStart_Act` 的 lambda **開頭都是註解「//須重新設計」加 `return;`**，其後所有程式碼不可達（編譯器應有 CS0162 警告）。按下 UI 按鈕（MapOpen／MapClose／MapStart／MapCheck／Previous／Next／Abort）**什麼都不會發生**。以下為停用前的設計意圖，依程式碼還原。

## 1. UI 與屬性
| 屬性 | 預設 | 說明 |
|---|---|---|
| `Mapping2D_StartX／StartY` | 40.704／140.340 | 參考起點（mm） |
| `PitchX／PitchY` | 15／15 | 間距 |
| `CountX／CountY` | 21／21 | 點數（共 441 點） |
| `Mapping2D_ZoneList` | "Null"、"Zone Camera - Stage"、"Zone Laser - Camera" | 補償區（索引 0／1／2），預設 0 |
| `Current_Row／Col／Msg` | — | 進度與提示文字 |
| `CanPre／CanAbort／CanNext`、`HaltMapping2DProcess` | false | 按鈕啟用狀態、等待使用者按 Next 的旗標 |

按鈕：MapClose／MapOpen → `Mapping2D_MapFuncCommand`（參數 Close／Open）；MapStart／MapCheck → `Mapping2D_MapStartCommand`（參數 Write／Check）；Previous／Abort／Next → `Mapping2D_MapStart_Act`（參數 "Previous"／"Abort"／"Next"）。

## 2. 設計流程（停用前）
**MapOpen／MapClose**（`MapFuncCommand`）：
- 先寫 `INIPOSX/INIPOSY`；依 Zone 索引組 ACSPL+ 文字：
  - Open：`enable (0,2)`、`ptp/ve` 到起點、`ERRORMAPN2D/a` 建立 MapZone_0/1（索引 1）或 MapZone_2/3（索引 2）、`ERRORMAPON`。
  - Close：`ERRORMAPOFF` 對應 zone。
- 以 `WriteRunBuffer(text, 5)` 寫入 buffer 5（未見 Run 呼叫）。

**MapStart／MapCheck**（`MapStartCommand`，async）：
```
VisionControlVM.StartAcquisition()
new MappingModel → CanAbort=true, CanNext=true
移動到起點 → 提示「請確認視覺中心位於Mark中心後按下Next」→ 等 HaltMapping2DProcess（輪詢 100 ms）
Write 模式：以目前 Stage 位置更新 StartX/StartY
InitialRefferencePointArray(Start, Pitch, Count)
建立 Logs\Mapping2D_yyyyMMdd.csv（Check 模式為 Mapping2D_Check…）
for row in CountY:  y = Ref_1D_Y[row]；排入 AcsMoveTask(Y 軸移動 + Wait_Until_Position)
  for col in CountX: x = Ref_1D_X[col]；排入 AcsMoveTask(X) → 等使用者對準 Mark 按 Next
	 delta = 目前 Stage − (x,y)；存 Delta_X/Y_Array；追加 CSV；Write 模式逐點寫入 MAPZONEn_* 變數
  Abort（CanAbort=false）則 break
MappingModel.WriteMapZoneToACS(out msg)
```
**Next／Previous／Abort**（`Mapping2D_MapStart_Act`）：Next 解除 Halt；Abort 解除 Halt 並關閉三個按鈕。

## 3. MappingModel（Win_ACSController_472，184 行）
- `InitialRefferencePointArray(startX, startY, pitchX, pitchY, countX, countY)`：清空後以雙迴圈填入 `Ref_1D_X/Y_PointArray` 與 `Delta_X/Y_Array`。
- `SetRefAndRealPointArray(filePath, hasTitle, countX, countY, out err)`：讀**以 Tab 分隔**的檔案（參考 X/Y、實際 X/Y），檢查筆數＝CountX×CountY。
- `CalculateDeltaPointArray`：Delta = Real − Ref（四捨五入 6 位）。
- `WriteMapZoneToACS`：以 `GetDBufferIndex` 取 D-buffer，`WriteVariable` 寫入 `MAPZONE0/1_CORRECTIONTABLE_SPC`（Delta X／Y）與 `MAPZONE0/1_REFAX0/1_POSES_SPC`（參考座標）。

## 4. 疑點／風險（讀碼所得，未實測）
1. **整組停用**：見上。若要重啟需重新設計（作者註解）。重啟時下列問題都會浮現。
2. **`MappingModel.InitialRefferencePointArray` 把「1D 軸座標」做成 CountX×CountY 長度**：`Ref_1D_X`、`Ref_1D_Y` 各有 441 筆，且 `Ref_1D_Y[0..20]` 全是 `StartY`（r=0），所以命令中 `Ref_1D_Y[row]` 永遠等於 StartY，Y 方向不會前進；`Ref_1D_X[col]` 只有前 21 筆正確。這和 ACS ERRORMAPN2D 需要的軸向 1D 序列（長度 CountX／CountY）不同。
3. **Delta 索引用 `CountY` 當列寬**：`col + row * CountY`，應為 `CountX`；X、Y 點數不同時會覆蓋／越界。
4. **MapStart 的 case 與 UI 參數不一致**：XAML 的上一步按鈕參數是 `"Previous"`，程式判斷 `"Pre"`，Previous 永遠不會觸發（且 Previous 也只改 Row／Col 並沒有真正回退，`CanPre` 啟用後只被設成 false）。
5. **Zone 邏輯錯置**：Write 模式在 Zone=1 時，X 座標卻寫到 `MAPZONE2/3_REFAX0`（應為 0/1）；correction table 寫入的是 `x`、`y`（絕對座標）而非 `deltaX`、`deltaY`。
6. **Zone 2 的 ACSPL 使用 MAPZONE0/1_CORRECTIONTABLE_SPC**（行 2066、2069）而非 2/3，疑似複製貼上錯誤。
7. **CSV 格式不一致**：標題用逗號，資料用 Tab；`Check` 與 `Write` 同名規則下用 `File.Delete` 直接覆蓋當日檔案。`Logs` 資料夾不保證存在（只有儲存 Log 時才建立），`File.WriteAllText` 可能丟 `DirectoryNotFoundException`。
8. **async RelayCommand 無例外處理**；`VisionControlVM.StartAcquisition()` 沒檢查 null；`_AcsControllerService.IsConnected` 未連線時直接靜默跳過。
9. **UI 執行緒上 `while (HaltMapping2DProcess) await Task.Delay`**：Abort 需手動解除；視窗關閉或 Dispose 時沒有取消，可能卡住（死碼，影響為假設）。
10. **排入 FlowControl 的 Task 與同步 `Command()` 混用**：`AcsMoveTask` 是排隊執行，而同一迴圈內立刻讀取 `StagePosXValue`／寫 ACS 變數，不會等待佇列中的移動完成，存在時序問題（重啟時需改成等待）。
11. 預設值 `StartX=40.704`、`StartY=140.340` 與 XAML `FallbackValue` 同步寫死，為機台特定值。
12. CLAUDE.md 未提及 Mapping2D；`EXT_Win_ACSController.md` 對 `MappingModel` 的描述「`Mapping2D_*` 命令使用」需補註「目前已停用」。
13. `MapOpen`／`MapClose` 同樣停用，但 `ERRORMAPON` 屬於控制器端狀態：若先前曾以舊版啟用，目前沒有 UI 方式可關閉，需靠 ACS 工具（假設，未驗證）。
