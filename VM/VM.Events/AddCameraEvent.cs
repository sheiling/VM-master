using VM.Common.Enums;
using VM.Common.EventMgrLib;
using VM.Core;

namespace VM.Events
{
    public class AddCameraEvent : PubSubEvent<AddCameraEventParamModel>
    {
    }
    public class AddCameraEventParamModel
    {
        public CameraBase Camera { get; set; }
        public eOperateType OperateType { get; set; }
    }
}
