# RecipeFactory／RecipeDefinition／RecipeManagerService（Recipe 腳本引擎核心）

位置：`Recipes\RecipeDefinition.cs`（31 行）、`Recipes\RecipeFactory.cs`（111 行）、`Recipes\RecipeManagerService.cs`（36 行）；Step 實作在 `Recipes\Steps\FlowStep.cs`（約 34 KB）；執行期容器 `Recipes\RecipeRuntimeContext.cs`。命名空間 `SimpleSuperbIN_472.Recipes`。

## 1. 資料模型
```
[ContentProperty("Steps")] RecipeDefinition { Name, Version="1.0", List<RecipeStep> Steps { get; private set; } }
abstract RecipeStep : NotifyObjectBase
	virtual IEnumerable<string> Validate(ctx)   // 預設不回傳任何錯誤
	abstract IEnumerable<IDeviceTask> BuildTasks(ctx)
```
`Steps` 是 `private set`，XAML 靠 `ContentProperty` + 集合內容語法填入（`<rcp:RecipeDefinition> <step:XxxStep/> …`）。

## 2. RecipeFactory
| 方法 | 作用 |
|---|---|
| `LoadFromXaml(path)` | `File.OpenRead` → `XamlXmlReader`（`LocalAssembly=RecipeDefinition 所在組件`）→ `XamlServices.Load`；根物件不是 `RecipeDefinition` 則丟 `InvalidDataException` |
| `LoadFromXamlText(text)` | 同上，從字串；`DtdProcessing.Prohibit`；空字串丟 `ArgumentException` |
| `TryLoadFromXamlText(text, out recipe, out error, out line, out pos)` | 包 try/catch，`XamlParseException` 取行列；**RecipeEditor** 用（見 `MODULE_RecipeEditor.md`） |
| `Validate(recipe, ctx)` | 回傳錯誤字串清單：Recipe null、`Name` 空白、`Steps` 空；逐 Step 呼叫 `step.Validate(ctx)` |
| `Compile(recipe, ctx)` | 惰性（`yield`）：逐 Step `BuildTasks(ctx)`；每個 Step 之前檢查 `ctx.IsAbortRequested`，為 true 就 `yield break` |

`RecipeFactory` 宣告為 `partial class`，專案內只有這一份（無其他 partial）。

## 3. Step 一覽與 Validate 實作（FlowStep.cs）
| Step（行） | 有 Validate | 檢查內容 |
|---|---|---|
| FlowStep(16)、DelayStep(32)、MovePathStep(47)、MoveAxesStep(173)、LaserStep(399) | 無 | — |
| MotionStep(206) | 有（246） | `CommandText` 必填 |
| RunBufferStep(470) | 有（478） | Buffer 不能是 `ACSC_NONE`；`ctx.Acs` 非 null |
| DIOStep(527) | 有（552） | Port 0–3、Bit 0–7；`ctx.IOControl` 非 null |
| BeamViewStep(577) | 有（591） | `ctx.BeamView` 非 null；`ActionText` 必填 |
| EnergyMaxStep(642) | 有（679） | `ctx.EnergyMax`、`ctx.Laser` 非 null；`IncrementalPW>0`；`StartPW<EndPW` |

## 4. RecipeManagerService
`Load(path)` 設定 `Current/CurrentPath`；`Enqueue(ctx)` = Validate（有錯就 `InvalidOperationException`）→ Compile → `_flow.AddTask`。DI 以 singleton 註冊（`App.xaml.cs:164`），並注入 `MainWindowViewModel`（建構子 69，存為 `_RecipeManager` 75）。

## 5. 呼叫點（實際走哪一條）
- **全部流程都不使用 `RecipeManagerService`**：`MainWindowViewModel` 的 `_RecipeManager` 只被指派、**沒有任何使用**；各流程皆 `new RecipeFactory()` 自行 `LoadFromXaml → Validate → Compile → AddTask`：
  - AutoRun（約 1355–1369，另有 3223–3236 一份）
  - 初始化 Recipe（約 2935–2968，會先 `ToList()`，空清單記 "Skip"）
  - BeamView（3313–3326，見 `MODULE_FlowControl_Insert_BeamView.md`）
  - RecipeEditorViewModel：`LoadFromXaml`（402）、`TryLoadFromXamlText`（685）
