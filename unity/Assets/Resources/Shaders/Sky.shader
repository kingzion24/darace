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
                float3 d = normalize(i.dir); float up = -d.z; float3 at = Turned(d); float2 uv = float2(atan2(at.x, at.y) / UNITY_TWO_PI + 0.5, 1 - min(acos(clamp(up, -1, 1)) / UNITY_HALF_PI, 0.995));
                float3 c = tex2D(_MainTex, uv).rgb, haze = HazeAt(d); c = c * c * 4 * _DaraceSkyTint.rgb; float sun = saturate(dot(d, _DaraceSunDir.xyz)), low = saturate(1.4 - _DaraceSunDir.w * 4);
                float3 cell = floor(d * 170); float star = frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453); c += _DaraceNight.y * step(0.9975, star) * saturate(1.4 - 2.8 * length(frac(d * 170) - 0.5)) * 0.8;
                c += _DaraceSun.rgb * (low * (0.35 * pow(sun, 8) + 0.6 * pow(sun, 90)) + 9 * smoothstep(0.99955, 0.9998, sun)); // glow round a low sun, and the sun or moon itself
                c = lerp(haze, c, smoothstep(0, 0.12, up)); // round the sun the sky shines: from there the shafts of light come that trees and roofs cut into stripes (Lens.shader)
                return float4(Film(c), 1 - _DaraceFancy.x * saturate(pow(sun, 12) * (0.25 + 0.5 * low) * dot(_DaraceSun.rgb, 0.4) + smoothstep(0.9990, 0.9997, sun)));
            }
            ENDCG
        }
    }
}
