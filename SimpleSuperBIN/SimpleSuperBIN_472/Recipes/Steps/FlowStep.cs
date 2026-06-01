using ACS.SPiiPlusNET;
using SimpleSuperbIN_472.FlowControl;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Win_ACSController_472.Model;
using Win_BeamView_DLL.Model;
using Win_EnergyMax_DLL.Model;
using Win_IOController_DLL.Enum;
using Win_IOController_DLL.Model;
using Win_LaserControl_DLL.Model;
using Win_SuperBBase_DLL.DeviceTask;

namespace SimpleSuperbIN_472.Recipes.Steps
{
    public sealed class FlowStep : RecipeStep
    {
        public FlowControlTaskCommand Command { get; set; }
        public int WaitTimeMs { get; set; } = 10;
        public string Description { get; set; } = "";

        public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
        {
            var description = string.IsNullOrWhiteSpace(Description)
                ? $"Flow {Command}"
                : Description;

            yield return new FlowTask(Command, description, TimeSpan.FromMilliseconds(WaitTimeMs));
        }
    }

    public sealed class DelayStep : RecipeStep
    {
        public int Milliseconds { get; set; } = 1000;
        public string Description { get; set; } = "";

        public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
        {
            if (ctx.IsAbortRequested?.Invoke() == true) yield break;
            var description = string.IsNullOrWhiteSpace(Description)
                ? $"Delay {Milliseconds} ms"
                : Description;
            yield return new DelayTask(Milliseconds, description);
        }
    }

    public sealed class MovePathStep : RecipeStep
    {
        public PathSource Source { get; set; } = PathSource.RecipeManagerList;

        public bool WaitUntilStop { get; set; } = true;

        public int PreMoveDelayMs { get; set; } = 0;

        public int MoveDelayMs { get; set; } = 0;

        public double CornerAngleThresholdDeg { get; set; } = 15;

        public int CornerExtraDelayMs { get; set; } = 1000;

        public int ExtraDelayMs { get; set; } = 0;

        // 可選：描述
        public string Description { get; set; } = "MovePath";

        public bool TriggerAfterEachPoint { get; set; } = false;
        public int TriggerWaitMs { get; set; } = 0;
        public string TriggerDescription { get; set; } = "Trigger";

        public bool ApplyPointAttenuator { get; set; } = true;

        // 與現有 LaserTask 寫入模式一致：Attenuator case 用 WriteAsync(Mode, token, Value.ToString())
        public string AttenuatorMode { get; set; } = "SetAttnValue532nm";

        // 預設不等待 => 0ms
        public int AttenuatorWaitMs { get; set; } = 0;

        // 範圍限制（0~100）
        public double AttenuatorMin { get; set; } = 0.0;
        public double AttenuatorMax { get; set; } = 100.0;

