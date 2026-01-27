using ACS.SPiiPlusNET;
using SimpleSuperBIN_DLL.Factory.Recipies;
using System;
using System.Collections.Generic;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Model;
using Win_BeamView_DLL.Interface;
using Win_BeamView_DLL.Model;
using Win_EnergyMax_DLL.Interface;
using Win_EnergyMax_DLL.Model;
using Win_LaserControl_DLL.Core;
using Win_LaserControl_DLL.Model;
using Win_SuperBBase_DLL.DeviceTask;

namespace SimpleSuperbIN_472.FlowControl
{
    public sealed class RecipeTaskFactory
    {
        private readonly IAcsControllerService _acs;
        private readonly ILaserService _laser;
        private readonly IBeamViewAdapter _beam;
        private readonly IEnergyMaxAdapter _energyMax;
        private readonly TimeSpan _defaultTimeout;

        public RecipeTaskFactory(IAcsControllerService acs, ILaserService laser, IBeamViewAdapter beam, IEnergyMaxAdapter energyMax, TimeSpan? defaultTimeout = null)
        {
            _acs = acs;
            _laser = laser;
            _beam = beam;
            _energyMax = energyMax;
            _defaultTimeout = defaultTimeout ?? TimeSpan.FromSeconds(3);
        }

        public IEnumerable<IDeviceTask> BuildTasks(Recipe recipe)
        {
            string sectionStr;
            foreach (var s in recipe.Steps)
            {
                switch (s.Type)
                {
                    // ---- Motion.MoveTo ----
                    case "Motion.MoveTo":
                        {
                            string axisStr = RecipeParamHelper.GetValueOrNull(s.Attrs, "axis");
                            string posStr = RecipeParamHelper.GetValueOrNull(s.Attrs, "position");
                            string waitStr = RecipeParamHelper.GetValueOrNull(s.Attrs, "waitUntilStop");

                            axisStr = RecipeParamHelper.Expand(axisStr, recipe.Params);
                            var axis = ParseAxis(axisStr);
                            var pos = RecipeParamHelper.GetDouble(posStr, recipe.Params);
                            var wait = RecipeParamHelper.GetBool(waitStr, recipe.Params, defaultValue: true);

                            yield return new AcsMoveTask(
                                _acs, 
                                axis, Axis.ACSC_NONE,
                                MotionTaskCommand.MoveTo_Position,
                                pos, 0.0, 
                                true, description: $"Move {axis} > {pos}", default, default, default);
                        }
                        break;

                    // ---- Laser ----
                    case "Laser":
                        {
                            sectionStr = RecipeParamHelper.GetValueOrNull(s.Attrs, "section");
                            var sectionLaser = ParsetLaserCommand(sectionStr);
                            var mode = RecipeParamHelper.GetValueOrNull(s.Attrs, "mode");
                            var value = double.Parse(RecipeParamHelper.GetValueOrNull(s.Attrs, "value"), 0);
                            var valueStr = RecipeParamHelper.GetValueOrNull(s.Attrs, "valueStr");
                            yield return new LaserTask(
                                _laser, sectionLaser, mode, valueStr, value,
                                description: $"Laser: {s.Type} {mode} {valueStr} {value}", 1000);
                            break;
                        }

                    // ---- EnergyMax ----
                    case "EnergyMax":
                        {
                            sectionStr = RecipeParamHelper.GetValueOrNull(s.Attrs, "section");
                            var sectionEnergyMax = ParsetEnergyMaxCommand(sectionStr);
                            var commandStr = RecipeParamHelper.GetValueOrNull(s.Attrs, "command");
                            var commandEnergyMax = commandStr?.ToUpperInvariant();
                            yield return new EnergyMaxTask(
                                _energyMax, sectionEnergyMax, commandEnergyMax, 1000);
                            break;
                        }

                    // ---- BeamView ----
                    case "BeamView":
                        sectionStr = RecipeParamHelper.GetValueOrNull(s.Attrs, "section");
                        var sectionBeamView = ParsetBeamViewCommand(sectionStr);
                        var tmoMsStr = RecipeParamHelper.GetValueOrNull(s.Attrs, "timeoutMs");
                        var tmoMs = RecipeParamHelper.GetInt(tmoMsStr, recipe.Params, 3000);
                        yield return new BeamViewTask(_beam, TimeSpan.FromMilliseconds(tmoMs),
                            sectionBeamView, $"BeamView: {sectionBeamView}");
                        break;

                    default:
                        throw new NotSupportedException($"Unknown step type: {s.Type}");
                }
            }
        }

        private static LaserTaskCommand ParsetLaserCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
                return LaserTaskCommand.Unknown;
            switch (command.ToUpperInvariant())
            {
                case "FIRE":
                    return LaserTaskCommand.Fire;
                case "RUN":
                    return LaserTaskCommand.Run;
                case "STOP":
                    return LaserTaskCommand.Stop;
                case "ENERGY":
                    return LaserTaskCommand.Energy;
                case "PGCONFIG":
                    return LaserTaskCommand.PGConfig;
                case "ATTENUATOR":
                    return LaserTaskCommand.Attenuator;
                case "BURST":
                    return LaserTaskCommand.Burst;
                default:
                    return LaserTaskCommand.Unknown;
            }
        }

        private static EnergyMaxTaskCommand ParsetEnergyMaxCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
                return EnergyMaxTaskCommand.Unknown;
            switch (command.ToUpperInvariant())
            {
                case "READ":
                    return EnergyMaxTaskCommand.Read;
                case "RESET":
                    return EnergyMaxTaskCommand.Reset;
                default:
                    return EnergyMaxTaskCommand.Unknown;
            }
        }

        private static BeamViewTaskCommand ParsetBeamViewCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
                return BeamViewTaskCommand.Unknown;
            switch (command.ToUpperInvariant())
            {
                case "CLEARSAMPLES":
                    return BeamViewTaskCommand.ClearSamples;
                case "START":
                    return BeamViewTaskCommand.Start;
                case "CAPTUREANDEXPORT":
                    return BeamViewTaskCommand.CaptureAndExport;
                case "STOP":
                    return BeamViewTaskCommand.Stop;
                default:
                    return BeamViewTaskCommand.Unknown;
            }
        }

        private static Axis ParseAxis(string axisName)
        {
            if (string.IsNullOrWhiteSpace(axisName))
                return Axis.ACSC_NONE;

            switch (axisName.ToUpperInvariant())
            {
                case "X":
                    return Axis.ACSC_AXIS_0;
                case "Y":
                    return Axis.ACSC_AXIS_1;
                case "Z":
                    return Axis.ACSC_AXIS_3;
                case "R":
                    return Axis.ACSC_AXIS_4;
                case "T1":
                    return Axis.ACSC_AXIS_5;
                case "T2":
                    return Axis.ACSC_AXIS_6;
                default:
                    return Axis.ACSC_NONE;
            }
        }
    }
}
