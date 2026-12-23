// The bare earth under everything. It is pushed back a little, so the layers on it always win.
Shader "Darace/Earth"
{
    Properties { _MainTex ("Surface", 2D) = "white" {} [NoScaleOffset] _Detail ("Direction and roughness", 2D) = "bump" {} }
    SubShader
    {
        Tags { "Queue" = "Geometry-20" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite On Offset 1, 1
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Darace.cginc"
            float4 Frag(Pixel i) : SV_Target
            {
                float metres = length(i.away); float3 view = -i.away / metres, d = tex2D(_Detail, i.uv).rgb, n = Bend(float3(0, 0, -1), d.xy * 2 - 1, i.away, i.uv);
                float3 c = lerp(tex2D(_MainTex, i.uv).rgb, tex2D(_MainTex, i.uv.yx * 0.17 + 0.37).rgb, 0.5);
                return float4(Finish(Light(c, d.b, n, view, Shade(i, metres), 0, metres), metres), 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct Cast { V2F_SHADOW_CASTER; };
            Cast ShadowVert(appdata_base v) { Cast o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 ShadowFrag(Cast i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
