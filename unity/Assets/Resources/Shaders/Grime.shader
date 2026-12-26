// Stains on walls near the road: rain runs, dust, peeled paint. It darkens the finished wall behind it, so it needs no light. The last part of a colour says how strong the stain is.
Shader "Darace/Grime"
{
    Properties { _MainTex ("Stains on white", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Geometry+100" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off Offset -1, -1 Blend DstColor Zero
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex StainVert
            #pragma fragment StainFrag
            #include "UnityCG.cginc"
            sampler2D _MainTex; struct Stain { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float much : TEXCOORD1; };
            Stain StainVert(float4 vertex : POSITION, float2 uv : TEXCOORD0, float4 color : COLOR)
            {
                Stain o; float metres = length(mul(unity_ObjectToWorld, vertex).xyz - _WorldSpaceCameraPos); o.pos = UnityObjectToClipPos(vertex); o.uv = uv; o.much = color.a * saturate((100 - metres) / 40); return o; // gone before the haze begins
            }
            float4 StainFrag(Stain i) : SV_Target { return float4(lerp(float3(1, 1, 1), tex2D(_MainTex, i.uv).rgb, i.much), 1); }
            ENDCG
        }
    }
}
