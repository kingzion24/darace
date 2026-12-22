// Walls, roofs, bark: a photo of the surface, and a second picture with its direction (red, green) and roughness (blue).
Shader "Darace/Town"
{
    Properties { _MainTex ("Surface", 2D) = "white" {} [NoScaleOffset] _Detail ("Direction and roughness", 2D) = "bump" {} }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite On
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
                float metres = length(i.away); float3 view = -i.away / metres, n = normalize(i.normal); if (dot(n, view) < 0) n = -n;
                float3 d = tex2D(_Detail, i.uv).rgb; n = Bend(n, d.xy * 2 - 1, i.away, i.uv);
                return float4(Finish(Light(tex2D(_MainTex, i.uv).rgb * i.color.rgb, d.b, n, view, Shade(i, metres), 0), metres), 1);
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
