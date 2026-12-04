# Win_SuperBBase 基礎框架

路徑：`C:\cs_projects\Win_SuperBBase\Win_SuperBBase\`（main，本機 51ff1c4，2026-06-14）

| 專案 | 類型 | 說明 |
|---|---|---|
| `Win_SuperBBase_DLL` | Library (v4.8) | **所有 Win_* repo 與主程式共用的基礎函式庫** |
| `Win_SuperBBase_472` | WinExe (v4.8) | 示範／測試用 WPF 程式（LogMessageControl、MainWindow），主程式不依賴 |

NuGet：`CommunityToolkit.Mvvm`、`IxMilia.Dxf`、`Newtonsoft.Json`、`System.Data.SQLite.Core`。
命名空間以 `Win_SuperBBase_DLL.*` 為主（`DeviceTask`、`Model`、`Interface`、`ViewModel`、`Event`）。

## 1. 任務抽象（Task 管線的基礎）
- `IDeviceTask`（`Interface\IDeviceTask.cs`）：`ExecuteAsync(CancellationToken)`、`Description`、`TaskType`、`TakeTime`。
- `DeviceTaskType`：Motion, Vision, IO, Serial, TCPIP, Laser, LighControl, RemoteControl, BeamView, EnergyMax, FlowControl, Other。
- `DeviceTask`（abstract）：實作 `IDeviceTask`，帶 `TaskCompleted` 事件與 `TaskCompletedEventArgs`。
  注意：事件宣告了，但抽象類別內沒有觸發點，是否有人使用待查。
- `BasicTask` / `BasicTaskCommand.Sleep`：只有延遲功能。
- `BaseDeviceTaskCommandMessage`：Messenger 指令訊息基底（`CommandId`、`CommandType`、`SourceModule`、`CreatedTime`）。
  `ACSTaskCommandMessage`、`LaserTaskCommandMessage` 等應由此衍生（待確認）。

## 2. MVVM 基礎
- `NotifyObjectBase`：繼承 `CommunityToolkit.Mvvm.ObservableObject` + `IDisposable`，`ModelName` 預設為類別名稱。
  （`SetProperty` / `OnPropertyChanged` 來自 Toolkit。）
- `RelayCommand` / `AsyncRelayCommand`（`Helpers\Converter\RelayCommand.cs`）：自訂 ICommand，非 Toolkit 版本。
- `TreeItemViewModel`、`BitViewModel`。
- Converter：`BoolToVisibilityConvertor`、`ValueConverter`、`ValueToColorConverter`。
- `ExtensionMethod`：`ToEnum<T>`、`IsNullOrEmpty`、`AddRange`、`DxfDrawable.GetBounds`。

## 3. 設定與持久化
- `CIniFile`：INI 讀寫（`GetKeyValue` string/int/double、`SetKeyValue`、`GetSectionKeys`）。
- `ISettingService` / `SettingsService(fileName, modelName)`：Load/Save/Get/Set。
- `ConfigFile.cs`（584 行）：舊式設定類別 `ConfigDevFile`（裝置清單：CAMERA01、Laser、STAGECONTROL、EFEM、PLC、DIO PORT…）、
  `ConfigDIOFile`（DI/DO 狀態，`DIO_Enum`）、`ConfigSystemFile`（SystemDir、UIControl、DefaultProcedure、CaliParameter、ProcessProgramParameter）。
- `Model\Config\`：`LaserParameter`、`MotionPositionData`、`PointPositionData`。
- `StartupFeatureOption`：Admin 啟動選項視窗的功能勾選項（Name/FilePath/GroupName/IsAvailable/IsEnabled）。
- `SQLiteModel.cs`：對應 `superbcon.dat` 的 12 個資料表 POCO（皆繼承 NotifyObjectBase）：
  Account、AuthorityByUserLevel、LCI_Galvo_Control、Laser_Setting、PWMeasurement、Dio_Setting、Error_List、Gauge_Limits、
  Motion_Positions、Motion_Setting、Recipe_List、Statistics。實際 SQL 存取在主程式 `SQLiteRepository`。
- `SuperbCrypt`：`Encrypt/Decrypt`（含命名空間、到期日），`GetMotherboardSerialNumber()` → 主機板序號授權用。

## 4. Log、事件、通訊
- `LogMessage` / `LogModel`：`LogLevel`（Debug…Fatal）、`LogSource`（SYS/UI/DIALOG/RECIPE）。所有 VM 以 Messenger 送出。
- `ILogService`（`WriteLog`、`SetMinimumLogLevel`）。
- `EventFactory.Create<T>` / `EventType`：通用事件封裝，`ProjectName` 取自呼叫端 Assembly，帶 `CorrelationId`。
  `AxisEventData`、`IOControlEventData` 即此類（待確認）。
- `INamedPipeService` / `NamedPipeService`（預設管道 `SuperbINPipe`）：伺服端、訊息佇列、`SendDataAsync`。
  與 `Win_RemoteControl` 有關，讀該 repo 時對照。

## 5. DXF 資料與幾何
- `DxfModel`、`DxfPathInfo`、`DxfPathVertex`、`DxfDrawable`、`DxfIntersectionModel`：DXF 解析後的共用模型。
- `GeometryIntersector`：圓／弧／線互相求交點；`ClassRect`。
- `TreeItemDxfBuilder.LoadDxfAsTree`：DXF → 樹狀 VM。
- 解析本身在 `Win_DXFConverter`，此處只放資料模型與求交。

## 6. UI 樣式（Framework / Theme）
- 附加屬性：`ButtonTemplateExtension`、`FlatButtonExtension`、`RoundFlatButttonExtension`、`RadioButtonWithoutBulletExtension`、
  `TextBoxInputValidation`、`TextBoxTemplateBaseExtension`、`ListBoxCenterSelectedBehavior`、`ToggleSwitchControl`。
- 資源：`FrameworkStyle.xaml`（621 行）、`Theme\Colors.xaml`、`Theme\Images.xaml`（705 行圖示）、`ToggleSwitch.xaml`、`IconGalleryUserControl`。

## 7. 疑點／風險（未驗證）
1. `DeviceTask.TaskCompleted` 事件無觸發點。
2. 基礎 DLL 同時含 SQLite 模型、DXF 模型、Log、UI 樣式，耦合高：任何變更都會影響全部 Win_* repo。
3. `ConfigFile.cs` 的舊式 public 欄位（`DevType CAMERA01` 等）是否仍被使用，待查。
4. `RelayCommand` 自訂版與 Toolkit 的 `RelayCommand` 同名，同時 using 兩者會產生歧義。
5. 專案 csproj 為舊式；`Win_SuperBBase_472` 的 OutputType 為 WinExe 但僅為測試用。
