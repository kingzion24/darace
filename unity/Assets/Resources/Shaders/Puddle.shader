// Water standing in potholes and beside the kerb. It has a ragged edge, shows the mud under it, and mirrors the sky, or the street where Mirror.cs draws it.
Shader "Darace/Puddle"
{
    Properties { _MainTex ("Surface", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Geometry-10" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex PoolVert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Darace.cginc"
            struct Pool { Pixel p; float4 screen : TEXCOORD5; };
            Pool PoolVert(Point v) { Pool o; o.p = Vert(v); o.screen = ComputeNonStereoScreenPos(o.p.pos); return o; }
            float4 Frag(Pool s) : SV_Target
            {
                Pixel i = s.p; float metres = length(i.away); float3 view = -i.away / metres; float2 p = i.away.xy + _WorldSpaceCameraPos.xy, q = i.uv * 2 - 1;
                float ragged = sin(p.x * 3.1 + sin(p.y * 2.3) * 1.7) * 0.11 + sin(p.y * 4.3 + sin(p.x * 3.7) * 1.3) * 0.09 + sin((p.x - p.y) * 9.0) * 0.03, depth = 0.8 - length(q) + ragged; clip(depth);
                float t = _Time.y; float2 w = float2(sin(p.x * 11 + t * 2.1), sin(p.y * 12 - t * 1.9)) * 0.004; // hardly any wind down here
                float3 c = Water(float3(0.065, 0.05, 0.036), normalize(float3(w, -1)), view, s.screen, Shade(i, metres), metres); return float4(Finish(c, -view, metres).rgb, smoothstep(0, 0.16, depth) * 0.88);
            }
            ENDCG
        }
    }
}
