// What happens to the finished picture, as in a camera: bright things glow (bloom), light from round the sun falls in shafts between trees and houses, and the corners are a little darker. Game/Lens.cs runs the passes in order.
// The last part of the picture's colour is 1 where nothing shines and less where it does, see Finish in Darace.cginc. So a white wall does not glow, but a lamp does, without a costlier kind of picture.
Shader "Hidden/Darace/Lens"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom, _Shafts; float4 _MainTex_TexelSize, _SunAt; // where the sun is on the screen (it may be outside), how long the shafts are, how strong
    float4 _Mixed; // glow, shafts, how dark the corners are, 1 if the picture is upside down
    struct Frame { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    Frame LensVert(float4 vertex : POSITION, float2 uv : TEXCOORD0) { Frame o; o.pos = UnityObjectToClipPos(vertex); o.uv = uv; return o; }
    float3 Bright(float2 uv) { float4 c = tex2D(_MainTex, uv); return c.rgb * (1 - c.a); }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {   // 0: only what shines, at a quarter of the size
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex LensVert
            #pragma fragment Take
            float4 Take(Frame i) : SV_Target { float2 d = _MainTex_TexelSize.xy; return float4((Bright(i.uv + d * float2(-1, -1)) + Bright(i.uv + d * float2(1, -1)) + Bright(i.uv + d * float2(-1, 1)) + Bright(i.uv + d)) * 0.25, 1); }
            ENDCG
        }
        Pass
        {   // 1: half the size again
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex LensVert
            #pragma fragment Down
            float4 Down(Frame i) : SV_Target { float2 d = _MainTex_TexelSize.xy; float3 c = tex2D(_MainTex, i.uv).rgb * 4; c += tex2D(_MainTex, i.uv - d).rgb + tex2D(_MainTex, i.uv + d).rgb + tex2D(_MainTex, i.uv + float2(d.x, -d.y)).rgb + tex2D(_MainTex, i.uv + float2(-d.x, d.y)).rgb; return float4(c / 8, 1); }
            ENDCG
        }
        Pass
        {   // 2: twice the size, soft, added to what is there
            Blend One One
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex LensVert
            #pragma fragment Up
            float4 Up(Frame i) : SV_Target
            {
                float2 d = _MainTex_TexelSize.xy * 0.5; float3 c = tex2D(_MainTex, i.uv + float2(-2 * d.x, 0)).rgb + tex2D(_MainTex, i.uv + float2(2 * d.x, 0)).rgb + tex2D(_MainTex, i.uv + float2(0, 2 * d.y)).rgb + tex2D(_MainTex, i.uv + float2(0, -2 * d.y)).rgb;
                c += (tex2D(_MainTex, i.uv + d).rgb + tex2D(_MainTex, i.uv - d).rgb + tex2D(_MainTex, i.uv + float2(d.x, -d.y)).rgb + tex2D(_MainTex, i.uv + float2(-d.x, d.y)).rgb) * 2; return float4(c / 12, 1);
            }
            ENDCG
        }
        Pass
        {   // 3: smeared away from the sun. Run twice, the second time with small steps, it is as smooth as 64 looks
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex LensVert
            #pragma fragment Smear
            float4 Smear(Frame i) : SV_Target
            {
                float2 d = (_SunAt.xy - i.uv) * _SunAt.z / 8, uv = i.uv; float3 c = 0; float k = 1, all = 0; for (int n = 0; n < 8; n++) { float2 in2 = step(0, uv) * step(uv, 1); c += tex2D(_MainTex, uv).rgb * (k * in2.x * in2.y); all += k; uv += d; k *= 0.93; }
                return float4(c / all, 1);
            }
            ENDCG
        }
        Pass
        {   // 4: all together
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex LensVert
            #pragma fragment Join
            float4 Join(Frame i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb; float2 low = i.uv, q = i.uv - 0.5; if (_Mixed.w > 0) low.y = 1 - low.y;
                float3 extra = tex2D(_Bloom, low).rgb * _Mixed.x + tex2D(_Shafts, low).rgb * _Mixed.y; c = c + extra * (1 - c * 0.85); // light on top of light never burns out all at once
                c *= 1 - _Mixed.z * smoothstep(0.12, 0.5, dot(q, q)); c += (frac(52.9829 * frac(dot(floor(i.pos.xy), float2(0.06711, 0.005837)))) - 0.5) * sqrt(c + 0.0002) / 90; return float4(c, 1); // a grain too fine to see keeps the sky free of stripes
            }
            ENDCG
        }
    }
}