- 腳本路徑固定為 `<exe>\Files\Recipes\{AutoRun|Initialize|BeamView}.xaml`；`EnergyMax.xaml` 範本沒有任何載入點（已全專案搜尋確認），只能由 RecipeEditor 手動載入；各 Step 細節見 `MODULE_FlowStep_Steps.md`。

## 6. 專案檔
`RecipeFactory.cs`、`RecipeManagerService.cs`、`RecipeDefinition.cs`、`RecipeRuntimeContext.cs`、`Steps\FlowStep.cs` 為 `<Compile Include>`；四個 `.xaml` 腳本為 `<None Include>`（CLAUDE.md 所述：未設 `CopyToOutputDirectory`，修改原始檔不會自動更新 `Files\Recipes\`）。

## 7. 疑點／風險（讀碼所得，未實測）
1. **`RecipeManagerService` 是死碼**：已註冊 DI 與注入，但沒有呼叫；與 CLAUDE.md 「目前 Recipe（Current／CurrentPath）管理」描述不符，實際的「目前 Recipe」概念不存在。
2. **載入／驗證／編譯流程複製四份**（AutoRun 兩處、Initialize、BeamView），ctx 組裝、錯誤 Log（來源都寫 "Initialize Recipe"）都重複；`LoadFromXaml` 的例外（檔案不存在、XAML 解析失敗）除初始化外多數沒有 try/catch。
3. **Validate 覆蓋不全**：FlowStep、DelayStep、MovePathStep、MoveAxesStep、LaserStep 沒有 Validate，例如 `MovePathStep` 需要 `ctx.PathProvider`、`MotionStep/MoveAxesStep` 需要 `ctx.Acs`、`LaserStep` 需要 `ctx.Laser`、DelayStep 負值等，都不檢查。結果是缺少設備時 `BuildTasks` 可能 `yield break` 而不是報錯 → 腳本靜默變成較短的流程（CLAUDE.md 6.3 的「防衛式檢查」模式）。
4. **Validate 在 Step 之間不檢查流程完整性**（例如缺 `Flow Start/Stop`、LaserRun 沒有 Stop）。
5. **`Compile` 惰性執行**：呼叫端若在 `foreach` 中途改變 `_FlowControlAbort`，之後的 Step 就不會建立；同時 `BuildTasks` 內讀取的是**排程當下**的 ctx 與設備狀態，而 Task 執行在稍後，兩者可能不同步。部分呼叫端用 `ToList()`，部分直接串流，行為不一致。
6. **`RecipeDefinition.Steps` 在 XAML 載入後可被修改，但 `Name/Version` 無驗證格式**；`Validate` 只檢查 `Name` 非空，不檢查 `Version`。
7. **`LoadFromXaml` 使用 `XamlServices.Load`**：XAML 可以實例化組件內任何有無參數建構子的型別並設定屬性，若腳本檔可被操作員覆寫（`Files\Recipes` 在輸出目錄、無權限控管）有被濫用的疑慮（推測；`LoadFromXamlText` 有 DTD 防護，`LoadFromXaml` 沒有 `XmlReader` 設定）。
8. **`partial class` 無第二份**，無作用；`using System.Xml` 只用在文字載入。
9. **`RecipeStep : NotifyObjectBase`**：CLAUDE.md 說屬性要 `{ get; set; }` 才能 XAML 序列化；實際載入只需 setter。Step 的 dirty tracking 靠 `NotifyObjectBase`，但 Step 屬性多為 auto-property，並**不會觸發 PropertyChanged**（以 `FlowStep.cs` 抽樣的判斷，未逐一檢查）。
10. **版本欄位 `Version` 預設 "1.0"，沒有任何升級／相容檢查**；改 Step 屬性名稱後舊腳本載入會直接丟 XAML 解析例外。
