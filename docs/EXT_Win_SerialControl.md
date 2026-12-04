# Win_SerialControl（序列／TCP 通訊 + BeamView + EnergyMax 等量測設備）

路徑：`C:\cs_projects\Win_SerialControl\Win_SerialControl\`（main，本機 df03dbc，2026-06-22）

此 repo 實際是「**通訊基礎層 + 多個量測設備 DLL**」，不只是序列埠。

| 專案 | 類型 | 主程式引用 | 說明 |
|---|---|---|---|
| `Win_SerialControl_DLL` | Library v4.8 | ✅ | 通訊基礎：`IAdapt` / `ICommService`、Serial/TCP/Modbus 轉接器 |
| `Win_BeamView_DLL` | WinExe v4.8 | ✅ | 光斑量測：`IBeamViewAdapter`、`BeamViewTask`、`BeamViewUserControlModel`(1305 行) |
| `Win_EnergyMax_DLL` | WinExe v4.8 | ✅ | 能量計：`IEnergyMaxAdapter`、`EnergyMaxService`、`EnergyMaxTask`、`EnergyMaxUserControlModel`(873 行) |
| `Win_EnergyMax` | WinExe | ❌ | 獨立示範程式（DI + OxyPlot） |
| `Win_SerialControl` | WinExe | ❌ | 獨立測試 UI |
| `Win_Nimma_DLL` | WinExe **v4.7.2** | ❌ | Nimma 設備（`INimmaService`、`NimmaService` 697 行） |
| `Win_Precitech_DLL` | WinExe v4.8 | ❌ | Precitech 量測（`PrecitechAdapter` 296 行） |
| `Win_SerialControl_Test` | Library | — | xunit + Moq；Mock*、Adapt/BeamView/EnergyMax/Nimma 測試 |

主程式 csproj 只引用 BeamView / EnergyMax / SerialControl 三個 DLL。除 `_SerialControl_DLL` 外，其餘 DLL 的 OutputType 多為 WinExe（含 UserControl + 獨立測試視窗）。

## 1. 通訊基礎（Win_SerialControl_DLL）
```
ICommService（SerialControlService，202 行）
   └─ IAdapt ← AdaptFactory.Create(IAdaptConfig)
		├─ SerialConfig  → PackageType=Default: SerialComportAdapt；ModbusRTU: ModbusRtuAdapt
		└─ TcpIpConfig   → Default: TcpIpAdapt；ModbusRTU: ModbusTcpAdapt
