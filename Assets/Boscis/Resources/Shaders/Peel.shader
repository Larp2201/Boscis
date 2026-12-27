// For the lab's camera: turns its picture into what a video wants. Pass 0: as you see it, top row first. Pass 1: one byte per dot, brightness above, colour below (NV12).
Shader "Boscis/Peel"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Size; // width and height of the picture
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(appdata_img v) { V o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float3 Seen(float2 uv)
            {
                float3 c = saturate(tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = c <= 0.0031308 ? c * 12.92 : 1.055 * pow(max(c, 1e-5), 1.0 / 2.4) - 0.055;
                #endif
                return c;
            }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(V i) : SV_Target { return float4(Seen(float2(i.uv.x, 1.0 - i.uv.y)), 1); }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(V i) : SV_Target
            {
                float2 dot2 = floor(i.uv * float2(_Size.x, _Size.y * 1.5));
                if (dot2.y < _Size.y)
                {
                    float3 c = Seen(float2(i.uv.x, 1.0 - (dot2.y + 0.5) / _Size.y));
                    return (16.0 + 219.0 * dot(c, float3(0.2126, 0.7152, 0.0722))) / 255.0;
                }
                float left = floor(dot2.x * 0.5) * 2.0 + 1.0, row = (dot2.y - _Size.y) * 2.0 + 1.0;
                float3 c = Seen(float2(left / _Size.x, 1.0 - row / _Size.y));
                float y = dot(c, float3(0.2126, 0.7152, 0.0722));
                float v = fmod(dot2.x, 2.0) < 0.5 ? (c.b - y) / 1.8556 : (c.r - y) / 1.5748;
                return (128.0 + 224.0 * v) / 255.0;
            }
            ENDCG
        }
    }
}