        public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
        {
            if (ctx.IsAbortRequested?.Invoke() == true) yield break;
            if (ctx.PathProvider == null) yield break;

            var pts = ctx.PathProvider(Source);
            if (pts == null || pts.Count == 0) yield break;

            int? lastAttnQ = null; // 上一次已送出的 Attenuator（量化後）
            int? lastBurstCountQ = null; // 上一次已送出的 BurstCount（量化後）

            for (int i = 0; i < pts.Count; i++)
            {
                if (ctx.IsAbortRequested?.Invoke() == true) yield break;
                var p = pts[i];

                if (ApplyPointAttenuator && p.BurstCount.HasValue && ctx.Laser != null)
                {
                    int burstCountQ = p.BurstCount.Value;
                    if (!lastBurstCountQ.HasValue || burstCountQ != lastBurstCountQ.Value)
                    {
                        int burstCount = p.BurstCount ?? 1;
                        yield return new LaserTask(
                            ctx.Laser,
                            LaserTaskCommand.Burst,
                            mode: "SetBurstLength",
                            valueStr: burstCount.ToString("0"),
                            value: burstCount,
                            description: $"Set BurstCount={burstCount} before point #{i}",
                            waitTime: AttenuatorWaitMs // 預設 0ms
                        );
                        lastBurstCountQ = burstCount;
                    }
                }

                if (ApplyPointAttenuator && p.Attenuator.HasValue && ctx.Laser != null)
                {
                    // clamp 到 0~100
                    double attn = p.Attenuator.Value;
                    if (attn < AttenuatorMin) attn = AttenuatorMin;
                    if (attn > AttenuatorMax) attn = AttenuatorMax;
                    int attnQ = (int)Math.Round(attn * 100.0, MidpointRounding.AwayFromZero);

                    if (!lastAttnQ.HasValue || attnQ != lastAttnQ.Value)
                    {
                        double attnQuantized = attnQ / 100.0;
                        yield return new LaserTask(
                            ctx.Laser,
                            LaserTaskCommand.Attenuator,
                            AttenuatorMode,          // e.g. SetAttnValue532nm
                            valueStr: "",
                            value: attnQuantized,
                            description: $"Set Attn={attnQuantized:0.00} before point #{i}",
                            waitTime: AttenuatorWaitMs // 預設 0ms
                        );
                        lastAttnQ = attnQ;
                    }
                }

                // (2) Move
                yield return new AcsMoveTask(
                    ctx.Acs,
                    ctx.AxisX, ctx.AxisY,
                    MotionTaskCommand.MoveTo_Position_Axes,
                    p.X, p.Y,
                    WaitUntilStop,
                    description: $"{Description} #{i} -> ({p.X:0.###},{p.Y:0.###})",
                    pollTimeout: default,
                    moveTimeout: TimeSpan.FromMilliseconds(MoveDelayMs),//MoveDelayMs ctx.DefaultTimeoutSec
                    extraTimeout: TimeSpan.FromMilliseconds(ctx.DefaultTimeoutMs),
                    preMoveTimeout: TimeSpan.FromMilliseconds(PreMoveDelayMs));

                // (3) 每點觸發
                if (TriggerAfterEachPoint)
                {
                    yield return new LaserTask(
                        ctx.Laser,
                        LaserTaskCommand.Fire,
                        "", "", 0,
                        TriggerDescription,
                        TriggerWaitMs * (p.BurstCount ?? 1));
                }

                if (ExtraDelayMs > 0)
                {
                    yield return new DelayTask(ExtraDelayMs);
                }
            }
        }
    }

    public sealed class MoveAxesStep : RecipeStep
    {
        public double X { get; set; }
        public double Y { get; set; }

        public bool WaitUntilStop { get; set; } = true;
        public int PreMoveDelayMs { get; set; } = 0;
        public int MoveDelayMs { get; set; } = 0;
        public int ExtraDelayMs { get; set; } = 0;
        public string Description { get; set; } = "";

        public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
        {
            if (ctx.IsAbortRequested?.Invoke() == true) yield break;

            var description = string.IsNullOrWhiteSpace(Description)
                ? $"Move XY -> ({X:0.###},{Y:0.###})"
                : Description;

            yield return new AcsMoveTask(
                ctx.Acs,
                ctx.AxisX, ctx.AxisY,
                MotionTaskCommand.MoveTo_Position_Axes,
                X, Y,
                WaitUntilStop,
                description,
                pollTimeout: default,
                moveTimeout: TimeSpan.FromSeconds(MoveDelayMs),
                extraTimeout: TimeSpan.FromMilliseconds(ExtraDelayMs),
                preMoveTimeout: TimeSpan.FromMilliseconds(PreMoveDelayMs));
        }
    }

    public sealed class MotionStep : RecipeStep
    {
        // 1) 用字串，避免 XAML enum 解析失敗；不認得可 fallback
        public string CommandText { get; set; }

