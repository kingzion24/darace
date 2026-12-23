// Flat layers on the ground, drawn one over the other in queue order. Two sizes of the same picture are mixed so that it never looks tiled.
Shader "Darace/Layer"
{
    Properties { _MainTex ("Surface", 2D) = "white" {} [NoScaleOffset] _Detail ("Direction and roughness", 2D) = "bump" {} _Tint ("Tint", Color) = (1,1,1,1) _Mix ("Mix in the larger copy", Float) = 0.45 }
    SubShader
    {
        Tags { "Queue" = "Geometry-10" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Darace.cginc"
            float _Mix;
            float4 Frag(Pixel i) : SV_Target
            {
                float metres = length(i.away); float3 view = -i.away / metres, d = tex2D(_Detail, i.uv).rgb, n = Bend(float3(0, 0, -1), d.xy * 2 - 1, i.away, i.uv);
                float4 c = tex2D(_MainTex, i.uv); c.rgb = lerp(c.rgb, tex2D(_MainTex, i.uv.yx * 0.23 + 0.37).rgb, _Mix); c *= i.color; c.rgb *= _Tint.rgb;
                return float4(Finish(Light(c.rgb, d.b, n, view, Shade(i, metres), 0, metres), metres), c.a);
            }
            ENDCG
        }
    }
}