```
- `IAdapt`：`ConnectAsync/DisconnectAsync/SendAsync(byte[])`、事件 `DataReceived`、`DataReceivedString`、`Reconnected`、`TimedOut`、`SetLogger`。
- `ICommService`：在 Adapt 之上提供 `WriteAsync / WriteLineAsync / WriteFramedAsciiAsync`。
- `SerialConfig` 預設：9600-8-N-1、NewLine `\r\n`、DTR/RTS 開、ReadTimeout 2000 ms；另有 `PollingMode` / `PollingCommand`。
- `TcpIpAdapt`（414 行）：接收迴圈 + 緩衝解封包、輪詢 Task、`TryReconnectAsync`、KeepAlive。
- `SerialControlService_Back.cs`（503 行）為舊備份；`ChamberControl.cs` 為舊式 `IEventAggregator` 版本的腔體控制（疑似死碼）。
- 主程式約 2313 行 `new SerialControlService(adapt)`，由 `PowerMeter.ini`（`FeatureSerialControl`）啟用。

## 2. BeamView（Win_BeamView_DLL）
- `BeamViewAdapter(host, port, timeout)`（826 行）：以 **TcpClient 文字指令**連到 BeamView 軟體；
  圖片目錄 `<BaseDirectory>\BV\Image_*.png`。
- `IBeamViewAdapter`：`CheckConnectionAsync`、`SendCommandAsync`、`CaptureAndExportAsync`、`ExportAsync`、`SelectImagesWithEarlyFileCheckAsync`、`LoadExportedImageBytesAsync`、
  `WaitFileNotInUseAsync`、`DrawProfileAsync`、`WaitAsync`；屬性 `ProfileImage`、`PeakX/PeakY`、`XProfile/YProfile`、`LastError`。
- `BeamViewTask` 指令：GetIDN(`*IDN?;`)、ClearSamples(`CLIB;ALL;`)、Start(`CMODE;R;`)、Stop(`CMODE;S;`)、CaptureAndExport、GetLatestProfile(Export)、DrawProfile、Wait、RefreshProfile(未處理)。
  預設逾時 3 秒；每個非 Wait 任務之後再 `Delay(WaitTime)`（預設 1000 ms）。
- `BeamViewTaskCommandMessage`；主程式 `HandleBeamViewTaskCommandMessage`（約 3947 行）接收。主程式 `BeamViewControlVM = new BeamViewUserControlModel(_Messenger)`（約 2671 行）。

## 3. EnergyMax（Win_EnergyMax_DLL）
- `EnergyMaxService(ICommService)`（702 行）：SCPI 指令，`SemaphoreSlim` 序列化命令，`TaskCompletionSource` 等回應；
  輪詢預設 `wv?`；`EnergyValue`、`EnergyUnit`(預設 mJ)、`StateChanged`；`SwitchToPowerAsync / SwitchToEnergyAsync`。
- `PowerMaxService`（708 行）+ `IPowerMaxAdapter`：功率版本，與 EnergyMax 重複度高。
- `EnergyMaxTask` 指令：Read(`READ?;`)、Reset(`*RST`)、CallbackForUpdateValue、Wait；**Start / Stop 是空分支**。
- `EnergyMaxTaskCommandMessage`；主程式 `HandleEnergyMaxTaskCommandMessage`（約 3874 行）會比對 `EnergyValue` 變化。
- 主程式：`EnergyMaxModule`（包 `EnergyMaxUserControlModel`，`ConnectAsync`、`SetTriggerLevel` 限制 0.001–30）；
  `RecipeRuntimeContext.EnergyMaxProvider` 回傳 `ControlVM.EnergyMaxAdapter`（多處：約 1347、2928、3215、3306 行）；Recipe 前檢查「EnergyMax未連線」（約 3372 行）。

## 4. 未被主程式使用的設備 DLL
- **Nimma**：`INimmaService`（158 行介面）+ 測試很完整（`NimmaServiceTests` 538 行）。
- **Precitech**：`IPrecitechAdapter`、`PrecitechMeasurement`。
- 兩者目前只在 `Win_SerialControl_Test` 引用。

## 5. 疑點／風險（未驗證）
1. 三個 Task（BeamView / EnergyMax / Laser）模式相同：`_adapter == null` 時整段略過並**回報成功**。設備沒連線時 Recipe 不會失敗，量測結果會是空的。
2. `EnergyMaxTask` 的 `Start`、`Stop` 為空分支；`BeamViewTaskCommand.RefreshProfile` 落入 default（只改 message，仍成功）。
3. `BeamViewAdapter.CheckConnectionAsync` 預設參數是 `"*IDN?"`，介面預設卻是 `"HELP;ALL;\r\n"`，兩者不一致。
4. 每個任務結尾固定 `Delay(WaitTime)`（預設 1000 ms），會拉長 Recipe 時間；Recipe 設定的 WaitTime 是否被正確帶入需確認。
5. `Win_Nimma_DLL` 目標框架為 v4.7.2，其他為 v4.8，混用。
6. 死碼／重複：`SerialControlService_Back.cs`、`ChamberControl.cs`、`PowerMaxService` 與 `EnergyMaxService` 重複。
7. 主程式 `PowerMeter.ini` 同時啟用 SerialControl，而 `PowerMeter.rcp`（RemoteControl）與其名稱相同，三者關係待讀 `Win_RemoteControl` 時釐清。
8. 多個設備專案 OutputType 為 WinExe，卻被當函式庫引用（建置會產生多餘 exe）。
