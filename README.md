# SimpleSuperBIN

工業雷射量測／加工控制系統（WPF + MVVM，.NET Framework 4.8，x64）。整合 ACS 軸控、雷射、BeamView、EnergyMax、I/O、視覺、遠端控制與 DXF，以 XAML Recipe 腳本驅動單一任務佇列（`TaskFlowControl`）執行。

## 專案內容
- `SimpleSuperBIN\SimpleSuperBIN_472`：主程式（WPF）
- `SimpleSuperBIN\SimpleSuperBIN_DLL`：共用列舉、介面、Recipe 解析
- 外部 repo（`Win_*`）：硬體控制 DLL，需與本 repo 放在同一層

## 建置
1. 本 repo 必須 clone 在 `C:\cs_projects\` 底下，並與 `Win_ACSController`、`Win_SuperBBase`、`Win_LaserControl`、`Win_IOController`、`Win_SerialControl`、`Win_RemoteControl`、`Win_VisionControl`、`Win_DXFConverter` 同層（csproj 以 `..\..\..\` 相對參照）。
2. 廠商 SDK（ACS SPiiPlus、Advantech DAQNavi）路徑由 `C:\cs_projects\Directory.Build.props` 設定（不在 Git 內）。
3. 用 Visual Studio 開啟 `SimpleSuperBIN.sln`，組態選 **Debug | x64**（沒有 Any CPU）。
4. `Win_DXFConverter` 目前刻意停在 `da2725f`，**不要 `git pull`**（細節見 `docs/EXT_Win_DXFConverter.md`）。
5. `Recipes\*.xaml` 不會自動複製到輸出目錄，執行時讀取 `bin\x64\<Config>\Files\Recipes\`。

## 文件
- [`CLAUDE.md`](CLAUDE.md)：開發規範與 AI 協作指引
- [`docs/PROJECT_STRUCTURE.md`](docs/PROJECT_STRUCTURE.md)：完整專案結構、UI 流程、風險總覽與文件索引
- `docs/EXT_*.md`：各外部 repo；`docs/MODULE_*.md`：主程式各模組
- [`ARCHITECTURE.md`](ARCHITECTURE.md)：目標設計（非現況）