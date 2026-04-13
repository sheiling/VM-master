using VM.Common.EventMgrLib;
using VM.Start.Models;

namespace VM.Start.Events
{
    public class CurrentUserChangedEvent : PubSubEvent<UserModel>
    {
    }
}
