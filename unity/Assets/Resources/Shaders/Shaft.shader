// Light you can see in the air: the cone under a street lamp and in front of headlights. The air is thickest to look through in the middle of a cone, so it fades towards its sides, and it gets thinner away from the lamp and close to the eye (the lights of a car right behind you).
Shader "Darace/Shaft"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-19" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off Blend One One, Zero One
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex AirVert
            #pragma fragment AirFrag
            #include "Darace.cginc"
            struct Air { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float3 away : TEXCOORD1; float4 color : TEXCOORD2; }; // the last part of the colour: how far along the cone
            Air AirVert(Point v)
            {
                Air o; float on = _DaraceNight.x * _DaraceFancy.x; float3 p = mul(unity_ObjectToWorld, v.vertex).xyz; o.away = p - _WorldSpaceCameraPos; float metres = length(o.away);
                o.pos = on > 0.01 && metres < 170 ? UnityObjectToClipPos(v.vertex) : float4(0, 0, 0, 0); o.normal = UnityObjectToWorldNormal(v.normal); o.color = float4(ToLinear(v.color.rgb) * on * saturate((170 - metres) / 60), v.uv.y); return o;
            }
            float4 AirFrag(Air i) : SV_Target
            {
                float metres = length(i.away), across = abs(dot(normalize(i.normal), i.away / metres)), thin = 1 - i.color.a; return float4(i.color.rgb * (across * across * thin * thin * saturate((metres - 6) * 0.1)), 0);
            }
            ENDCG
        }
    }
}
