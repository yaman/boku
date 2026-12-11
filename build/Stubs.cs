global using KeyboardInput = Boku.Common.KeyboardInput;

// Stubs for XNA namespaces that MonoGame does not implement.
namespace Microsoft.Xna.Framework.GamerServices { }
namespace Microsoft.Xna.Framework.Storage { }
namespace Microsoft.Xna.Framework.Xact { }
namespace Microsoft.Xna.Framework.Avatar { }

namespace Microsoft.Xna.Framework.Net
{
    public enum NetworkSessionEndReason
    {
        ClientSignedOut,
        Disconnected,
        HostEndedSession,
        RemovedByHost,
    }
}

namespace System.Web.Script.Serialization
{
    public class JavaScriptSerializer
    {
        public T Deserialize<T>(string input)
        {
            return System.Text.Json.JsonSerializer.Deserialize<T>(input);
        }
    }
}