        // 2) 軸選擇：Axes / Single axis / Wait/Halt 都可以用 Axis + DependencyAxis
        //    - Axes 模式（MoveTo_Position_Axes / Set_Velocity）通常用 X/Y
        //    - Single 模式（MoveTo_Position）用 Axis
        public string Axis { get; set; }              // e.g. "X","Y","Z","R","T1","T2"
        public string DependencyAxis { get; set; }    // optional

        // 3) 參數：對於 MoveTo_Position_Axes -> (X,Y)；對於 Set_Velocity -> (VelX,VelY)
        public double X { get; set; }                 // 或 Position
        public double Y { get; set; }                 // 或 DependencyPosition

        // 4) 行為控制
        public bool WaitUntilStop { get; set; } = true;
        public int PreMoveDelayMs { get; set; } = 0;        // 可選：對應 AcsMoveTask preMoveTimeout
        public int MoveDelayMs { get; set; } = 0;          // 對應你以前 AddMoveToPositionTasks 的 moveDelay 概念
        public int ExtraDelayMs { get; set; } = 0;         // 對應 AcsMoveTask extraTimeout

        // 5) 可選：描述
        public string Description { get; set; }

        // 6) 可選：遇到 Unknown command 是否視為錯誤
        public bool FailOnUnknown { get; set; }

        //public MotionStep()
        //{
        //    CommandText = "";
        //    Axis = "X";
        //    DependencyAxis = "Y";
        //    WaitUntilStop = true;
        //    PreMoveDelayMs = 0;
        //    MoveDelayMs = 0;
        //    ExtraDelayMs = 0;
        //    Description = "";
        //    FailOnUnknown = false;
        //}

        public override IEnumerable<string> Validate(RecipeRuntimeContext ctx)
        {
            if (string.IsNullOrWhiteSpace(CommandText))
                yield return "MotionStep.CommandText is required.";

            // 只有某些命令需要軸
            // MoveTo_Position / Halt / Wait_* 需要 Axis；Axes 類通常用 X/Y
            // 這裡先不做太嚴格，避免限制你擴充；必要時再加規則
        }

