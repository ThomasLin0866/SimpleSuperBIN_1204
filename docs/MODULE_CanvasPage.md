# CanvasPageModel / CanvasPage（DXF 畫布頁）

檔案：`ViewModel\CanvasPageModel.cs`（475 行）、`View\Pages\CanvasPage.xaml`（98 行）、`CanvasPage.xaml.cs`（64 行）。

## 1. 結論：目前看起來是未使用的程式碼（死碼）
在 `SimpleSuperBIN` 全部 `.cs`／`.xaml`（排除 obj/bin）搜尋 `CanvasPage`、`CanvasPageModel`：只出現在這三個檔案自己與 csproj 的 Compile／Page 項目。
- `MainWindowViewModel` 沒有 `CanvasPageModel` 屬性；`MainWindow.xaml` 沒有 `<pages:CanvasPage>`，也沒有對它設定 DataContext。
- MainWindow 的「Canvas」導覽鈕（`PageEnum.Canvas`，約 396–401 行，`SpPageEnabled_Canvas`/`SpPageVisible_Canvas`）與「Canvas」TabItem（約 1835 行）實際使用的是 `MainWindowViewModel.DXFVM` 的 `DxfCanvasUserControl`，**不是 CanvasPage**。
- 以上為靜態搜尋結果；未檢查是否有執行期反射／動態載入（可能性低）。

## 2. 設計意圖（從程式碼）
- 左右兩個 `DxfCanvasUserControl`：`DXForgVM`（原始 DXF）、`DXFVM`（處理後 DXF）；各有 Load 按鈕（`LoadDXForgCommand` / `LoadDXFCommand`，皆呼叫 `DxfCanvasUserControlModel.LoadDxfFile()`）。
- 第三欄 `TreeView` 綁 `CanvasParameterRootItems`（`vmBase:TreeItemViewModel`），但 `CanvasPageModel` **沒有這個屬性**。
- 上方 `DXF_Split_Rect.X/Y`（Split SizeX/Y mm）雙向綁定；`Rect` 為 struct，`{Binding DXF_Split_Rect.X, Mode=TwoWay}` 無法回寫（見風險）。
- VM 內自帶一套縮放／平移（`Scale`、`TranslatePos`、`ZoomIn/Out/ResetView`）與 `ConvertModelToDrawables`、`CreatePathFigureFromPathInfo`（Bulge → ArcSegment）、`UpdateSelectedSizes`（各 entity 的外框，含 Arc 象限點），這些與 `Win_DXFConverter_DLL` 中 `DxfCanvasUserControlModel` 的功能重複，且皆為 private 且無呼叫者（`ConvertModelToDrawables`、`ZoomAtCenter` 只被未使用的 command 或無人呼叫）。

## 3. 疑點／風險（若日後啟用才會觸發）
1. **`DXForgVM`／`DXFVM` getter 恆回 null（高可信）**：`get { return _DXFVM == null ? _DXFVM : null; }` 條件相反——有值時回 null，null 時回 null。任何綁定與 `CanvasPage` 建構子取值都拿到 null。
2. **`CanvasPage` 建構子必然 NullReference**：`InitializeComponent()` 後 `(this.DataContext as CanvasPageModel).DXForgVM`，但 XAML 未設 DataContext → `as` 為 null → NRE。實例化此頁就會當掉（目前沒人實例化）。
3. **無參數建構子不初始化任何東西**：`CanvasPageModel()` 不建立 `DXForgVM`／`DXFVM`／命令；只有 `CanvasPageModel(string defaultDxfFile)` 會建。
4. `UpdateSelectedPaths("DXF")` 的 `ListDisplayLayers` 使用 `DXForgVM.LayerGroups`（疑為複製貼上錯誤，應為 `DXFVM`）。
5. `UpdateSelectedSizes` 中 Line/Polyline/Point 以外的實體會加入一個預設 `DxfRangeSize`（空範圍）；Arc 起點／終點外框計算未處理 `startAngle==endAngle`。
6. `CanvasPage.xaml.cs` 的 `UserControl_Loaded` 檢查 `DataContext is DxfCanvasUserControlModel`，但實際 DataContext 型別是 `CanvasPageModel`，永遠不成立；`Vm_PropertyChanged` 內是空的。`_Fun_FitDrawThick` 用 `System.Windows.Forms.Screen`（需參照 WinForms）與 `Graphics.FromHwnd`，目前無呼叫者。
7. `DXF_Split_Rect` 是 `Rect`（struct）：以 `DXF_Split_Rect.X` 做 TwoWay Binding 不能修改 struct 的成員，使用者輸入不會寫回。
8. 檔案編碼：`CanvasPageModel.cs` 中的中文註解經工具讀出為亂碼（疑為 Big5／非 UTF-8 無 BOM 儲存，或讀取時的解碼差異）。僅註解受影響，未驗證檔案實際編碼。
9. 命名誤導：此頁與主程式實際的 Canvas 頁不同，容易讓人誤以為 `CanvasPageModel` 是 Canvas 功能入口；CLAUDE.md 第 2 節把它列為「DXF Canvas 頁」，與目前程式實況不符（實際 Canvas 功能在 `MainWindowViewModel` + `DxfCanvasUserControl`）。

## 4. 建議（待你決定，未動程式）
- 若確認不用：從 csproj 移除這三個檔案，或加註 `[Obsolete]`。
- 若要啟用：先修 getter、設定 DataContext、補 `CanvasParameterRootItems`。
