# Win_DXFConverter（DXF 解析／畫布／ACSPL 轉換）

路徑：`C:\cs_projects\Win_DXFConverter\Win_DXFConverter\`

## 0. 版本狀態（2026-12-04 核對，僅 `git fetch`，**未 pull**）
| | commit | 日期 | 作者 | 說明 |
|---|---|---|---|---|
| 本機 HEAD | `da2725f` | 2026-06-25 | ShawnHsuSuperBIN | fix |
| `origin/main` | `caaf5a6` | 2026-11-27 | WilburLin | 更新至 1.0.0.3 |

本機 behind 4、ahead 0、工作區乾淨。落後的 commit：`73d60df`（11-18，優化讀取／繪圖效能，加入存檔原點／Offset 處理）、`357de49`（11-27，`IgnorePointEntities`）、`ff225ea`（11-27，`SelectObjects` 批次選取與 Handle 查詢表）、`caaf5a6`（11-27，1.0.0.3）。

**刻意不更新**：`73d60df` 把 `SaveDxfFile(ulong, string)` 改為 `SaveDxfFile(List<ulong>, string, string recipeName = "")`，主程式 `MainWindowViewModel.cs` 約 4717 行仍以 `ulong`（`cell.Handle`）呼叫，更新後 CS1503。採用新版前需同步修改呼叫端，並與 WilburLin 確認原點／Offset 行為差異（見 CLAUDE.md 第 12 節）。

## 1. 專案
| 專案 | 類型 | 主程式引用 | 說明 |
|---|---|---|---|
| `Win_DXFConverter_DLL` | Library v4.8 | ✅ | **主力**。IxMilia.Dxf + Clipper2。`DxfCanvasUserControlModel`(2660 行)、`DxfParserService`(1236)、`ACSPL_Converter`(659) |
| `Win_DXFConverter_472` | WinExe v4.8 | ❌ | 引用 `_DLL` 的獨立測試視窗（名稱 472 但 target 為 v4.8） |
| `DXFService` | Library v4.8 | ❌ | **另一套實作**，使用 `netDxf`；`Core\{Interface,Model,Service,Helper}` + `UI`，`DxfCanvasUserControlModel` 1262 行 |
| `Win_DXFConverter` | WinExe v4.8 | ❌ | 引用 `DXFService` 的測試視窗 |

→ 同一 repo 內並存**兩套 DXF 實作**（IxMilia 版 vs netDxf 版），主程式只用 IxMilia 版（`Win_DXFConverter_DLL`）。

## 2. Win_DXFConverter_DLL 結構
```
DxfCanvasUserControlModel : NotifyObjectBase     ← 畫布 ViewModel（載入/存檔/縮放/選取/高亮/分割路徑）
   ├─ DxfParserService.Parse(file, out version, NeedCombineOpenLine, isNeedClipper, clipperType, fillDirect, numText, step, sortFlag, isIncludeContour) → List<DxfModel>
   │     內含 CombinedEntitieIfOpen（開放線段合併）、ArcToBulge、GetArcMergeType、GetGroupCenter
   ├─ DxfWriterService.SaveToFile(IEnumerable<DxfPathInfo>, DxfAcadVersion, path)
   ├─ ACSPL_Converter（DxfPathInfo → ACSPL+ LCI 程式碼：ToString_SET_LCI / ToString_DxfPath / ToString_END_LCI；
   │        模式 Enum_ACSPL_Converter_Mode（含 PULSE）；圓角補償 ArcSmoothCornerHelper、加速偏移線 AccelerationShift）
   ├─ DxfConvertToACS / AcsplCodeGenerator（舊版：Line/Arc/Circle/LwPolyline → PEG 程式碼）
   └─ DxfRangeSize、LabViewDxfPath（COM 可見介面 IDxfRangeSize / ILabViewDxfPath，供 LabVIEW 取用，含固定 GUID）
```
- 公開成員（節錄）：`DxfDrawables`、`World_Offset/World_Delta`、`DxfBounds`、`AllParsedModels`、`ClosedPolylineDirectionMode`、`HighLightObject(index|handle|handle[])`、`SplitPath(handle, startOffset)`、`ACSPL_LCI_SetParameters`、`ACSPL_LCI_GetCodeString(mode, pulseWidth, interval)`、`LoadDxfFile()`、`LoadDxfFiles(dir)`、`SaveDxfFile(...)`、`Clone()`、事件 `OnExportCanvasRequested`。
- 軸／雷射參數（`ACSPL_LCI`）：X/Y 軸 VEL/ACC/DEC、PTP 起點、延伸線（方向／長度）、脈衝寬度(ms)、間距(mm)。

## 3. 主程式整合
- `SimpleSuperBIN_472.csproj` 引用 `Win_DXFConverter_DLL.csproj`，並另有 NuGet `IxMilia.Dxf`。
- `CanvasPageModel`：建立 `DXForgVM` 與 `DXFVM` 兩個 `DxfCanvasUserControlModel`（原始 DXF／加工用 DXF）；`LoadDXForgCommand` / `LoadDXFCommand`；約 310–325 行 `LoadDxfFile`。
- `MainWindowViewModel`：約 2489 行 `DXFVM = new DxfCanvasUserControlModel()`；979–988 行 Load/Save/設定 ACS 軸/`ACSPL_LCI_GetCodeString`（目前以 `MessageBox` 顯示）；
  約 4694–4724 行 `LoadDXFFile`：逐 cell 以 `DXFVM.SaveDxfFile(cell.Handle, "<DxfTempFilePath><SegmentName>.dxf")` 輸出，再用暫存 `tmpDXFVM.LoadDxfFiles(DxfTempFilePath)` 載入並 `SaveDxfFile(AllParsedModels.SelectMany(m => m.Paths).ToList(), ".../ProcessFile.dxf")` 合併。

## 4. 疑點／風險（未驗證）
1. 與 `origin/main` 相差 4 個 commit，且新版 API 與主程式不相容（見第 0 節）；升級需同步改呼叫端並實測原點／Offset。
2. 兩套 DXF 實作（IxMilia 版與 netDxf 版 `DXFService`）並存，主程式只用前者，後者疑似未維護。
3. `DxfCanvasUserControlModel`（2660 行）職責過多（載入、繪圖、選取、轉換 ACSPL），且在 ViewModel 內使用 `Brush`、`RenderTargetBitmap` 等 WPF 型別，違反 CLAUDE.md MVVM 規範。
4. `DxfConvertToACS` / `AcsplCodeGenerator` 疑似舊版 PEG 路線，與 `ACSPL_Converter` 並存，是否仍被使用待確認。
5. COM 介面（LabVIEW）使用固定 GUID 與 `ulong Handle`；若升級改成 `List<ulong>` 可能影響 LabVIEW 端（待確認）。
6. `LoadDXFFile` 以暫存檔（`DxfTempFilePath`）逐 cell 輸出再合併，I/O 多；暫存目錄是否清理、檔名衝突（`SegmentName` 重複）未確認。
7. `GetACSPL_LCICommand` 以 `MessageBox` 顯示結果（硬編碼 PULSE、0.002、5），應為測試殘留。
8. 尚未讀：`DxfParserService` 與 `ACSPL_Converter` 內部演算法、`DxfCanvasUserControl` 的 XAML/互動、`DXFService`（netDxf）內容、`CanvasPageModel` 完整流程。