        public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
        {
            if (ctx != null && ctx.IsAbortRequested != null && ctx.IsAbortRequested())
                yield break;

            var cmd = ParseMotionCommand(CommandText);
            if (cmd == MotionTaskCommand.Unknown)
            {
                if (FailOnUnknown)
                    throw new InvalidOperationException("Unknown MotionTaskCommand: " + CommandText);

                // 不做任何事（直接忽略此 step）
                yield break;
            }

            // 將 Axis 字串轉 ACS Axis enum
            // 若 XAML 沒填 Axis/DependencyAxis，Axes 模式預設用 ctx.AxisX/ctx.AxisY
            var ax = string.IsNullOrWhiteSpace(Axis) ? ACS.SPiiPlusNET.Axis.ACSC_NONE : ParseAxis(Axis, ctx);
            var dep = string.IsNullOrWhiteSpace(DependencyAxis) ? ACS.SPiiPlusNET.Axis.ACSC_NONE : ParseAxis(DependencyAxis, ctx);

            // 決定要用哪個 constructor 參數組合：
            // AcsMoveTask(acs, axis, depAxis, action, position, depPosition, waitUntilAxisStop, description, pollTimeout, moveTimeout, extraTimeout)
            // ACSTask.cs 的建構子就是這個形狀。
            string desc = string.IsNullOrWhiteSpace(Description)
                ? $"Motion {cmd.ToString()} {Axis} {X}"
                : Description;

            if (ACS.SPiiPlusNET.Axis.ACSC_NONE!= dep) 
            {
                desc = $"{desc} {DependencyAxis} {Y}";
            }

            // moveTimeout：預設或 1~10s；這裡沿用 ctx.DefaultTimeoutSec
            TimeSpan preMoveTimeout = TimeSpan.FromMilliseconds(PreMoveDelayMs);
            TimeSpan moveTimeout = TimeSpan.FromSeconds(MoveDelayMs);
            TimeSpan extraTimeout = TimeSpan.FromMilliseconds(ExtraDelayMs);

            // 注意：AcsMoveTask 裡本身會做 WaitAxesSettled/Stop 的處理。
            switch (cmd)
            {
                case MotionTaskCommand.MoveTo_Position_Axes:
                case MotionTaskCommand.Set_Velocity:
                    {
                        // Axes 模式：若 XAML 沒指定 Axis/DependencyAxis，就用 ctx.AxisX/ctx.AxisY
                        var ax2 = (ax == ACS.SPiiPlusNET.Axis.ACSC_NONE) ? ctx.AxisX : ax;
                        var dep2 = (dep == ACS.SPiiPlusNET.Axis.ACSC_NONE) ? ctx.AxisY : dep;

                        yield return new AcsMoveTask(
                            ctx.Acs,
                            ax2, dep2,
                            cmd,
                            X, Y,
                            WaitUntilStop,
                            desc,
                            default(TimeSpan),
                            moveTimeout,
                            extraTimeout,
                            preMoveTimeout
                        );
                        yield break;
                    }

                case MotionTaskCommand.MoveTo_Position:
                    {
                        // Single axis：用 Axis 當主軸，Position 用 X
                        var ax1 = (ax == ACS.SPiiPlusNET.Axis.ACSC_NONE) ? ctx.AxisX : ax;

                        yield return new AcsMoveTask(
                            ctx.Acs,
                            ax1, ACS.SPiiPlusNET.Axis.ACSC_NONE,
                            cmd,
                            X, 0.0,
                            WaitUntilStop,
                            desc,
                            default(TimeSpan),
                            moveTimeout,
                            extraTimeout,
                            preMoveTimeout
                        );
                        yield break;
                    }

                case MotionTaskCommand.Wait_Until_Stop:
                case MotionTaskCommand.Wait_Until_Position:
                case MotionTaskCommand.Wait_Until_Settled:
                case MotionTaskCommand.Halt:
                    {
                        // Wait/Halt：可以等單軸或雙軸，看 Axis/DependencyAxis 有沒有填
                        // 若都沒填，就用 ctx.AxisX/ctx.AxisY 當預設雙軸
                        Axis axW = (ax == ACS.SPiiPlusNET.Axis.ACSC_NONE) ? ctx.AxisX : ax;
                        Axis depW = (dep == ACS.SPiiPlusNET.Axis.ACSC_NONE) ? ctx.AxisY : dep;

                        yield return new AcsMoveTask(
                            ctx.Acs,
                            axW, depW,
                            cmd,
                            0.0, 0.0,
                            WaitUntilStop,
                            desc,
                            default(TimeSpan),
                            moveTimeout,
                            extraTimeout,
                            preMoveTimeout
                        );
                        yield break;
                    }

                default:
                    // 如果 MotionTaskCommand 之後新增更多命令，先忽略/或當 Unknown
                    yield break;
            }
        }

        private static MotionTaskCommand ParseMotionCommand(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
                return MotionTaskCommand.Unknown;

            MotionTaskCommand cmd;
            if (System.Enum.TryParse(s, true, out cmd))
                return cmd;

            return MotionTaskCommand.Unknown;
        }

        private static Axis ParseAxis(string axisName, RecipeRuntimeContext ctx)
        {
            if (string.IsNullOrWhiteSpace(axisName))
                return ACS.SPiiPlusNET.Axis.ACSC_NONE;

            switch (axisName.Trim().ToUpperInvariant())
            {
                case "X": return ctx.AxisX; // 指定 AxisX = AXIS_0
                case "Y": return ctx.AxisY; // 指定 AxisY = AXIS_1
                case "Z": return ACS.SPiiPlusNET.Axis.ACSC_AXIS_2;
                case "R": return ACS.SPiiPlusNET.Axis.ACSC_AXIS_3;
                case "T1": return ACS.SPiiPlusNET.Axis.ACSC_AXIS_4;
                case "T2": return ACS.SPiiPlusNET.Axis.ACSC_AXIS_5;
                default: return ACS.SPiiPlusNET.Axis.ACSC_NONE;
            }
        }
    }

