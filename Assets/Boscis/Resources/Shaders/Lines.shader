// The white lines of the world, for somebody who only hears (Visual/Sonar.cs). Each edge is a thin strip that always faces you.
Shader "Boscis/Lines"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend One One
        HLSLINCLUDE
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _SonarAt[8];     // where, how far the ring is by now
            float4 _SonarHow[8];    // how bright, how long what it passed stays, 1 = somebody else made it
            float _SonarOn;
            struct Attributes { float4 positionOS : POSITION; float3 other : NORMAL; float2 side : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 a = TransformObjectToWorld(v.positionOS.xyz), b = TransformObjectToWorld(v.other), eye = GetCameraPositionWS();
                float3 to = eye - a;
                float far = length(to);
                // As wide as a thin pencil line, however far away it is.
                float3 way = cross(b - a, to);
                a += way / max(1e-5, length(way)) * v.side.x * (0.0016 * far + 0.002) + to / max(far, 1e-4) * 0.012;
                o.at = a;
                o.positionCS = TransformWorldToHClip(a);
                return o;
            }
            half Passed(float3 p, half others)
            {
                half sum = 0;
                for (int k = 0; k < 8; k++)
                {
                    float d = _SonarAt[k].w - distance(p, _SonarAt[k].xyz);
                    half here = d < 0.0 ? smoothstep(-0.25, 0.0, d) : saturate(1.0 - d / max(0.1, _SonarHow[k].y));
                    sum += here * here * _SonarHow[k].x * (others > 0.5 ? _SonarHow[k].z : 1.0);
                }
                return min(sum, 1.0);
            }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { half k = Passed(i.at, 0) * _SonarOn; return half4(k, k, k, 0); }
            ENDHLSL
        }
        Pass
        {
            // What stands round somebody who makes a noise, you see through walls too, only fainter.
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest Greater
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { half k = Passed(i.at, 1) * _SonarOn * 0.34; return half4(k, k, k, 0); }
            ENDHLSL
        }
    }
}
