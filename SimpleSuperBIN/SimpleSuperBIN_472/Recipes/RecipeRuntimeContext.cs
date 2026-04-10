using ACS.SPiiPlusNET;
using System;
using System.Collections.Generic;
using Win_ACSController_472.Interface;
using Win_BeamView_DLL.Interface;
using Win_EnergyMax_DLL.Interface;
using Win_IOController_DLL.Interface;
using Win_LaserControl_DLL.Core;

namespace SimpleSuperbIN_472.Recipes
{
    public enum PathSource
    {
        RecipeManagerList,
        Dxf
    }

    public struct XY
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double? Attenuator { get; set; }
        public int? BurstCount { get; set; }

        public XY(double x, double y)
        {
            X = x;
            Y = y;
            Attenuator = null;
            BurstCount = null;
        }
    }

    public class RecipeRuntimeContext
    {
        public IAcsControllerService Acs { get; set; }
        public IIOControl IOControl { get; set; }
        public IBeamViewAdapter BeamView { get; set; }

        public Axis AxisX { get; set; }
        public Axis AxisY { get; set; }
        public Func<PathSource, IList<XY>> PathProvider { get; set; }

        // 對接 _FlowControlAbort / _FlowControlRunningAbort
        public Func<bool> IsAbortRequested { get; set; }

        public double DefaultTimeoutMs { get; set; }

        public Func<ILaserService> LaserProvider { get; set; }
        public Func<IEnergyMaxAdapter> EnergyMaxProvider { get; set; }

        public ILaserService Laser => LaserProvider?.Invoke();
        public IEnergyMaxAdapter EnergyMax => EnergyMaxProvider?.Invoke();

        public RecipeRuntimeContext()
        {
            AxisX = Axis.ACSC_AXIS_0;
            AxisY = Axis.ACSC_AXIS_1;
            DefaultTimeoutMs = 10;
        }
    }
}