    public sealed class LaserStep : RecipeStep
    {
        public string ActionText { get; set; }
        public string Mode { get; set; }
        public string ValueStr { get; set; }
        public double Value { get; set; }
        public int WaitTimeMs { get; set; }
        public string Description { get; set; }
        public bool FailOnUnknown { get; set; } = false;

        public LaserStep()
        {
            ActionText = "Unknown";
            Mode = "";
            ValueStr = "";
            Value = 0;
            WaitTimeMs = 100;
            Description = "";
        }

        public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
        {
            if (ctx != null && ctx.IsAbortRequested != null && ctx.IsAbortRequested())
                yield break;

            var action = ParseLaserCommand(ActionText);

            if (action == LaserTaskCommand.Unknown && FailOnUnknown)
                yield return new DelayTask(0);

            // LaserTask 本身支援 Unknown，遇到 Unknown 會走 default message = "Unknown action: ..."
            yield return new LaserTask(
                ctx.Laser,
                action,
                Mode,
                ValueStr,
                Value,
                string.IsNullOrEmpty(Description) ? ("Laser " + action) : Description,
                WaitTimeMs);
        }

        private static LaserTaskCommand ParseLaserCommand(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
                return LaserTaskCommand.Unknown; // enum 內有 Unknown

            // 允許更彈性：Run / RUN / run
            LaserTaskCommand cmd;
            if (System.Enum.TryParse<LaserTaskCommand>(s, true, out cmd))
                return cmd;


            // 也允許你用一些 alias（如果你想加更多可在這裡擴）
            switch (s.Trim().ToUpperInvariant())
            {
                case "PG":
                case "PGCONFIG":
                    return LaserTaskCommand.PGConfig;
                case "ATTN":
                case "ATTENUATOR":
                    return LaserTaskCommand.Attenuator;
                default:
                    return LaserTaskCommand.Unknown;
            }
        }
    }

    /// <summary>
    /// 執行 ACS ProgramBuffer（常用於 Home 程式）
    /// BufferName: "X" / "Y" / "Z" / "R" / "T1" / "T2"，對應 MotorHomeAxisXBuffer 等
    /// </summary>
    public sealed class RunBufferStep : RecipeStep
    {
        public string BufferDesc { get; set; } = "";

        public int WaitAfterMs { get; set; } = 0;

        public ProgramBuffer Buffer { get; set; } = ProgramBuffer.ACSC_NONE;

        public override IEnumerable<string> Validate(RecipeRuntimeContext ctx)
        {
            if (Buffer == ProgramBuffer.ACSC_NONE)
                yield return "ProgramBuffer is ACSC_NONE.";
            if (ctx.Acs == null)
                yield return "RunBufferStep: ctx.Acs is null.";
        }

        public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
        {
            if (ctx.IsAbortRequested?.Invoke() == true) yield break;

            if (Buffer == ACS.SPiiPlusNET.ProgramBuffer.ACSC_NONE) yield break;

            yield return new AcsRunBufferTask(
                ctx.Acs,
                Buffer,
                default, default, default, default);

            if (WaitAfterMs > 0)
                yield return new DelayTask(WaitAfterMs, $"Wait after RunBuffer {Buffer}");
        }

