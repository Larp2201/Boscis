// Just enough of the Unity packages' public API for tools/typecheck.sh to type-check the game without Unity.
// Never compiled into the game (tools/ is outside Assets/).
using System; using System.Collections.Generic; using System.Threading.Tasks; using Unity.Collections; using UnityEngine;
namespace Unity.AI.Navigation {
  public enum CollectObjects { All, Volume, Children }
  public class NavMeshSurface : MonoBehaviour { public CollectObjects collectObjects; public UnityEngine.AI.NavMeshCollectGeometry useGeometry; public LayerMask layerMask; public void BuildNavMesh(){} public bool overrideVoxelSize; public float voxelSize; public bool overrideTileSize; public int tileSize; public int agentTypeID; }
  public class NavMeshModifier : MonoBehaviour { public bool overrideArea; public int area; public bool ignoreFromBuild; }
  public class NavMeshLink : MonoBehaviour { public Vector3 startPoint, endPoint; public float width; public bool bidirectional; public int area; public void UpdateLink(){} }
}
namespace Unity.WebRTC {
  public enum RTCIceCredentialType { Password, OAuth } public enum RTCSdpType { Offer, Pranswer, Answer, Rollback }
  public enum RTCPeerConnectionState { New, Connecting, Connected, Disconnected, Failed, Closed } public enum RTCDataChannelState { Connecting, Open, Closing, Closed }
  public struct RTCIceServer { public string credential, username; public RTCIceCredentialType credentialType; public string[] urls; }
  public struct RTCConfiguration { public RTCIceServer[] iceServers; }
  public struct RTCSessionDescription { public RTCSdpType type; public string sdp; }
  public struct RTCError { public string message; }
  public class AsyncOperationBase { public RTCError Error {get;} public bool IsError {get;} public bool IsDone {get;} }
  public class RTCSessionDescriptionAsyncOperation : AsyncOperationBase { public RTCSessionDescription Desc {get;} } public class RTCSetSessionDescriptionAsyncOperation : AsyncOperationBase { }
  public class RTCIceCandidateInit { public string candidate, sdpMid; public int? sdpMLineIndex; }
  public class RTCIceCandidate { public string Candidate => null; public string SdpMid => null; public int? SdpMLineIndex => null; public RTCIceCandidate(RTCIceCandidateInit i=null){} }
  public class RTCDataChannelInit { public bool? ordered, negotiated; public int? maxRetransmits, id; }
  public delegate void DelegateOnOpen(); public delegate void DelegateOnClose(); public delegate void DelegateOnMessage(byte[] b); public delegate void DelegateOnIceCandidate(RTCIceCandidate c); public delegate void DelegateOnConnectionStateChange(RTCPeerConnectionState s);
  public class RTCDataChannel { public DelegateOnOpen OnOpen; public DelegateOnClose OnClose; public DelegateOnMessage OnMessage; public RTCDataChannelState ReadyState {get;} public ulong BufferedAmount {get;} public void Send(byte[] b){} public void Close(){} }
  public class RTCPeerConnection : IDisposable { public RTCPeerConnection(ref RTCConfiguration c){} public DelegateOnIceCandidate OnIceCandidate; public DelegateOnConnectionStateChange OnConnectionStateChange; public RTCDataChannel CreateDataChannel(string l, RTCDataChannelInit o=null)=>null; public bool AddIceCandidate(RTCIceCandidate c)=>true;
    public RTCSessionDescriptionAsyncOperation CreateOffer()=>null; public RTCSessionDescriptionAsyncOperation CreateAnswer()=>null; public RTCSetSessionDescriptionAsyncOperation SetLocalDescription(ref RTCSessionDescription d)=>null; public RTCSetSessionDescriptionAsyncOperation SetRemoteDescription(ref RTCSessionDescription d)=>null; public void Close(){} public void Dispose(){} }
}
namespace WebXR { public enum WebXRState { VR, AR, NORMAL } public enum WebXRControllerHand { NONE, LEFT, RIGHT }
  public class WebXRControllerData { public int frame; public bool enabled; public int hand; public Vector3 position, gripPosition; public Quaternion rotation, gripRotation; public float trigger, squeeze, thumbstick, thumbstickX, thumbstickY, buttonA, buttonB; }
  public class WebXRManager { public static WebXRManager Instance; public WebXRState XRState; public bool isSupportedVR; public static event Action<WebXRControllerData> OnControllerUpdate; public void HapticPulse(WebXRControllerHand h, float i, float d){} public void ToggleVR(){} static void X(){ OnControllerUpdate?.Invoke(null);} } }

namespace UnityEngine { public class Awaitable { public static Awaitable WaitForSecondsAsync(float s, System.Threading.CancellationToken t=default(System.Threading.CancellationToken))=>null; public static Awaitable NextFrameAsync(System.Threading.CancellationToken t=default(System.Threading.CancellationToken))=>null; public Awaiter GetAwaiter()=>null; public class Awaiter : System.Runtime.CompilerServices.INotifyCompletion { public bool IsCompleted=>true; public void GetResult(){} public void OnCompleted(Action a){} } } }

namespace UnityEngine.Rendering.Universal { public enum CameraOverrideOption { Off, On, UsePipelineSettings } public class UniversalAdditionalCameraData : MonoBehaviour { public CameraOverrideOption requiresColorOption { get; set; } public bool renderPostProcessing { get; set; } } public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera c) => null; } public class UniversalRenderPipelineAsset : UnityEngine.Rendering.RenderPipelineAsset { public float renderScale; public bool supportsHDR { get; set; } public override UnityEngine.Rendering.RenderPipeline CreatePipeline()=>null; } }
namespace UnityEngine.Rendering { public class VolumeParameter<T> { public T value { get; set; } public void Override(T x) { } } public class VolumeComponent : ScriptableObject { public bool active; } public class VolumeProfile : ScriptableObject { public T Add<T>(bool overrides = false) where T : VolumeComponent => null; } public class Volume : MonoBehaviour { public bool isGlobal { get; set; } public float priority, weight; public VolumeProfile sharedProfile; public VolumeProfile profile { get; set; } } }
namespace UnityEngine.Rendering.Universal { public enum TonemappingMode { None, Neutral, ACES } public enum BloomDownscaleMode { Half, Quarter }
  public class Bloom : UnityEngine.Rendering.VolumeComponent { public UnityEngine.Rendering.VolumeParameter<float> threshold, intensity, scatter; public UnityEngine.Rendering.VolumeParameter<int> maxIterations; public UnityEngine.Rendering.VolumeParameter<BloomDownscaleMode> downscale; }
  public class ColorAdjustments : UnityEngine.Rendering.VolumeComponent { public UnityEngine.Rendering.VolumeParameter<float> contrast, saturation, postExposure; public UnityEngine.Rendering.VolumeParameter<Color> colorFilter; }
  public class Tonemapping : UnityEngine.Rendering.VolumeComponent { public UnityEngine.Rendering.VolumeParameter<TonemappingMode> mode; } }
