// The picture in a rifle scope (Player/Scope.cs). It isn't painted on the glass: every pixel works out which way you look through it and shows
// what's that way, only closer. So it stands still when your head moves, goes dark when your eye isn't behind it, and the cross is
// always exactly on what the bullet will hit.
Shader "Boscis/Scope"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("What the scope sees", 2D) = "black" {}
        _On ("Switched on", Range(0,1)) = 0
        _Wide ("Tangent of half the picture, times how much it magnifies", Float) = 0.4
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _On;
                float _Wide;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 look : TEXCOORD0; float2 uv : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.look = v.positionOS.xyz - TransformWorldToObject(GetCameraPositionWS()); // from your eye through this spot, seen from the scope
                o.uv = v.uv;
                return o;
            }

            half Line(float at, float thick) { float soft = fwidth(at); return saturate((thick - abs(at)) / max(soft, 1e-5) + 0.5); }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 t = i.look.xy / max(i.look.z, 1e-3);
                float2 q = t / _Wide;
                half rim = length(i.uv);
                half3 glass = half3(0.012, 0.018, 0.03) + half3(0.03, 0.06, 0.11) * saturate(1.0 - length(i.uv - float2(-0.35, 0.4)) * 1.3);
                half eye = saturate((1.0 - length(q)) * 9.0) * saturate((0.985 - rim) * 14.0) * step(0.0, i.look.z);
                half3 pic = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(q * 0.5 + 0.5)).rgb;

                float2 a = abs(t);
                half thin = max(Line(t.x, 0.0009) * step(0.012, a.y), Line(t.y, 0.0009) * step(0.012, a.x));
                half post = max(Line(t.x, 0.0036) * step(0.085, a.y), Line(t.y, 0.0036) * step(0.085, a.x));
                // Little steps down and to the sides, to count with.
                half2 mil = abs(frac(a / 0.022 + 0.5) - 0.5) * 0.022;
                half steps = max(Line(mil.x, 0.0009) * step(a.y, 0.0055) * step(0.014, a.x), Line(mil.y, 0.0009) * step(a.x, 0.0055) * step(0.014, a.y)) * step(max(a.x, a.y), 0.085);
                pic *= 1.0 - saturate(max(max(thin, post), steps)) * 0.94;
                half spot = saturate((0.0034 - length(t)) / max(fwidth(t.x), 1e-5) + 0.5);
                pic = lerp(pic, half3(1.0, 0.07, 0.04), spot);

                return half4(lerp(glass, pic, eye * _On), 1);
            }
            ENDHLSL
        }
    }
}
