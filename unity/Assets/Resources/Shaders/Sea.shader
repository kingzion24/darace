// The sea: dark water with moving ripples that mirrors the sky, and the town where Mirror.cs draws it.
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
            #pragma vertex SeaVert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Darace.cginc"
            struct Wave { Pixel p; float4 screen : TEXCOORD5; };
            Wave SeaVert(Point v) { Wave o; o.p = Vert(v); o.screen = ComputeNonStereoScreenPos(o.p.pos); return o; }
            float4 Frag(Wave s) : SV_Target
            {
                Pixel i = s.p; float metres = length(i.away); float2 p = (i.away.xy + _WorldSpaceCameraPos.xy) * 0.7; float t = _Time.y, calm = 1 / (1 + metres * 0.02);
                float2 w = float2(sin(p.x + t * 1.3 + sin(p.y * 0.7 + t)), sin(p.y * 1.2 - t * 1.1 + sin(p.x * 0.6 - t * 0.7))) * 0.05 + float2(sin(p.x * 3.1 - p.y * 1.7 + t * 2.3), sin(p.y * 3.7 + p.x * 1.3 - t * 2.0)) * 0.025;
                float3 view = -i.away / metres; return Finish(Water(float3(0.012, 0.042, 0.052), normalize(float3(w * calm, -1)), view, s.screen, Shade(i, metres), metres), -view, metres);
            }
            ENDCG
        }
    }
}
