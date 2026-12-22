// The photographed sky on a big ball round the camera. Its picture holds only the upper half.
Shader "Darace/Sky"
{
    Properties { _MainTex ("Sky", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex SkyVert
            #pragma fragment SkyFrag
            #include "Darace.cginc"
            struct Ball { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            Ball SkyVert(float4 vertex : POSITION) { Ball o; o.pos = UnityObjectToClipPos(vertex); o.dir = vertex.xyz; return o; }
            float4 SkyFrag(Ball i) : SV_Target
            {
                float3 d = normalize(i.dir); float up = -d.z; float2 uv = float2(atan2(d.x, d.y) / UNITY_TWO_PI + 0.5, 1 - min(acos(clamp(up, -1, 1)) / UNITY_HALF_PI, 0.995));
                float3 c = tex2D(_MainTex, uv).rgb; c = c * c * 4; return float4(Film(lerp(_DaraceHaze.rgb, c, smoothstep(0, 0.12, up))), 1);
            }
            ENDCG
        }
    }
}
