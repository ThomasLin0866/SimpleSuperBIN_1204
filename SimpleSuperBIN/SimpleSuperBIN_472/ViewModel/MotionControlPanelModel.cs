using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using System.Windows.Threading;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.ViewModel;
using Win_ACSController_472.ViewModel.ControlModel;
using ACS.SPiiPlusNET;
using Win_ACSController_472.Interface;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.Model.Config;
using System.Collections.ObjectModel;
using Win_VisionControl_DLL.Model;

namespace SimpleSuperBIN_472.ViewModel
{
    public class MotionControlPanelModel : NotifyObjectBase, IRecipient<AxisEventData>, IRecipient<AxisData>
    {
        public override string ModelName { get; set; } = "MotionControlPanelModel";
        public MotionControlPanelModel() { }

        public MotionControlPanelModel(IMessenger messenger, AcsControllerService acsControllerService, AxisData[] axisDatas, PointPositionData pointPositionData, MotionPositionData motionPositionData)
        {
            if (null == messenger)
                _Messenger = WeakReferenceMessenger.Default;
            else
                _Messenger = messenger;
            this._AcsControllerService = acsControllerService;
            _Messenger.Register<AxisData>(this);
            _Messenger.Register<AxisEventData>(this);
            _Messenger.Register<MotionTaskCommandMessage>(this, HandleMotionTaskCommandMessage);
            AxisData = axisDatas;
            AxisXControlViewModel = new AxisUserControlModel(_Messenger, acsControllerService, AxisData[0]);
            AxisY0ControlViewModel = new AxisUserControlModel(_Messenger, acsControllerService, AxisData[1]);
            AxisY1ControlViewModel = new AxisUserControlModel(_Messenger, acsControllerService, AxisData[2]);
            AxisZControlViewModel = new AxisUserControlModel(_Messenger, acsControllerService, AxisData[3]);
            AxisRControlViewModel = new AxisUserControlModel(_Messenger, acsControllerService, AxisData[4]);

            this.Default_PP = new ObservableCollection<PPType>(pointPositionData.PPDatas);
            this.MPTDatas = new ObservableCollection<MPTType>(motionPositionData.MPTDatas);
        }

        private AxisUserControlModel[] _AxisUserControlModels = new AxisUserControlModel[5];
        public AxisUserControlModel AxisXControlViewModel 
        { 
            get => _AxisUserControlModels[0]; 
            set { 
                _AxisUserControlModels[0] = value;
                OnPropertyChanged(nameof(AxisXControlViewModel));
            } 
        }
        public AxisUserControlModel AxisY0ControlViewModel { get => _AxisUserControlModels[1]; set { _AxisUserControlModels[1] = value; OnPropertyChanged(nameof(AxisY0ControlViewModel)); } }
        public AxisUserControlModel AxisY1ControlViewModel { get => _AxisUserControlModels[2]; set { _AxisUserControlModels[2] = value; OnPropertyChanged(nameof(AxisY1ControlViewModel)); } }
        public AxisUserControlModel AxisZControlViewModel { get => _AxisUserControlModels[3]; set { _AxisUserControlModels[3] = value; OnPropertyChanged(nameof(AxisZControlViewModel)); } }
        public AxisUserControlModel AxisRControlViewModel { get => _AxisUserControlModels[4]; set { _AxisUserControlModels[4] = value; OnPropertyChanged(nameof(AxisRControlViewModel)); } }

        private PointPositionData _PointPositionData;
        public PointPositionData PointPositionData { get => _PointPositionData; set { _PointPositionData = value; OnPropertyChanged(nameof(PointPositionData)); } }
        
        private ObservableCollection<PPType> _Default_PP;
        public ObservableCollection<PPType> Default_PP
        {
            get => _Default_PP;
            set 
            {
                _Default_PP = value; OnPropertyChanged(nameof(Default_PP)); 
            }
        }

        private ObservableCollection<MPTType> _MPTDatas = new ObservableCollection<MPTType>();
        public ObservableCollection<MPTType> MPTDatas
        {
            get => _MPTDatas;
            set
            {
                _MPTDatas = value;
                OnPropertyChanged(nameof(MPTDatas));
            }
        }

        private readonly IMessenger _Messenger;
        private AcsControllerService _AcsControllerService;
        private AxisData[] _AxisData = new AxisData[5] { new AxisData(), new AxisData(), new AxisData(), new AxisData(), new AxisData() };

