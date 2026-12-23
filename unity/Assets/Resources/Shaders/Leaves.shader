// Leaves: flat cards cut out by their picture and lit as part of a round crown, with some light coming through.
Shader "Darace/Leaves"
{
    Properties { _MainTex ("Surface", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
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
                float4 c = tex2D(_MainTex, i.uv); clip(c.a - 0.45); float metres = length(i.away); Window(i, metres);
                float3 n = normalize(i.normal), view = -i.away / metres; float shade = Shade(i, metres); c.rgb *= i.color.rgb;
                float through = pow(saturate(-dot(view, _DaraceSunDir.xyz) * 0.6 + 0.4), 2); // the sun behind a leaf makes it glow
                return float4(Finish(Light(c.rgb, 0.8, n, view, shade, 0.4, metres) + c.rgb * float3(1, 1.05, 0.35) * _DaraceSun.rgb * (through * 0.55 * (0.35 + 0.65 * shade)), metres), 1);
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
            sampler2D _MainTex; struct Cast { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; };
            Cast ShadowVert(appdata_base v) { Cast o; o.uv = v.texcoord.xy; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 ShadowFrag(Cast i) : SV_Target { clip(tex2D(_MainTex, i.uv).a - 0.45); SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
