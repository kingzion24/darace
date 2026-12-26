// Lamps, headlights, tail lights and the light they throw on the ground. Drawn only when lamps are on; colours with no alpha (brake lights) always are.
Shader "Darace/Glow"
{
    Properties { _From ("How it is added: 2 brightens what is there, 1 shines by itself", Float) = 1 }
    SubShader
    {
        Tags { "Queue" = "Transparent-20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off Blend [_From] One, Zero OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex GlowVert
            #pragma fragment GlowFrag
            #include "Darace.cginc"
            struct Spot { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 color : TEXCOORD1; };
            float _From; Spot GlowVert(float4 vertex : POSITION, float2 uv : TEXCOORD0, float4 color : COLOR)
            {
                Spot o; float on = max(_DaraceNight.x, 1 - color.a), metres = length(mul(unity_ObjectToWorld, vertex).xyz - _WorldSpaceCameraPos);
                o.pos = on > 0.01 ? UnityObjectToClipPos(vertex) : float4(0, 0, 0, 0); o.uv = uv * 2 - 1; o.color = color.rgb * on * (1 - saturate((metres - _DaraceHazeRange.x) * _DaraceHazeRange.y)); return o;
            }
            float4 GlowFrag(Spot i) : SV_Target { float k = saturate(1 - dot(i.uv, i.uv)); return float4(i.color * k * k, _From > 1.5 ? 0 : _DaraceFancy.x * saturate(max(i.color.r, max(i.color.g, i.color.b)) * k * k)); } // the last part: how much it shines
            ENDCG
        }
    }
}
