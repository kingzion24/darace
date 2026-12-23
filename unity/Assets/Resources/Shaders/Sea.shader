// The sea: dark water with moving ripples that mirrors the sky.
Shader "Darace/Sea"
{
    Properties { _MainTex ("Surface", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Geometry-15" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off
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
                float metres = length(i.away); float2 p = (i.away.xy + _WorldSpaceCameraPos.xy) * 0.7; float t = _Time.y, calm = 1 / (1 + metres * 0.02);
                float2 w = float2(sin(p.x + t * 1.3 + sin(p.y * 0.7 + t)), sin(p.y * 1.2 - t * 1.1 + sin(p.x * 0.6 - t * 0.7))) * 0.05 + float2(sin(p.x * 3.1 - p.y * 1.7 + t * 2.3), sin(p.y * 3.7 + p.x * 1.3 - t * 2.0)) * 0.025;
                return float4(Finish(Light(float3(0.012, 0.042, 0.052), 0.12, normalize(float3(w * calm, -1)), -i.away / metres, Shade(i, metres), 0, metres), metres), 1);
            }
            ENDCG
        }
    }
}