        private static ACS.SPiiPlusNET.ProgramBuffer ParseBuffer(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
                return ACS.SPiiPlusNET.ProgramBuffer.ACSC_NONE;

            switch (s.Trim().ToUpperInvariant())
            {
                case "X": return ACS.SPiiPlusNET.ProgramBuffer.ACSC_BUFFER_0;
                case "Y": return ACS.SPiiPlusNET.ProgramBuffer.ACSC_BUFFER_1;
                case "Z": return ACS.SPiiPlusNET.ProgramBuffer.ACSC_BUFFER_2;
                case "R": return ACS.SPiiPlusNET.ProgramBuffer.ACSC_BUFFER_3;
                case "T1": return ACS.SPiiPlusNET.ProgramBuffer.ACSC_BUFFER_4;
                case "T2": return ACS.SPiiPlusNET.ProgramBuffer.ACSC_BUFFER_5;
                default:
                    if (System.Enum.TryParse(s, true,
                        out ACS.SPiiPlusNET.ProgramBuffer pb))
                        return pb;
                    return ACS.SPiiPlusNET.ProgramBuffer.ACSC_NONE;
            }
        }
    }

    /// <summary>
    /// 設定單一 DO 輸出（透過 IOControlEventData Messenger）
    /// Port/Bit 對應 DOPorts 的 i/8, i%8 規則
    /// </summary>
    public sealed class DIOStep : RecipeStep
    {
        /// <summary>
        /// 預設 Digital；未來可擴增 Analog（如果要支援 AO 的話，可能會需要另外一個 AO 步驟類別，或是改成更通用的 IOControlStep）
        /// </summary>
        public IOControlType ControlType { get; set; } = IOControlType.NULL;

        /// <summary>
        /// 預設 Out；未來可擴增 In（如果要讀 DI 的話，可能會需要 Input 模式，或是另外一個 DIOStep 類別）
        /// </summary>
        public IOControlDirection ControlDirection { get; set; } = IOControlDirection.NULL;

        /// <summary>Port 編號 (0-based，每 Port 8 bits)</summary>
        public int Port { get; set; } = 0;

        /// <summary>Bit 編號 (0-7)</summary>
        public int Bit { get; set; } = 0;

        /// <summary>True = ON / False = OFF</summary>
        public bool Value { get; set; } = false;

        public int DelayAfterMs { get; set; } = 50;

        public string Description { get; set; } = "";

        public override IEnumerable<string> Validate(RecipeRuntimeContext ctx)
        {
            if (Port < 0 || Port > 3)
                yield return $"DIOStep.Port={Port} out of range [0-3].";
            if (Bit < 0 || Bit > 7)
                yield return $"DIOStep.Bit={Bit} out of range [0-7].";
            if (ctx.IOControl == null)
                yield return "DIOStep: ctx.IOControl is null.";
        }

        public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
        {
            if (ctx.IsAbortRequested?.Invoke() == true) yield break;

            // 透過 Messenger 發送，與現有 RecipePageVacumnCommand 相同路徑
            yield return new IOTask(ctx.IOControl, ControlType, ControlDirection, Port, Bit, Value, DelayAfterMs);
        }
    }

    /// <summary>
    /// 觸發 BeamView 拍照並匯出，或執行其他 BeamViewTaskCommand。
    /// ActionText: "CaptureAndExport" / "Wait" 等（對應 BeamViewTaskCommand enum）
    /// TimeoutSeconds: 等待 BeamView 回應的 timeout（秒），預設 5s
    /// WaitTimeMs: 完成後延遲（ms）
    /// </summary>
    public sealed class BeamViewStep : RecipeStep
    {
        /// <summary>BeamViewTaskCommand 字串：CaptureAndExport / Wait</summary>
        public string ActionText { get; set; } = "CaptureAndExport";

        /// <summary>等待 BeamView 回應的 timeout（秒），預設 5s</summary>
        public double TimeoutSeconds { get; set; } = 5.0;

        /// <summary>完成後的延遲（ms）</summary>
        public int WaitTimeMs { get; set; } = 1000;

        /// <summary>步驟描述（可選）</summary>
        public string Description { get; set; } = "";

        public override IEnumerable<string> Validate(RecipeRuntimeContext ctx)
        {
            if (ctx.BeamView == null)
                yield return "BeamViewStep: ctx.BeamView is null，請確認 BeamView 已初始化。";
            if (string.IsNullOrWhiteSpace(ActionText))
                yield return "BeamViewStep.ActionText is required.";
        }

