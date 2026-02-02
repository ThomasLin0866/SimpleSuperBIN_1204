using ACS.SPiiPlusNET;
using System;
using System.Collections.Generic;
using Win_ACSController_472.Interface;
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

        public XY(double x, double y)
        {
            X = x;
            Y = y;
        }
    }

    public class RecipeRuntimeContext
    {
        public IAcsControllerService Acs { get; set; }
        public ILaserService Laser { get; set; }

        public Axis AxisX { get; set; }
        public Axis AxisY { get; set; }

        // VM 注入：依 Source 取得點序列（你會提供「已含 offset」的 points）
        public Func<PathSource, IList<XY>> PathProvider { get; set; }

        // 對接 _FlowControlAbort / _FlowControlRunningAbort
        public Func<bool> IsAbortRequested { get; set; }

        public double DefaultTimeoutSec { get; set; }

        public RecipeRuntimeContext()
        {
            AxisX = Axis.ACSC_AXIS_0;
            AxisY = Axis.ACSC_AXIS_1;
            DefaultTimeoutSec = 10;
        }
    }
}
