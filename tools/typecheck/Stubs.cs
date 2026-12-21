// Just enough of the Unity packages' public API for tools/typecheck.sh to type-check the game without Unity.
// Never compiled into the game (tools/ is outside Assets/).
using System; using System.Collections.Generic; using System.Threading.Tasks; using Unity.Collections; using UnityEngine;
namespace Unity.AI.Navigation {
  public enum CollectObjects { All, Volume, Children }
  public class NavMeshSurface : MonoBehaviour { public CollectObjects collectObjects; public UnityEngine.AI.NavMeshCollectGeometry useGeometry; public LayerMask layerMask; public void BuildNavMesh(){} public bool overrideVoxelSize; public float voxelSize; public bool overrideTileSize; public int tileSize; public int agentTypeID; }
  public class NavMeshModifier : MonoBehaviour { public bool overrideArea; public int area; public bool ignoreFromBuild; }
  public class NavMeshLink : MonoBehaviour { public Vector3 startPoint, endPoint; public float width; public bool bidirectional; public int area; public void UpdateLink(){} }
}
namespace Unity.Networking.Transport {
  using Unity.Jobs;
  public struct NetworkEndpoint { public static NetworkEndpoint AnyIpv4; }
  public struct NetworkSettings { }
  public struct NetworkPipeline { public static NetworkPipeline Null; }
  public struct ReliableSequencedPipelineStage { } public struct FragmentationPipelineStage { } public struct UnreliableSequencedPipelineStage { }
  public struct WebSocketNetworkInterface { }
  public struct NetworkConnection : IEquatable<NetworkConnection> { public bool IsCreated; public NetworkEvent.Type PopEvent(NetworkDriver d, out DataStreamReader r){ r=default(DataStreamReader); return 0; } public bool Equals(NetworkConnection o)=>true; public static bool operator==(NetworkConnection a, NetworkConnection b)=>true; public static bool operator!=(NetworkConnection a, NetworkConnection b)=>false; public override bool Equals(object o)=>true; public override int GetHashCode()=>0; }
  public struct NetworkEvent { public enum Type : short { Empty, Data, Connect, Disconnect } }
  public struct NetworkDriver : IDisposable { public bool IsCreated; public static NetworkDriver Create(NetworkSettings s)=>default(NetworkDriver); public static NetworkDriver Create<T>(T i, NetworkSettings s) where T: struct =>default(NetworkDriver);
    public int Bind(NetworkEndpoint e)=>0; public int Listen()=>0; public NetworkConnection Connect(NetworkEndpoint e)=>default(NetworkConnection); public NetworkConnection Accept()=>default(NetworkConnection); public void Disconnect(NetworkConnection c){} public JobHandle ScheduleUpdate()=>default(JobHandle); public void Dispose(){}
    public NetworkPipeline CreatePipeline(params Type[] t)=>default(NetworkPipeline);
    public NetworkEvent.Type PopEventForConnection(NetworkConnection c, out DataStreamReader r){ r=default(DataStreamReader); return 0; }
    public int BeginSend(NetworkConnection c, out DataStreamWriter w, int n=0){ w=default(DataStreamWriter); return 0; } public int BeginSend(NetworkPipeline p, NetworkConnection c, out DataStreamWriter w, int n=0){ w=default(DataStreamWriter); return 0; } public int EndSend(DataStreamWriter w)=>0; }
}
namespace Unity.Collections {
  public struct DataStreamReader { public int Length; public void ReadBytes(NativeArray<byte> a){} }
  public struct DataStreamWriter { public bool WriteBytes(NativeArray<byte> a)=>true; }
}
namespace Unity.Networking.Transport.Relay {
  public struct RelayServerData { public NetworkEndpoint Endpoint; public RelayServerData(Unity.Services.Relay.Models.Allocation a, string t){Endpoint=default(NetworkEndpoint);} public RelayServerData(Unity.Services.Relay.Models.JoinAllocation a, string t){Endpoint=default(NetworkEndpoint);} }
  public static class RelayParameterExtensions { public static NetworkSettings WithRelayParameters(this NetworkSettings s, ref RelayServerData d, int r=0)=>s; }
}
namespace Unity.Services.Core {
  public enum ServicesInitializationState { Uninitialized, Initializing, Initialized }
  public class ServicesInitializationException : Exception { } public class RequestFailedException : Exception { public int ErrorCode; }
  public class InitializationOptions { }
  public static class UnityServices { public static ServicesInitializationState State; public static Task InitializeAsync()=>null; public static Task InitializeAsync(InitializationOptions o)=>null; }
}
namespace Unity.Services.Authentication { public interface IAuthenticationService { bool IsSignedIn {get;} string PlayerId {get;} Task SignInAnonymouslyAsync(); void SwitchProfile(string p); }
  public static class AuthenticationService { public static IAuthenticationService Instance; } 
  public static class AuthenticationExtensions { public static Unity.Services.Core.InitializationOptions SetProfile(this Unity.Services.Core.InitializationOptions o, string p)=>o; } }