        public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
        {
            if (ctx != null && ctx.IsAbortRequested != null && ctx.IsAbortRequested())
                yield break;

            var action = ParseBeamViewCommand(ActionText);
            var desc = string.IsNullOrWhiteSpace(Description)
                ? $"BeamView {action}"
                : Description;

            yield return new BeamViewTask(
                ctx.BeamView,
                TimeSpan.FromSeconds(TimeoutSeconds),
                action,
                desc,
                WaitTimeMs);
        }

        private static BeamViewTaskCommand ParseBeamViewCommand(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
                return BeamViewTaskCommand.Wait;

            if (System.Enum.TryParse<BeamViewTaskCommand>(s, true, out var cmd))
                return cmd;

            return BeamViewTaskCommand.Wait;
        }
    }

    /// <summary>
    /// 功率掃描量測步驟。
    /// 對應 LaserMeasurementAutoCommand 的 for-loop 邏輯：
    ///   1. SetEnergyLevel = Maximum
    ///   2. for StartPW → EndPW (step IncrementalPW)
    ///        a. LaserTask Attenuator (SetAttnValue{WaveLength})
    ///        b. LaserTask Wait (EmittedTimeMs) — 等待雷射穩定
    ///        c. LaserTask Wait (MeasurementTimeMs) — 量測窗口
    ///        d. EnergyMaxTask CallbackForUpdateValue — 讀取功率值
    ///   3. LaserTask Energy = Adjustment (收尾)
    ///
    /// ⚠ 使用整數步數計算避免浮點累積誤差。
    /// </summary>
    public sealed class EnergyMaxStep : RecipeStep
    {
        // ── 雷射波長 ──────────────────────────────────────────────
        /// <summary>波長字串，對應 SetAttnValue{WaveLength}，預設 "532nm"</summary>
        public string WaveLength { get; set; } = "532nm";

        // ── 掃描範圍 ──────────────────────────────────────────────
        /// <summary>起始 Attenuator 值（0.0 ~ 1.0），對應 pwMeasurement.StartPW</summary>
        public double StartPW { get; set; } = 0.0;

        /// <summary>終止 Attenuator 值（不含），對應 pwMeasurement.EndPW</summary>
        public double EndPW { get; set; } = 1.0;

        /// <summary>每步遞增量，對應 pwMeasurement.IncrementalPW</summary>
        public double IncrementalPW { get; set; } = 0.1;

        // ── 時序控制 ──────────────────────────────────────────────
        /// <summary>每步設定衰減器後等待雷射穩定的時間（ms），對應 pwMeasurement.EmittedTime</summary>
        public int EmittedTimeMs { get; set; } = 1000;

        /// <summary>量測視窗時間（ms），對應 pwMeasurement.MeasurementTime</summary>
        public int MeasurementTimeMs { get; set; } = 1000;

        /// <summary>CallbackForUpdateValue 完成後的通用延遲（ms）</summary>
        public int WaitTimeMs { get; set; } = 100;

        // ── 收尾行為 ──────────────────────────────────────────────
        /// <summary>掃描完成後是否將 EnergyLevel 切回 Adjustment（預設 true，與 LaserMeasurementAutoCommand 一致）</summary>
        public bool RestoreEnergyAdjustment { get; set; } = true;

        // ── 描述 ──────────────────────────────────────────────────
        /// <summary>步驟描述（可選）</summary>
        public string Description { get; set; } = "";

        // ─────────────────────────────────────────────────────────
        #region Validate

        public override IEnumerable<string> Validate(RecipeRuntimeContext ctx)
        {
            if (ctx.EnergyMax == null)
                yield return "EnergyMaxStep: ctx.EnergyMax is null，請確認 EnergyMax 已初始化。";
            if (ctx.Laser == null)
                yield return "EnergyMaxStep: ctx.Laser is null，請確認 Laser 已連線。";
            if (IncrementalPW <= 0)
                yield return $"EnergyMaxStep.IncrementalPW={IncrementalPW} 必須 > 0。";
            if (StartPW >= EndPW)
                yield return $"EnergyMaxStep: StartPW({StartPW}) 必須小於 EndPW({EndPW})。";
        }

