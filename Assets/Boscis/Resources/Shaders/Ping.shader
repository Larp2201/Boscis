// Blackout: a monkey made of blue light that shows right through the walls (EchoMark in Fx.cs).
Shader "Boscis/Ping"
{
    Properties { _Color ("Colour", Color) = (0.10, 0.42, 1, 1) }
    SubShader
    {
        Tags { "Queue"="Overlay" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Back
        ZWrite Off
        ZTest Always
        Blend One One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normal : TEXCOORD0; float3 eye : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.eye = GetCameraPositionWS() - world;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half face = saturate(dot(normalize(i.normal), normalize(i.eye)));
                half rim = 1.0 - face;
                half beat = 0.85 + 0.15 * sin(_Time.y * 5.0);
                return half4(_Color.rgb * (0.30 + rim * rim * 1.5) * beat, 0);
            }
            ENDHLSL
        }
    }
}
