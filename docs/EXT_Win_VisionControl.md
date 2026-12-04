# Win_VisionControl（相機／視覺／光源控制 + RealSense）

路徑：`C:\cs_projects\Win_VisionControl\Win_VisionControl\`（main，本機 c4ba5fc）

| 專案 | 類型 | 說明 |
|---|---|---|
| `Win_VisionControl_DLL` | Library v4.8 | 多相機抽象、影像處理、OPT 光源、`VisionUserControlModel`（552 行）+ `VisionUserControl` |
| `Win_RealSense_DLL` | Library v4.8 | Intel RealSense：`RealSenseControlModel`（422 行）+ `RealSenseControl` UserControl |
| `Win_VisionControl` | WinExe v4.7.2 | Vision 獨立測試視窗 |
| `Win_RealSense_472` | WinExe v4.7.2 | RealSense 獨立測試視窗 |

主程式引用 `Win_VisionControl_DLL` 與 `Win_RealSense_DLL`（兩者皆參照 SuperBBase_DLL）。

## 1. Win_VisionControl_DLL
```
VisionUserControlModel(messenger, camType)   ← UI ViewModel，設定檔 "<camType>.ini"（CameraSetting）
   ├─ CameraManager（Dictionary<string, ICameraService>，預設註冊 OPT / Basler / SPC_Work / SPC_Camera / SPC_8081 / SPC_8082 / RealSense）
   ├─ ImageProcessor（OpenCvSharp：清晰度 Sharpness、FocusRect、TemplateMatch…）
   └─ WriteableBitmap CameraImage（UpdateImage 以 Dispatcher 更新）
ICameraService：Connect/Disconnect、StartAcquisition/StopAcquisition、Grab、SetExposure、GetImage(byte[])、事件 ImageGrabbed、LastError
   ├─ BaslerAdapter（368，Basler.Pylon）
   ├─ OPTAdapt（455，OPTController.dll）
   ├─ SPCAdapt（339，SciCamera.Net；`http://localhost:8081/` Work、`8082/` Camera，或以序號 `SPC_<n>`）
   └─ RealSenseAdapt（291）
CameraFactory.Create("Basler"|"OPT"|"RealSense"|"SPC_Work"|"SPC_Camera"|"SPC_<n>")  ；VisionService 是薄包裝
ILightControl ← OPTLightControlModel（240，經 OPTControllerAPI.cs 2560 行 P/Invoke；網路 IP／序號／序列埠）
```
- 原生 SDK 放在專案 `DLL\`：`Basler.Pylon.dll`、`SciCamera.Net.dll`、`SciCamSDK.dll`、`OPTController.dll/.lib`。
- NuGet：OpenCvSharp4(+runtime.win)、DotNetWrapper.Intel.RealSense、CommunityToolkit.Mvvm。AMD64 參照 → 僅能 x64。
- Task 與訊息：
  - `VisionGrabTask`（Snap／StartAcquisition／StopAcquisition）、`VisionTemplateMatchTask`
  - `VisionTaskCommand`：Connect、Disconnect、Snap、StartAcquisition、StopAcquisition、Alignment、SaveImage、SetExposure、TemplateMatch
  - `VisionTaskCommandMessage`、`LightControlTaskCommandMessage`（Connect/Disconnect/TurnOnOffChannel/SetIntensity）
- `RealSenseTaskCommandMessage` 在 `Win_RealSense_DLL\Model`。

## 2. 主程式整合（`MainWindowViewModel`）
- 旗標 `Vision.ini`（`FeatureVision`）決定啟動時是否初始化（約 201–209 行）。
- 約 2254：`new VisionUserControlModel(_Messenger, _Config.VisionCameraType)`；2263：`new RealSenseControlModel(_Messenger)`。
- 光源：約 2269–2290 讀 `LightControlIpAddress`、`ChannelCount`、每通道預設值，`new OPTLightControlModel()` → `Connect(IP)` → 逐通道 `TurnLight(i+1,true)` + `SetLight`。
- Messenger：`VisionTaskCommandMessage` → `HandleVisionTaskCommandMessage`（約 3675）；`LightControlTaskCommandMessage` → `HandleLightControlTaskCommandMessage`（3704）；`RealSenseUserControlMessage`。
- `VisionLiveCommand`（約 1016）：切換即時預覽。
- 關閉：約 498–533 行依序 Disconnect + Dispose。

## 3. 疑點／風險（未驗證）
1. `VisionGrabTask`：`Snap` 呼叫 `Grab()` 但不檢查回傳值，`isSuccess` 一律 true；相機未連線也算成功。
2. `VisionGrabTask` 的 default 分支只改 message，仍回報成功；Connect/Disconnect/Alignment/SaveImage/SetExposure 在 Task 內都未處理（可能由 Message 路徑處理，待確認）。
3. `VisionTemplateMatchTask : DeviceTask` 用 `Result = _visionModel.TemplateMatch()`，沒有 try/catch，也沒觸發 TaskCompleted（見 SuperBBase 風險）。
4. `CameraManager` 建構子一次建立全部 7 種相機物件（含 Basler／OPT／SPC／RealSense），而 `CameraFactory` 另有一套建立邏輯，兩套並存；`VisionUserControlModel` 實際走哪套需確認。
5. `CameraFactory` 的 SPC 分支中 `break;` 在 return/throw 之後（不可達程式碼警告），且 `type.Contains("Work")` 判斷脆弱。
6. `VisionUserControlModel.UpdateImage` 用 `Application.Current.Dispatcher.BeginInvoke`，ViewModel 直接依賴 WPF（違反 CLAUDE.md MVVM 規範）。
7. 光源 `OPTLightControlModel` 連線失敗時主程式未見明確警示（約 2277–2286，待確認）。
8. 測試視窗專案 Target v4.7.2，DLL 為 v4.8，混用。
9. 尚未讀：`ImageProcessor` 細節、各 Adapter 內部、`OPTControllerAPI`、`CameraSetting` 的 INI 欄位、`RealSenseControlModel` 細節、主程式 `HandleVisionTaskCommandMessage` 內容。
