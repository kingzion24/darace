// The soft dark edge on the ground where something stands on it: walls, poles, trees, stalls, feet. It darkens the finished ground under it, so it needs no light and no picture.
Shader "Darace/Contact"
{
    SubShader
    {
        Tags { "Queue" = "Geometry-11" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off Offset -1, -1 Blend DstColor Zero
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex EdgeVert
            #pragma fragment EdgeFrag
            #include "UnityCG.cginc"
            struct Edge { float4 pos : SV_POSITION; float2 k : TEXCOORD0; }; // x: 1 against the wall, 0 where the ground is clear; y: how dark
            Edge EdgeVert(float4 vertex : POSITION, float2 uv : TEXCOORD0, float4 color : COLOR)
            {
                Edge o; float metres = length(mul(unity_ObjectToWorld, vertex).xyz - _WorldSpaceCameraPos); o.pos = UnityObjectToClipPos(vertex); o.k = float2(uv.x, color.a * saturate((110 - metres) / 40)); return o;
            }
            float4 EdgeFrag(Edge i) : SV_Target { return float4(1 - i.k.x * i.k.x * (3 - 2 * i.k.x) * i.k.y * float3(1, 0.97, 0.88), 1); } // a little blue is left, like in all shade here
            ENDCG
        }
    }
}