namespace Unity.Services.Lobbies.Models {
  public class DataObject { public enum VisibilityOptions { Public, Member, Private } public string Value; public DataObject(VisibilityOptions v, string s){} }
  public class QueryFilter { public enum FieldOptions { MaxPlayers=1, AvailableSlots, Name } public enum OpOptions { CONTAINS, EQ } public QueryFilter(FieldOptions f, string v, OpOptions o){} }
  public class Player { public string Id; }
  public class Lobby { public string Id, HostId, LobbyCode, Name; public List<Player> Players; public Dictionary<string,DataObject> Data; public int AvailableSlots; }
}
namespace Unity.Services.Lobbies {
  using Models;
  public class CreateLobbyOptions { public bool? IsPrivate; public Dictionary<string,DataObject> Data; }
  public class UpdateLobbyOptions { public Dictionary<string,DataObject> Data; public string HostId; }
  public class QuickJoinLobbyOptions { public List<QueryFilter> Filter; }
  public class LobbyServiceException : Exception { }
  public interface ILobbyService { Task<Lobby> CreateOrJoinLobbyAsync(string id, string name, int max, CreateLobbyOptions o=null); Task<Lobby> CreateLobbyAsync(string name, int max, CreateLobbyOptions o=null); Task<Lobby> QuickJoinLobbyAsync(QuickJoinLobbyOptions o=null); Task<Lobby> GetLobbyAsync(string id); Task<Lobby> UpdateLobbyAsync(string id, UpdateLobbyOptions o); Task RemovePlayerAsync(string l, string p); Task DeleteLobbyAsync(string l); Task SendHeartbeatPingAsync(string l); }
  public static class LobbyService { public static ILobbyService Instance; }
}
namespace Unity.Services.Relay.Models { public class Allocation { public Guid AllocationId; } public class JoinAllocation { } }
namespace Unity.Services.Relay { using Models; public interface IRelayService { Task<Allocation> CreateAllocationAsync(int n, string region=null); Task<string> GetJoinCodeAsync(Guid id); Task<JoinAllocation> JoinAllocationAsync(string c); } public static class RelayService { public static IRelayService Instance; } }
namespace WebXR { public enum WebXRState { VR, AR, NORMAL } public enum WebXRControllerHand { NONE, LEFT, RIGHT }
  public class WebXRControllerData { public int frame; public bool enabled; public int hand; public Vector3 position, gripPosition; public Quaternion rotation, gripRotation; public float trigger, squeeze, thumbstickX, thumbstickY, buttonA, buttonB; }
  public class WebXRManager { public static WebXRManager Instance; public WebXRState XRState; public bool isSupportedVR; public static event Action<WebXRControllerData> OnControllerUpdate; public void HapticPulse(WebXRControllerHand h, float i, float d){} public void ToggleVR(){} static void X(){ OnControllerUpdate?.Invoke(null);} } }

namespace UnityEngine { public class Awaitable { public static Awaitable WaitForSecondsAsync(float s, System.Threading.CancellationToken t=default(System.Threading.CancellationToken))=>null; public static Awaitable NextFrameAsync(System.Threading.CancellationToken t=default(System.Threading.CancellationToken))=>null; public Awaiter GetAwaiter()=>null; public class Awaiter : System.Runtime.CompilerServices.INotifyCompletion { public bool IsCompleted=>true; public void GetResult(){} public void OnCompleted(Action a){} } } }
