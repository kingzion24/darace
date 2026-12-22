// See-through vehicles. The first pass only marks the nearest surface, so you never see the inside of a ghost.
Shader "Darace/Ghost"
{
    Properties { _Tint ("Tint", Color) = (1,1,1,0.5) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        Pass { ZWrite On ColorMask 0 }
        Pass
        {
            ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Tint;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); float3 n = UnityObjectToWorldNormal(v.normal); o.color = fixed4(GammaToLinearSpace(v.color.rgb) * _Tint.rgb * (0.75 + 0.35 * abs(n.z)), _Tint.a); return o; }
            fixed4 frag (v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
}
