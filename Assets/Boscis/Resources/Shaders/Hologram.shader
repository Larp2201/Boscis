// Light in the air: the menus, their buttons, the beam that projects them, the models that turn beside them (UI/Holo.cs).
// Everything is worked out per pixel from where it is on the panel, without textures: cheap, and sharp from any distance.
Shader "Boscis/Hologram"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Picture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Power ("How far it's switched on", Range(0,2)) = 1
        _Glitch ("Slices out of place", Range(0,1)) = 0
        _Kind ("0 panel, 1 button, 2 beam, 3 model, 4 picture, 5 backdrop", Float) = 0
        [HideInInspector] _Cull ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        ZWrite [_ZWrite]
        Cull [_Cull]

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Power;
                float _Glitch;
                float _Kind;
                float _Cull;
                float _ZWrite;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;      // metres from the middle (beam: across, along; picture: 0 to 1)
                float3 size : TEXCOORD1;    // half as wide, half as high, how much of the corners is cut off
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 size : TEXCOORD1;
                float3 eye : TEXCOORD2;     // panel: from here to your eye, in its own space. Model: in the world
                float4 normal : TEXCOORD3;  // model: its normal, and how high
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.color = half4(FastSRGBToLinear(v.color.rgb), v.color.a);
                o.uv = v.uv;
                o.size = v.size;
                bool model = _Kind > 2.5 && _Kind < 3.5;
                o.eye = model ? GetCameraPositionWS() - world : TransformWorldToObject(GetCameraPositionWS()) - v.positionOS.xyz;
                o.normal = float4(TransformObjectToWorldNormal(v.normalOS), world.y);
                return o;
            }

            float Hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

            /// Thin lines, `many` to a metre, that melt together instead of shimmering when they're too far away to see.
            half Lines(float at, float speed)
            {
                float blur = fwidth(at);
                return 0.5 + 0.5 * sin((at + _Time.y * speed) * 6.2832) * saturate(1.4 - blur * 2.6);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 violet = half3(0.38, 0.38, 0.38); // black and white: only the light turns darker, no colour
                float power = _Power * (0.985 + 0.015 * sin(_Time.y * 47.0));

                if (_Kind > 1.5 && _Kind < 2.5)
                {
                    // The beam: bright where it comes from, gone where it arrives. Dust drifts through it.
                    half fade = saturate(1.0 - i.uv.y);
                    half dust = 0.72 + 0.28 * sin(i.uv.x * 23.0 + _Time.y * 1.3) * sin(i.uv.x * 9.0 - _Time.y * 0.7);
                    half3 light = i.color.rgb * _BaseColor.rgb * (fade * fade * 0.42 + 0.035) * dust * saturate((1.0 - abs(i.uv.x)) * 6.0);
                    return half4(light * power, 0);
                }
                if (_Kind > 2.5 && _Kind < 3.5)
                {
                    // A model made of light: you see its edges best.
                    half3 n = normalize(i.normal.xyz), e = normalize(i.eye);
                    half face = saturate(dot(n, e)), rim = (1.0 - face) * (1.0 - face);
                    half scan = Lines(i.normal.w * 190.0, 1.6);
                    half3 paint = _BaseColor.rgb * i.color.rgb;
                    half3 light = paint * (0.35 + 0.55 * face + 0.25 * saturate(n.y)) * (0.72 + 0.28 * scan) + lerp(half3(0.72, 0.72, 0.72), violet, saturate(n.x * 0.5 + 0.5) * 0.6) * (rim * 1.25 + 0.05);
                    half band = exp2(-90.0 * abs(frac(i.normal.w * 0.9 - _Time.y * 0.28) - 0.5));
                    light += half3(0.8, 0.8, 0.8) * band * 0.5;
                    half a = 0.86 * saturate(_Power);
                    return half4(light * power, a);
                }
                if (_Kind > 5.5)
                {
                    // An icon: its own shape, nothing else.
                    half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                    return half4(c.rgb * c.a, c.a) * saturate(_Power);
                }
                if (_Kind > 4.5)
                {
                    // The place you picked, big and dim behind the menu: it breathes, and it seems further away than the wall.
                    float zoom = 0.86 + 0.05 * sin(_Time.y * 0.13);
                    float2 at = (i.uv - 0.5) * zoom + 0.5 + float2(sin(_Time.y * 0.09) * 0.03, 0) - i.eye.xy * float2(0.010, 0.014);
                    half3 pic = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, at).rgb * _BaseColor.rgb;
                    float2 v = abs(i.uv * 2.0 - 1.0);
                    half dim = saturate(1.05 - v.x * v.x * 0.75) * saturate(1.1 - v.y * v.y * v.y);
                    float band = floor(i.uv.y * 60.0);
                    pic *= 0.9 + 0.1 * Lines(i.uv.y * 90.0, 0.3) + step(0.985, Hash(band + floor(_Time.y * 7.0))) * 0.25;
                    half grey = dot(pic, half3(0.3, 0.6, 0.1));
                    pic = lerp(pic, grey * half3(0.85, 0.85, 0.85), 0.4) * dim * 0.5;
                    return half4(pic, 1) * saturate(_Power);
                }
                if (_Kind > 3.5)
                {
                    half3 pic = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * _BaseColor.rgb;
                    half scan = Lines(i.uv.y * 70.0, 0.4);
                    float2 b = min(i.uv, 1.0 - i.uv);
                    half edge = saturate(1.0 - min(b.x * 1.6, b.y) * 26.0);
                    pic = pic * (0.86 + 0.14 * scan) + half3(0.42, 0.42, 0.42) * (edge * edge * 0.8 + 0.02);
                    return half4(pic, 1) * saturate(_Power);
                }

                // A plate of light with its corners cut off.
                float2 p = i.uv;
                float slice = floor(p.y * 24.0);
                p.x += (Hash(slice + floor(_Time.y * 24.0) * 7.0) - 0.5) * _Glitch * 0.4 * step(0.45, Hash(slice * 3.1 + floor(_Time.y * 12.0)));
                float2 q = abs(p) - i.size.xy;
                float d = max(max(q.x, q.y), (q.x + q.y + i.size.z) * 0.7071);
                float soft = fwidth(d) + 1e-5;
                half inside = saturate(0.5 - d / soft);
                bool button = _Kind > 0.5;
                float wide = button ? 0.0055 : 0.0075;
                half edge = saturate(1.0 - (abs(d + wide) - wide) / soft);
                half3 tint = i.color.rgb * _BaseColor.rgb;
                float3 e = normalize(i.eye);
                half3 foil = lerp(tint, violet, saturate(abs(e.x) * 1.1 - 0.12) * (button ? 0.35 : 0.65)); // how bright depends on where you stand
                half heat = i.color.a;
                half scan = Lines(p.y * 88.0, 0.5);
                half3 light;
                half cover;
                if (button)
                {
                    half glow = exp2(-abs(d) * 95.0);
                    half shine = saturate(0.5 + 0.5 * p.y / i.size.y);
                    light = foil * (inside * (0.05 + heat * 0.42 * (0.55 + 0.45 * shine) + scan * 0.04) + edge * (0.45 + heat * 1.1) + glow * (0.10 + heat * 0.5));
                    light += half3(1, 1, 1) * inside * saturate(heat - 1.0) * 0.8;
                    cover = inside * 0.80;
                }
                else
                {
                    // Behind the glass, a grid of dots that seems to float further back.
                    float2 deep = p - i.eye.xy * (0.22 / max(0.05, abs(i.eye.z)));
                    float2 c = abs(frac(deep / 0.17) - 0.5) * 0.17;
                    float dotSoft = fwidth(deep.x) + fwidth(deep.y) + 1e-5;
                    half dots = saturate(1.0 - (length(c) - 0.006) / dotSoft) * saturate(0.03 / dotSoft);
                    float up = p.y / i.size.y;
                    half sweep = exp2(-26.0 * abs(up - (1.5 - 3.0 * frac(_Time.y * 0.16))));
                    half glow = exp2(-abs(d) * 26.0);
                    half low = saturate(0.5 - up * 0.5);
                    // Thicker bits of frame in the corners.
                    float2 k = i.size.xy - abs(p);
                    half corner = step(k.x + k.y, i.size.z + 0.34) * saturate(1.0 - (abs(d + 0.022) - 0.008) / soft);
                    light = foil * (inside * (0.03 + 0.035 * scan + dots * 0.30 + sweep * 0.10 + low * low * low * 0.10) + edge * 0.95 + corner * 0.9 + glow * 0.20);
                    cover = inside * 0.80;
                }
                light += half3(0.009, 0.009, 0.009) * inside;
                clip(max(max(light.r, light.g), max(light.b, cover)) - 0.012);
                return half4(light * power, cover * saturate(_Power * 1.2));
            }
            ENDHLSL
        }
    }
}
