using System.Collections.Generic;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperbIN_472.FlowControl
{
    public enum FlowControlTaskCommand
    {
        Start,
        Stop,
        Reset,
        UpgradeProcess,
        Delay,
        Unknown = 5
    }

    public class TaskFlowControlMessage : BaseDeviceTaskCommandMessage
    {
        public TaskFlowControlMessage(string sourceModule, FlowControlTaskCommand taskCommand, Dictionary<string, string> parameters = null) : base(sourceModule)
        {
            Instruction = taskCommand;
            if (parameters != null) Parameters = parameters;
        }

        public FlowControlTaskCommand Instruction { get; }
        public override string CommandType => "FlowControlTaskCommand";
        public Dictionary<string, string> Parameters { get; set; } = new Dictionary<string, string>();
    }
}
