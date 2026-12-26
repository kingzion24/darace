// The ground under everything: grass, worn down to bare earth in patches (the blue of the detail picture says where). It is pushed back a little, so the layers on it always win. The slabs of bridges are drawn with it too.
Shader "Darace/Earth"
{
    Properties { _MainTex ("Surface", 2D) = "white" {} [NoScaleOffset] _Detail ("Direction and roughness", 2D) = "bump" {} [NoScaleOffset] _Bare ("Bare earth", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Geometry-20" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite On Offset 1, 1
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Sunk
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Darace.cginc"
            sampler2D _Bare;
            // On hills a road is a chain of straight pieces that never lies exactly on the ground. So the ground is moved away from the eye along the line of sight, further when it is far off: it looks the same, but the road wins.
            Pixel Sunk(Point v) { Pixel o = Vert(v); float far = length(o.away), push = 0.25 + 0.04 * far; o.pos.z -= UNITY_MATRIX_P._m23 * push / (far + push); return o; }
            float4 Frag(Pixel i) : SV_Target
            {
                float metres = length(i.away); float3 view = -i.away / metres, n = Bend(float3(0, 0, -1), tex2D(_Detail, i.uv).xy * 2 - 1, i.away, i.uv); float open = Hollow(tex2D(_Detail, i.uv).a, 0.0078);
                float3 c = lerp(tex2D(_MainTex, i.uv).rgb, tex2D(_MainTex, i.uv.yx * 0.17 + 0.37).rgb, 0.5);
                float worn = smoothstep(0.48, 0.56, tex2D(_Detail, i.uv * 0.13).b * 0.75 + tex2D(_Detail, i.uv.yx * 0.7).b * 0.25); c = lerp(c, tex2D(_Bare, i.uv).rgb, worn);
                return Finish(Light(c, 0.92, n, view, Shade(i, metres), 0, metres, 0, open), -view, metres);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct Cast { V2F_SHADOW_CASTER; };
            Cast ShadowVert(appdata_base v) { Cast o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 ShadowFrag(Cast i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