        public AxisData AxisX { get => AxisData[0]; set { AxisData[0] = value; OnPropertyChanged(nameof(AxisX)); } }
        public AxisData AxisY0 { get => AxisData[1]; set { AxisData[1] = value; OnPropertyChanged(nameof(AxisY0)); } }
        public AxisData AxisY1 { get => AxisData[2]; set { AxisData[2] = value; OnPropertyChanged(nameof(AxisY1)); } }
        public AxisData AxisZ { get => AxisData[3]; set { AxisData[3] = value; OnPropertyChanged(nameof(AxisZ)); } }
        public AxisData AxisR { get => AxisData[4]; set { AxisData[4] = value; OnPropertyChanged(nameof(AxisR)); } }

        public AxisData[] AxisData
        {
            get => _AxisData;
            set { _AxisData = value; OnPropertyChanged(nameof(AxisData)); }
        }

        private int _MotionPositionSelectIndex = -1;
        public int MotionPositionSelectIndex { get => _MotionPositionSelectIndex; set { _MotionPositionSelectIndex = value; OnPropertyChanged(nameof(MotionPositionSelectIndex)); } }

        private bool _IsConnected = false;
        public bool IsConnected { get => _IsConnected; set { _IsConnected = value; OnPropertyChanged(nameof(IsConnected)); } }

        #region IMessenger

        public void Receive(AxisEventData eventData)
        {
            var tmpAxis = eventData._AxisData;
            string msg = eventData._msg;
            foreach (var cell in AxisData)
            {
                if (eventData?._Axis == cell.AxisNo)
                {
                }
            }
            switch (msg)
            {
                case "Connect":
                    {
                        IsConnected = true;
                        break;
                    }
                case "Disconnect":
                    {
                        IsConnected = false;
                        break;
                    }
                case "Motion":
                    {
                        var localAxisData = AxisData.FirstOrDefault(cell => cell.MotionAxis == tmpAxis.MotionAxis && cell.MotionForward == MotionForward.Halt);

                        double lfVelocity = localAxisData.Velocity;
                        if (tmpAxis.MotionForward == MotionForward.Positive)
                        {
                            if (lfVelocity < 0) lfVelocity = lfVelocity * (-1);
                        }
                        else if (tmpAxis.MotionForward == MotionForward.Negative)
                        {
                            if (lfVelocity > 0) lfVelocity = lfVelocity * (-1);
                        }
                        switch (tmpAxis.MotionAxis)
                        {
                            case MotionAxis.X:
                                {
                                    if ((_AcsControllerService.GetAxisMotorState(AxisX.AxisNo) & MotorStates.ACSC_MST_ENABLE) != 0)
                                    {
                                        if (tmpAxis.MotionForward == MotionForward.Halt)
                                        {
                                            _AcsControllerService?.HaltAxis(AxisX.AxisNo);
                                        }
                                        else
                                        {
                                            _AcsControllerService?.JogAxis(AxisX.AxisNo, AxisX.Velocity, true);
                                        }
                                    }
                                    break;
                                }
                            case MotionAxis.Y:
                                {
                                    if (AxisY0.GroupNo == AxisY1.GroupNo && AxisY0.GroupNo != -1)
                                    {
                                        if ((_AcsControllerService.GetAxisMotorState(AxisY0.AxisNo) & MotorStates.ACSC_MST_ENABLE) != 0
                                            && (_AcsControllerService.GetAxisMotorState(AxisY1.AxisNo) & MotorStates.ACSC_MST_ENABLE) != 0)
                                        {
                                            Axis[] axes = new Axis[] { AxisY0.AxisNo, AxisY1.AxisNo, Axis.ACSC_NONE };
                                            GlobalDirection[] globalDirections = new GlobalDirection[] { AxisY0.GlobalDirection, AxisY1.GlobalDirection };

                                            if (tmpAxis.MotionForward == MotionForward.Halt)
                                            {
                                                _AcsControllerService?.HaltAxes(axes);
                                            }
                                            else
                                            {
                                                _AcsControllerService?.JogAxes(axes, globalDirections, AxisY0.Velocity, true);
                                            }
                                        }
                                    }
                                    else
                                    {
                                        if (tmpAxis.MotionForward == MotionForward.Halt)
                                        {
                                            _AcsControllerService?.HaltAxis(AxisY0.AxisNo);
                                        }
                                        else
                                        {
                                            _AcsControllerService?.JogAxis(AxisY0.AxisNo, lfVelocity, true);
                                        }
                                    }
                                    break;
                                }
                            case MotionAxis.Z:
                                {
                                    if ((_AcsControllerService.GetAxisMotorState(AxisZ.AxisNo) & MotorStates.ACSC_MST_ENABLE) != 0)
                                    {
                                        if (tmpAxis.MotionForward == MotionForward.Halt)
                                        {
                                            _AcsControllerService?.HaltAxis(AxisZ.AxisNo);
                                        }
                                        else
                                        {
                                            _AcsControllerService?.JogAxis(AxisZ.AxisNo, AxisZ.Velocity, true);
                                        }
                                    }
                                    break;
                                }
                            case MotionAxis.R:
                                {
                                    if ((_AcsControllerService.GetAxisMotorState(AxisR.AxisNo) & MotorStates.ACSC_MST_ENABLE) != 0)
                                    {
                                        if (tmpAxis.MotionForward == MotionForward.Halt)
                                        {
                                            _AcsControllerService?.HaltAxis(AxisR.AxisNo);
                                        }
                                        else
                                        {
                                            _AcsControllerService?.JogAxis(AxisR.AxisNo, AxisR.Velocity, true);
                                        }
                                    }
                                    break;
                                }
                        }
                        break;
                    }
            }
        }

