// Just enough of Unity's shader library to compile our shaders without Unity (tools/shadercheck/check.py). The numbers don't matter, only the types.
#define half float
#define half2 float2
#define half3 float3
#define half4 float4
#define half3x3 float3x3
#define fixed4 float4
#define real float
#define CBUFFER_START(n) cbuffer n {
#define CBUFFER_END };
#define TEXTURE2D(n) Texture2D n
#define TEXTURE2D_FLOAT(n) Texture2D n
#define TEXTURE2D_X(n) Texture2D n
#define TEXTURECUBE(n) TextureCube n
#define SAMPLER(n) SamplerState n
#define SAMPLE_TEXTURE2D(t,s,u) t.Sample(s,u)
#define SAMPLE_TEXTURE2D_X(t,s,u) t.Sample(s,u)
#define SAMPLE_TEXTURE2D_LOD(t,s,u,l) t.SampleLevel(s,u,l)
#define SAMPLE_TEXTURE2D_BIAS(t,s,u,l) t.SampleBias(s,u,l)
#define SAMPLE_TEXTURECUBE_LOD(t,s,u,l) t.SampleLevel(s,u,l)
#define TRANSFORM_TEX(u,n) ((u.xy) * n##_ST.xy + n##_ST.zw)
#define UNITY_VERTEX_INPUT_INSTANCE_ID uint instanceID : SV_InstanceID;
#define UNITY_VERTEX_OUTPUT_STEREO uint eyeIndex : EYEINDEX;
#define UNITY_SETUP_INSTANCE_ID(v)
#define UNITY_TRANSFER_INSTANCE_ID(a,b)
#define UNITY_INITIALIZE_OUTPUT(t,o) o = (t)0
#define UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o) o.eyeIndex = 0
#define UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i)
#define UNITY_INSTANCING_BUFFER_START(n) cbuffer n##_i {
#define UNITY_INSTANCING_BUFFER_END(n) };
#define UNITY_DEFINE_INSTANCED_PROP(t,n) t n;
#define UNITY_ACCESS_INSTANCED_PROP(b,n) n
#define UNITY_NEAR_CLIP_VALUE 1.0
#define UNITY_REVERSED_Z 1
#define UNITY_BRANCH
#define UNITY_LOOP
#define UNITY_UNROLL
#define SV_Target SV_Target0
#define PI 3.14159265
float4 _Time, _ScreenParams, _ProjectionParams, _ZBufferParams, _MainLightPosition, _MainLightColor, _LightDirection4, _CameraDepthTexture_TexelSize, _ScaledScreenParams;
float3 _WorldSpaceCameraPos;
float4 unity_LightData, unity_FogColor, unity_FogParams;
float4x4 unity_ObjectToWorld, unity_WorldToObject, unity_MatrixVP;
#define UNITY_MATRIX_M unity_ObjectToWorld
#define UNITY_MATRIX_VP unity_MatrixVP
#define UNITY_MATRIX_V unity_MatrixVP
#define GetObjectToWorldMatrix() unity_ObjectToWorld
float3 GetCameraPositionWS() { return _WorldSpaceCameraPos; }
float3 TransformObjectToWorld(float3 p) { return mul(unity_ObjectToWorld, float4(p, 1)).xyz; }
float3 TransformWorldToObject(float3 p) { return mul(unity_WorldToObject, float4(p, 1)).xyz; }
float4 TransformWorldToHClip(float3 p) { return mul(unity_MatrixVP, float4(p, 1)); }
float4 TransformObjectToHClip(float3 p) { return TransformWorldToHClip(TransformObjectToWorld(p)); }
float3 TransformObjectToWorldNormal(float3 n) { return normalize(mul((float3x3)unity_ObjectToWorld, n)); }
float3 TransformObjectToWorldDir(float3 n) { return normalize(mul((float3x3)unity_ObjectToWorld, n)); }
float3 TransformWorldToView(float3 p) { return p; }
float3 GetWorldSpaceViewDir(float3 p) { return _WorldSpaceCameraPos - p; }
float3 GetWorldSpaceNormalizeViewDir(float3 p) { return normalize(_WorldSpaceCameraPos - p); }
float3 SafeNormalize(float3 v) { return v / sqrt(max(dot(v, v), 1e-9)); }
float3 SampleSH(float3 n) { return n * 0.1 + 0.3; }
float ComputeFogFactor(float z) { return z * unity_FogParams.x; }
float ComputeFogIntensity(float f) { return f; }
float3 MixFog(float3 c, float f) { return lerp(unity_FogColor.rgb, c, f); }
float3 MixFogColor(float3 c, float3 g, float f) { return lerp(g, c, f); }
float3 UnpackNormal(float4 p) { return p.xyz * 2 - 1; }
float3 UnpackNormalScale(float4 p, float s) { return p.xyz * 2 - 1; }
float4 ComputeScreenPos(float4 p) { return p; }
float LinearEyeDepth(float d, float4 z) { return 1 / (z.z * d + z.w); }
float3 ApplyShadowBias(float3 p, float3 n, float3 l) { return p; }
float InterleavedGradientNoise(float2 p, int f) { return frac(p.x); }
float2 GetNormalizedScreenSpaceUV(float4 p) { return p.xy; }
struct Light { float3 direction; float3 color; float distanceAttenuation; float shadowAttenuation; uint layerMask; };
Light GetMainLight() { Light l; l.direction = _MainLightPosition.xyz; l.color = _MainLightColor.rgb; l.distanceAttenuation = 1; l.shadowAttenuation = 1; l.layerMask = 0; return l; }
Light GetMainLight(float4 s) { return GetMainLight(); }
Light GetAdditionalLight(uint i, float3 p) { Light l = GetMainLight(); l.distanceAttenuation = p.x + i; return l; }
uint GetAdditionalLightsCount() { return 2u; }
float4 TransformWorldToShadowCoord(float3 p) { return float4(p, 1); }
#define SAMPLE_TEXTURE2D_GRAD(t,s,u,x,y) t.SampleGrad(s,u,x,y)
#define UNITY_MATRIX_P unity_MatrixVP
#define UNITY_MATRIX_I_V unity_WorldToObject
float3 FastSRGBToLinear(float3 c) { return c * c; }
float3 FastLinearToSRGB(float3 c) { return sqrt(c); }
float3 SampleSceneColor(float2 uv) { return uv.xyx; }
Light GetMainLight(float4 s, float3 p, float4 m) { return GetMainLight(); }
