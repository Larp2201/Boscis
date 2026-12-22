// Everything solid in Boscis. Soft wrapped light, shading painted into the models' vertex colours, a sky-coloured
// rim so characters stand out, optional shadows, up to 4 extra lights. Made to be cheap on Quest 2.
Shader "Boscis/Surface"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1,1,1,1)
        _Smoothness ("Shine", Range(0,1)) = 0.15
        _Rim ("Rim light", Range(0,1)) = 0.35
        _Water ("Water ripples", Range(0,1)) = 0
        _Emission ("Glow", Range(0,2)) = 0
        _Baked ("Light is painted into the mesh", Range(0,1)) = 0
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Smoothness;
            half _Rim;
            half _Water;
            half _Emission;
            half _Baked;
        CBUFFER_END
        // Set for the whole game by Torches.cs: up to four head torches, and one ball of darkness (Umbra).
        float4 _BoscisTorchPos[4];      // where, reach
        float4 _BoscisTorchDir[4];      // which way, cosine of the edge of the beam
        half4 _BoscisTorchColor[4];
        float _BoscisTorches;
        float4 _BoscisGloom;            // where, how big

        half3 TorchLight(float3 p, half3 n)
        {
            half3 sum = 0;
            int count = (int)_BoscisTorches;
            for (int k = 0; k < 4; k++)
            {
                if (k >= count) break;
                float3 d = _BoscisTorchPos[k].xyz - p;
                float dist = max(length(d), 0.001);
                half3 l = d / dist;
                half beam = smoothstep(_BoscisTorchDir[k].w, _BoscisTorchDir[k].w + 0.16, dot(-l, _BoscisTorchDir[k].xyz));
                half far = saturate(1.0 - dist / _BoscisTorchPos[k].w);
                sum += _BoscisTorchColor[k].rgb * (beam * far * far * (saturate(dot(n, l)) * 0.85 + 0.15));
            }
            return sum;
        }

        half Gloom(float3 p)
        {
            if (_BoscisGloom.w <= 0.0) return 1.0;
            half k = smoothstep(_BoscisGloom.w * 0.35, _BoscisGloom.w, distance(p, _BoscisGloom.xyz));
            return 0.06 + 0.94 * k;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = half4(FastSRGBToLinear(v.color.rgb), v.color.a);
                o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 Lit(Light light, half3 n, half3 v, half3 albedo, half gloss)
            {
                half ndl = dot(n, light.direction);
                half wrap = saturate(ndl * 0.72 + 0.28);          // light creeps a little past the edge: softer, more cartoony
                half3 h = SafeNormalize(light.direction + v);
                half power = exp2(2.0 + _Smoothness * 6.5);
                half spec = pow(saturate(dot(n, h)), power) * gloss * step(0.0, ndl);
                half atten = light.distanceAttenuation * light.shadowAttenuation;
                return (albedo * wrap * wrap * 1.25 + spec) * light.color * atten;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.normalWS);
                if (_Water > 0.0)
                {
                    float2 p = i.positionWS.xz;
                    float t = _Time.y;
                    n.x += (sin(p.x * 2.3 + t * 1.3) + sin(p.y * 3.1 - t * 1.7) * 0.7) * 0.10 * _Water;
                    n.z += (sin(p.y * 2.7 + t * 1.1) + sin((p.x + p.y) * 1.9 + t * 1.5) * 0.7) * 0.10 * _Water;
                    n = normalize(n);
                }
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half3 albedo = paint * i.color.rgb;
                half3 torch = TorchLight(i.positionWS, n);
                half gloom = Gloom(i.positionWS);
                if (_Baked > 0.0) return half4(MixFog((albedo + paint * torch * 0.75) * gloom, i.fogFactor), 1);
                half gloss = _Smoothness * _Smoothness * 0.7;

                half3 ambient = SampleSH(n);
                half3 col = albedo * ambient;

                #if defined(_MAIN_LIGHT_SHADOWS)
                    Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1, 1, 1, 1));
                #else
                    Light sun = GetMainLight();
                #endif
                col += Lit(sun, n, v, albedo, gloss);

                #if defined(_ADDITIONAL_LIGHTS)
                    uint count = GetAdditionalLightsCount();
                    for (uint k = 0u; k < count; k++)
                        col += Lit(GetAdditionalLight(k, i.positionWS), n, v, albedo, gloss);
                #endif

                col += albedo * torch;
                half edge = 1.0 - saturate(dot(n, v));
                half fres = edge * edge * edge;
                col += SampleSH(half3(0, 1, 0)) * fres * (_Rim * (0.25 + albedo) + _Smoothness * _Smoothness * 0.5);
                col *= gloom;
                col += albedo * _Emission;

                half alpha = saturate(_BaseColor.a + fres * _Smoothness * (1.0 - _BaseColor.a)) * i.color.a;
                col = MixFog(col, i.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };

            V shadowVert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection));
                #if UNITY_REVERSED_Z
                    c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = c;
                return o;
            }
            half4 shadowFrag(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex depthVert
            #pragma fragment depthFrag
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V depthVert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }
            half4 depthFrag(V i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
    }
}