        #endregion

        // ─────────────────────────────────────────────────────────
        #region BuildTasks

        public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
        {
            if (ctx != null && ctx.IsAbortRequested != null && ctx.IsAbortRequested())
                yield break;

            var desc = string.IsNullOrWhiteSpace(Description)
                ? $"EnergyMax Sweep {StartPW:0.##}→{EndPW:0.##} step {IncrementalPW:0.##}"
                : Description;

            // ── Step 1：設定 EnergyLevel = Maximum ───────────────
            yield return new LaserTask(
                ctx.Laser,
                LaserTaskCommand.Energy,
                "SetEnergyLevel",
                "Maximum",
                0,
                $"{desc}: Set EnergyLevel = Maximum",
                WaitTimeMs);

            if (ctx.IsAbortRequested?.Invoke() == true) yield break;

            // ── Step 2：for StartPW → EndPW ──────────────────────
            // 使用整數步數避免浮點累積誤差（與 BeamView 迴圈設計原則一致）
            int steps = (int)Math.Ceiling((EndPW - StartPW) / IncrementalPW);

            for (int i = 0; i < steps; i++)
            {
                if (ctx.IsAbortRequested?.Invoke() == true) yield break;

                double curAttenValue = StartPW + i * IncrementalPW;
                // 防止因浮點誤差超出 EndPW
                if (curAttenValue >= EndPW) break;

                // ── 2a. 設定 Attenuator ──────────────────────────
                yield return new LaserTask(
                    ctx.Laser,
                    LaserTaskCommand.Attenuator,
                    $"SetAttnValue{WaveLength}",
                    WaveLength,
                    curAttenValue,
                    $"{desc} [{i + 1}/{steps}]: Set AttnValue = {curAttenValue:0.###}",
                    WaitTimeMs);

                if (ctx.IsAbortRequested?.Invoke() == true) yield break;

                // ── 2b. 等待雷射穩定 (EmittedTime) ───────────────
                yield return new LaserTask(
                    ctx.Laser,
                    LaserTaskCommand.Wait,
                    WaveLength,
                    "",
                    0,
                    $"{desc} [{i + 1}/{steps}]: Wait EmittedTime {EmittedTimeMs} ms",
                    EmittedTimeMs);

                if (ctx.IsAbortRequested?.Invoke() == true) yield break;

                // ── 2c. 量測視窗 (MeasurementTime) ───────────────
                yield return new LaserTask(
                    ctx.Laser,
                    LaserTaskCommand.Wait,
                    WaveLength,
                    "",
                    0,
                    $"{desc} [{i + 1}/{steps}]: Wait MeasurementTime {MeasurementTimeMs} ms",
                    MeasurementTimeMs);

                if (ctx.IsAbortRequested?.Invoke() == true) yield break;

                // ── 2d. EnergyMax 讀值回調 ────────────────────────
                yield return new EnergyMaxTask(
                    ctx.EnergyMax,
                    EnergyMaxTaskCommand.CallbackForUpdateValue,
                    "CallbackForUpdateValue",
                    WaitTimeMs);
            }

            if (ctx.IsAbortRequested?.Invoke() == true) yield break;

            // ── Step 3：收尾 — 切回 Adjustment（與 LaserMeasurementAutoCommand 一致）──
            if (RestoreEnergyAdjustment)
            {
                yield return new LaserTask(
                    ctx.Laser,
                    LaserTaskCommand.Energy,
                    "SetEnergyLevel",
                    "Adjustment",
                    0,
                    $"{desc}: Restore EnergyLevel = Adjustment",
                    WaitTimeMs);
            }
        }

        #endregion
    }
}
