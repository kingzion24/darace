// Flat layers lying on the ground, drawn one over the other in sorting order, fading into the haze far away.
Shader "Darace/Ground"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST, _DaraceHaze, _DaraceHazeRange;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = float3(TRANSFORM_TEX(v.uv, _MainTex), -UnityObjectToViewPos(v.vertex.xyz).z); o.color = v.color; return o; }
            fixed4 frag (v2f i) : SV_Target { fixed4 c = tex2D(_MainTex, i.uv.xy) * i.color; float h = saturate((i.uv.z - _DaraceHazeRange.x) * _DaraceHazeRange.y); return fixed4(lerp(c.rgb, _DaraceHaze.rgb, h), c.a); }
            ENDCG
        }
    }
}
