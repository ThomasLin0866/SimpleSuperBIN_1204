# DataBaseWindowViewModel（資料庫檢視視窗）

檔案：`ViewModel\DataBaseWindowViewModel.cs`（109 行）、`View\DataBaseWindow.xaml`（約 38 KB）、`DataBaseWindow.xaml.cs`（47 行）。

## 1. 結論：唯讀的資料表檢視器
- ViewModel 只有 12 組 `ObservableCollection<…Model>`、資料表名稱清單與一個 `CloseWindowCommand`，**沒有新增／修改／刪除／儲存命令**。
- XAML 每個資料表是一個 `ListBox`，`ItemTemplate` 全部用 `TextBlock` 顯示（未見 `TextBox`、`DataGrid`、編輯按鈕），所以使用者無法在這個視窗編輯 DB。名稱雖叫 DataBase 編輯（CLAUDE.md 第 2 節寫「SQLite 資料庫編輯」），實際僅供檢視。

## 2. 結構
| 項目 | 內容 |
|---|---|
| 資料表清單 `DBTableList` | Account、AuthorityByUserLevel、LCIGalvoControl、LaserSetting、PWMeasurement、DioSetting、ErrorList、GaugeLimit、MotionPositions、MotionSetting、RecipeList、Statistics（共 12，順序即 TabItem 順序） |
| 切換方式 | 上方 ComboBox 綁 `SelectedDBTableListItem`；`TabControl.SelectedIndex` 綁 `SelectedDBTableListSelectedIndex`；TabItem 標頭以樣式隱藏（`Visibility=Collapsed`），等於 ComboBox 驅動的分頁 |
| 資料集合 | `AccountDatas`、`AuthorityByUserLevelDatas`、`LCIGalvoControlDatas`、`LaserSettingDatas`、`PWMeasurementDatas`、`DioSettingDatas`、`ErrorListDatas`、`GaugeLimitDatas`、`MotionPositionsDatas`、`MotionSettingDatas`、`RecipeListDatas`、`StatisticsDatas` |
| 事件 | `CloseWindow`（View 訂閱後呼叫 `Close()`） |
| View 建構子 | `(IMessenger)`（自建 VM，集合為空）與 `(IMessenger, DataBaseWindowViewModel)` |

## 3. 開啟流程
```
MainWindow.xaml:459  按鈕 CommandParameter=PageEnum.DataBase
→ MainWindowViewModel.SelectPageType（約 3434）
   new DataBaseWindowViewModel(_Messenger)
   12 個集合各以 new ObservableCollection<T>(MainVM.XxxDatas) 淺拷貝快照
   new DataBaseWindow(_Messenger, vm).ShowDialog()
   寫 LogMessage（UI / DataBaseWindow / Show / OK 或 Close）
   SelectPageTypeCommand.Execute(PageEnum.Home)
```
- 符合 CLAUDE.md 5.4：子 VM 取快照，不直接存取 DB。
- 資料實際讀寫集中在 `DataBaseModule`（`_DataBaseModule`，約 963 行建立、`LoadAllData`），例如 `ReloadMotionPositions`、`SyncLaserSettings`、`SyncPWMeasurements`、`CopyLaserSetting`；與本視窗無關。

## 4. 疑點／風險（讀碼所得，未實測）
1. **Accounts 分頁以明文顯示 `Password` 欄**（XAML 約 138 行）。任何可開啟此視窗的人都看得到所有帳號密碼；是否限制只有 Admin 開得了此頁，未在此檔確認（需看 MainWindow 按鈕的 Visibility／`UserMode` 繫結）。
2. **快照是淺拷貝**：集合是新的，但裡面的 Model 物件仍與 MainWindowViewModel 共用同一個實例；若 XAML／未來加入編輯，改動會直接影響主程式，且不會寫回 DB。
3. **關閉結果永遠是 `false`**：`CloseWindow` 只呼叫 `Close()`，未設定 `DialogResult`，所以 `ShowDialog().Value` 恆為 false，Log 永遠寫 "Close"，"OK" 分支是死碼。
4. **`SelectedDBTableListSelectedIndex` setter 不防呆**：`DBTableList[value]` 在 value=-1（如 ComboBox 取消選取、TabControl 無選取）時會 `ArgumentOutOfRangeException`。
5. **`ModelName` 以外的欄位未使用**：`_Messenger` 只存起來，VM 內沒有送／收任何訊息；`Window_Loaded` 是空方法；`DataBaseWindow` 的 `_Messenger` 同樣未使用。
6. **每次開啟都重新複製 12 份集合**，且 `PageEnum.DataBase` 結束後會強制切回 Home（不論原本在哪一頁）。
7. 兩個 View 建構子中，第一個（自建 VM）在專案內沒有呼叫者（只找到 `SelectPageType` 使用第二個），可視為未使用。
8. VM 沒有 `IDisposable`／事件解除：View 訂閱 `CloseWindow` 後沒有取消訂閱；因 VM 每次新建，無洩漏疑慮。
9. 樣式重複：12 個 `ListBox` 範本重複度高，欄位標題（表頭）是否存在未逐一確認（XAML 約 38 KB）。