        public void Receive(AxisData axisData)
        {
            _Messenger?.Send($"{axisData.MotionAxis},{axisData.MotionForward}");

            double lfVel_Pos_Dis = 0;
            switch (axisData.MotionAxis)
            {
                case MotionAxis.X:
                    {
                        if ((_AcsControllerService.GetAxisMotorState(AxisX.AxisNo) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _AcsControllerService?.HaltAxis(AxisX.AxisNo);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                if (axisData.MotionForward == MotionForward.Positive)
                                {
                                    lfVel_Pos_Dis = (AxisX.Velocity < 0) ? -AxisX.Velocity : AxisX.Velocity;
                                }
                                else if (axisData.MotionForward == MotionForward.Negative)
                                {
                                    lfVel_Pos_Dis = (AxisX.Velocity > 0) ? -AxisX.Velocity : AxisX.Velocity;
                                }
                                _AcsControllerService?.JogAxis(AxisX.AxisNo, lfVel_Pos_Dis, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                if (axisData.MotionForward == MotionForward.Positive)
                                {
                                    lfVel_Pos_Dis = (AxisX.Position_Distance < 0) ? -AxisX.Position_Distance : AxisX.Position_Distance;
                                }
                                else if (axisData.MotionForward == MotionForward.Negative)
                                {
                                    lfVel_Pos_Dis = (AxisX.Position_Distance > 0) ? -AxisX.Position_Distance : AxisX.Position_Distance;
                                }
                                _AcsControllerService?.MoveToPoint(AxisX.AxisNo, AxisX.Position_Distance, axisData.MotionFlags == MotionFlags.ACSC_AMF_RELATIVE);
                            }
                        }
                        break;
                    }
                case MotionAxis.Y:
                    {
                        if (AxisY0.GroupNo == AxisY1.GroupNo && AxisY0.GroupNo != -1)
                        {
                            if ((_AcsControllerService.GetAxisMotorState(AxisY0.AxisNo) & MotorStates.ACSC_MST_ENABLE) != 0
                                && (_AcsControllerService.GetAxisMotorState(AxisY1.AxisNo) & MotorStates.ACSC_MST_ENABLE) != 0)
                            {
                                Axis[] axes = new Axis[] { AxisY0.AxisNo, AxisY1.AxisNo, Axis.ACSC_NONE };
                                GlobalDirection[] globalDirections = new GlobalDirection[] { AxisY0.GlobalDirection, AxisY1.GlobalDirection };

                                if (axisData.MotionForward == MotionForward.Halt)
                                {
                                    _AcsControllerService?.HaltAxes(axes);
                                }
                                else if (axisData.MotionType == MotionTypeEnum.Jog)
                                {
                                    if (axisData.MotionForward == MotionForward.Positive)
                                    {
                                        lfVel_Pos_Dis = (AxisY0.Velocity < 0) ? -AxisY0.Velocity : AxisY0.Velocity;
                                    }
                                    else if (axisData.MotionForward == MotionForward.Negative)
                                    {
                                        lfVel_Pos_Dis = (AxisY0.Velocity > 0) ? -AxisY0.Velocity : AxisY0.Velocity;
                                    }
                                    _AcsControllerService?.JogAxes(axes, globalDirections, lfVel_Pos_Dis, true);
                                }
                                else if (axisData.MotionType == MotionTypeEnum.Step)
                                {
                                    double[] pos_dis = new double[] { AxisY0.Position_Distance, AxisY1.Position_Distance, 0 };
                                    if (axisData.MotionForward == MotionForward.Positive)
                                    {
                                        if (AxisY0.Position_Distance < 0)
                                        {
                                            pos_dis = new double[] { -AxisY0.Position_Distance, -AxisY1.Position_Distance, 0 };
                                        }
                                    }
                                    else if (axisData.MotionForward == MotionForward.Negative)
                                    {
                                        if (AxisY0.Position_Distance > 0)
                                        {
                                            pos_dis = new double[] { -AxisY0.Position_Distance, -AxisY1.Position_Distance, 0 };
                                        }
                                    }
                                    _AcsControllerService?.MoveAxesToPoint(axes, pos_dis, axisData.MotionFlags == MotionFlags.ACSC_AMF_RELATIVE);
                                }
                            }
                        }
                        else
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _AcsControllerService?.HaltAxis(AxisY0.AxisNo);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _AcsControllerService?.JogAxis(AxisY0.AxisNo, AxisY0.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _AcsControllerService?.MoveToPoint(AxisY0.AxisNo, AxisY0.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.Z:
                    {
                        if ((_AcsControllerService.GetAxisMotorState(AxisZ.AxisNo) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _AcsControllerService?.HaltAxis(AxisZ.AxisNo);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _AcsControllerService?.JogAxis(AxisZ.AxisNo, AxisZ.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _AcsControllerService?.MoveToPoint(AxisZ.AxisNo, AxisZ.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.R:
                    {
                        if ((_AcsControllerService.GetAxisMotorState(AxisR.AxisNo) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _AcsControllerService?.HaltAxis(AxisR.AxisNo);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _AcsControllerService?.JogAxis(AxisR.AxisNo, AxisR.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _AcsControllerService?.MoveToPoint(AxisR.AxisNo, AxisR.Position_Distance, true);
                            }
                        }
                        break;
                    }
            }
        }

        #endregion

        public bool ACSConnect(int mode, string ip, int port)
        {
            bool success = true;
            switch (mode)
            {
                case 0:
                    {
                        success = _AcsControllerService.OpenTcpIpConnection(ip, port);
                        break;
                    }
                case 1:
                    {
                        success = _AcsControllerService.OpenSimulatorConnection();
                        break;
                    }
            }
            if (success)
            {
                _AcsControllerService?.EnableAxis(AxisX.AxisNo);
                _AcsControllerService?.EnableAxis(AxisY0.AxisNo);
                _AcsControllerService?.EnableAxis(AxisY1.AxisNo);
                _AcsControllerService?.EnableAxis(AxisZ.AxisNo);
                _AcsControllerService?.EnableAxis(AxisR.AxisNo);
            }
            IsConnected = success;
            return success;
        }

        protected void Dispose(bool disposing)
        {
            if (disposing)
            {
                _Messenger.UnregisterAll(this);
            }
            base.Dispose(disposing);
        }

        public void HandleMotionTaskCommandMessage(object recipient, MotionTaskCommandMessage message)
        {
            var axis = message.Parameters.ContainsKey("Axis") ? (Axis)System.Enum.Parse(typeof(Axis), message.Parameters["Axis"]) : Axis.ACSC_NONE;
            if (Axis.ACSC_NONE == axis) return;
            int ptrAxis = -1;
            for (int i = 0; i < _AxisData.Length; i++)
            {
                if (axis == _AxisData[i].AxisNo)
                {
                    ptrAxis = i;
                }
            }
            if (ptrAxis < 0) return;
            switch (message.Instruction)
            {
                case MotionTaskCommand.Halt:
                    _AxisData[ptrAxis].MotionForward = MotionForward.Halt;
                    break;
                //case MotionTaskCommand.Forward_Positive:
                //    _AxisData[ptrAxis].MotionForward = MotionForward.Positive;
                //    break;
                //case MotionTaskCommand.Forward_Negative:
                //    _AxisData[ptrAxis].MotionForward = MotionForward.Negative;
                //    break;
                case MotionTaskCommand.MoveTo_Position:
                    var posX = message.Parameters.ContainsKey("Position") ? double.Parse(message.Parameters["Position"]) : 0.0;
                    _AcsControllerService.MoveToPoint(axis, posX, message.Parameters.ContainsKey("Relative") ? bool.Parse(message.Parameters["Relative"]) : false);
                    break;
            }
        }
    }
}
