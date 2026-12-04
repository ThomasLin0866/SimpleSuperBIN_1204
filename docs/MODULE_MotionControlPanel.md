# MotionControlPanelModel（軸控操作面板 ViewModel）

檔案：`ViewModel\MotionControlPanelModel.cs`（437 行）。命名空間 `SimpleSuperbIN_472.ViewModel`。繼承 `NotifyObjectBase`，實作 `IRecipient<AxisEventData>`、`IRecipient<AxisData>`。

## 1. 結論：目前看起來是未使用的程式碼
全專案（排除 obj/bin）搜尋 `MotionControlPanel`：
- 只出現在自己的檔案、csproj 的 `<Compile>`，以及 `MainWindow.xaml` 約 826 行**被註解掉**的 `DataTemplate`。
- `MainWindowViewModel` 中沒有 `MotionControlPanelModel` 型別的欄位／屬性／`new`。
- 實際的軸控由 `MainWindowViewModel` 直接處理（`AxisEventData`、`ACSTaskCommandMessage` 等）與 `Win_ACSController_472` 的 `AxisUserControlModel`（見 `EXT_Win_ACSController.md`）。
- 為靜態搜尋結果，未檢查反射或動態載入（可能性低）。

## 2. 設計意圖
把 5 個軸（X、Y0、Y1、Z、R）的 `AxisData` 包成面板 VM，接收 Messenger 訊息後呼叫 `IAcsControllerService` 做 Jog／Step／Halt。

| 項目 | 內容 |
|---|---|
| 建構子 | `(IMessenger, IAcsControllerService, AxisData[5], PointPositionData, MotionPositionData)`；messenger 為 null 時退回 `WeakReferenceMessenger.Default` |
| 子 VM | `AxisXControlViewModel`、`AxisY0…`、`AxisY1…`、`AxisZ…`、`AxisR…`（皆 `AxisUserControlModel`，來自 Win_ACSController） |
| 資料 | `Default_PP`（`PPType`）、`MPTDatas`（`MPTType`）取自 PointPositionData／MotionPositionData；`MotionPositionSelectIndex`、`IsConnected` |
| 註冊訊息 | `AxisData`、`AxisEventData`、`MotionTaskCommandMessage`（`HandleMotionTaskCommandMessage`） |
| `Receive(AxisEventData)` | 訊息 `"Connect"`/`"Disconnect"` 設 `IsConnected`；`"Motion"` 依軸別 Jog／Halt |
| `Receive(AxisData)` | 依 `MotionAxis`＋`MotionType`（Jog／Step）＋`MotionForward`（Positive／Negative／Halt）呼叫 `JogAxis`、`MoveToPoint`、`HaltAxis`；Y 軸若 Y0／Y1 同 `GroupNo`（≠-1）則用 `JogAxes`／`MoveAxesToPoint`／`HaltAxes` 同步雙軸（龍門） |
| `ACSConnect(mode, ip, port)` | mode 0 → `OpenTcpIpConnection`；1 → `OpenSimulatorConnection`；成功後 Enable 5 軸 |
| `HandleMotionTaskCommandMessage` | 只處理 `Halt`（只改記憶體中的 `MotionForward`，未真正停軸）與 `MoveTo_Position`（讀 `Parameters["Axis"/"Position"/"Relative"]`） |

## 3. 疑點／風險（若日後啟用才會觸發；皆來自程式碼閱讀，未實測）
1. **`Receive(AxisData)` 的方向與距離計算沒有被使用（高可信）**：Step 模式先算了 `lfVel_Pos_Dis`（依 Positive／Negative 調正負），但實際呼叫 `MoveToPoint(AxisX.AxisNo, AxisX.Position_Distance, …)` 用的是原始值，方向被忽略；Jog 的 Z／R／Y（非群組）也直接用 `Velocity`，不依 Positive／Negative 反向。只有 X 的 Jog 與 Y 群組 Jog 有帶出調整後的速度，但 Y 群組 Jog 在 `Receive(AxisEventData)` 仍用未調整的 `AxisY0.Velocity`。
2. **`Receive(AxisEventData)` 的 `"Motion"`**：算出的 `lfVelocity` 只被 Y 非群組分支使用；X／Z／R 忽略方向。`AxisData.FirstOrDefault(... && MotionForward == Halt)` 若找不到會是 null，下一行 `localAxisData.Velocity` NullReference。
3. **`_AcsControllerService` 無 null 保護**：`_AcsControllerService.IsEnabled(...)` 直接呼叫，後面卻用 `?.`；使用無參數建構子時 `AxisData` 為空殼且 `_AcsControllerService` 為 null，一收訊息就 NRE。
4. **`Receive(AxisData)` 開頭 `_Messenger?.Send($"{MotionAxis},{MotionForward}")` 傳送 string**，違反 CLAUDE.md 5.3「Send 傳強型別 Message（不傳 string）」；且 `AxisData` 本身又被 Register，若別處也 Send `AxisData` 可能產生循環（未驗證）。
5. **`Step` 模式相對／絕對不一致**：X、Y 群組依 `MotionFlags == ACSC_AMF_RELATIVE` 判斷，Y 非群組、Z、R 一律 `relative = true`。
6. **`HandleMotionTaskCommandMessage` 的 `Halt` 只改旗標，沒有呼叫 `HaltAxis`**；`MoveTo_Position` 沒有檢查 `IsEnabled`／連線狀態；`double.Parse`／`Enum.Parse` 無 try，參數格式錯會丟例外（且用目前文化設定解析小數，可能與 `.` 小數點不符）。
7. **`PointPositionData` 屬性未被設定**（建構子只拷貝 `PPDatas` 到 `Default_PP`），綁定此屬性會是 null。
8. **`Dispose(bool)` 為 `protected void` 且未 override／實作 `IDisposable.Dispose()` 的明確連結**（`base.Dispose(disposing)` 是否存在於 `NotifyObjectBase` 未逐一確認，現能編譯代表存在）；無人呼叫者，Messenger 註冊不會被解除。
9. 軸順序寫死：`AxisData[0..4]` 必須依 X、Y0、Y1、Z、R 排列，且陣列長度不足 5 會在建構子 IndexOutOfRange。BeamView 腳本使用的 T1 軸（CLAUDE.md 6.4）不在此面板內（未驗證 T1 的軸對應）。
10. CLAUDE.md 第 2 節把它列為「軸控操作面板」，與程式實況（未被使用）不符。

## 4. 建議（待你決定，未動程式）
- 確認機台實際軸控 UI 後，若此面板已被取代：可從 csproj 移除或標註 `[Obsolete]`。
- 若要重新啟用：先修第 1、2、3 項的方向與 null 問題。
