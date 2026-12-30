// See-through vehicles. The first pass only marks the nearest surface, so you never see the inside of a ghost.
Shader "Darace/Ghost"
{
    Properties { _MainTex ("Surface", 2D) = "white" {} _Tint ("Tint", Color) = (1,1,1,0.5) _Wheels ("Metres driven, how far the front wheels are turned", Vector) = (0,0,0,0) _Fork ("The line the bars turn about", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        CGINCLUDE
            #include "UnityCG.cginc"
            #include "Sway.cginc"
            sampler2D _MainTex; fixed4 _Tint; float4 _Wheels, _Fork;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; float4 part : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert (appdata v) { v2f o; Turned(v.vertex.xyz, v.normal, v.part, _Wheels, _Fork); o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; float3 n = UnityObjectToWorldNormal(v.normal); o.color = fixed4(GammaToLinearSpace(v.color.rgb) * _Tint.rgb * (0.75 + 0.35 * abs(n.z)), _Tint.a); return o; }
        ENDCG
        Pass
        {
            ZWrite On ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment none
            fixed4 none (v2f i) : SV_Target { return 0; }
            ENDCG
        }
        Pass
        {
            ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target { return fixed4(i.color.rgb * tex2D(_MainTex, i.uv).rgb, i.color.a); }
            ENDCG
        }
    }
}
