// Vehicles, people, small things: plain colours. The last part of a colour says how rough it is, so glass and paint shine and cloth does not.
Shader "Darace/Paint"
{
    Properties { _MainTex ("Surface", 2D) = "white" {} }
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
                float metres = length(i.away); float3 view = -i.away / metres, n = normalize(i.normal); if (dot(n, view) < 0) n = -n; Window(i, metres);
                return float4(Finish(Light(i.color.rgb, max(i.color.a, 0.06), n, view, Shade(i, metres), 0, metres), metres), 1);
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
