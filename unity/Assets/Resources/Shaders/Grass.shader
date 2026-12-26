// Grass and weeds. The graphics chip draws one small patch hundreds of times (instancing) and grows every tuft itself from where it stands: how it is turned, how tall it is, its colour from the ground under it, how the wind bends it.
// Game/Grass.cs only says which patches are near, how the ground slopes there, and on which of its 16 spots nothing grows.
Shader "Darace/Grass"
{
    Properties { _MainTex ("Grass on the ground", 2D) = "white" {} [NoScaleOffset] _Detail ("Its second picture; blue says where it is worn", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue" = "Geometry+5" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite On
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex BladeVert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #include "Darace.cginc"
            float4 _DaraceGrass; // x: how far it reaches in metres
            UNITY_INSTANCING_BUFFER_START(Patches)
                UNITY_DEFINE_INSTANCED_PROP(float, _Bare) // one bit for each spot where nothing grows
            UNITY_INSTANCING_BUFFER_END(Patches)
            // vertex: the middle of its spot in the patch; uv.x: -1 left, 1 right, 0 the tip; uv.y: how far up the blade; colour: number of the spot, which way the blade leans, how far from the middle, how long
            struct Blade { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float2 Chance(float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453); }
            Pixel BladeVert(Blade b)
            {
                UNITY_SETUP_INSTANCE_ID(b); Point v; UNITY_INITIALIZE_OUTPUT(Point, v); float spot = floor(b.color.r * 255 + 0.5), shut = floor(frac(UNITY_ACCESS_INSTANCED_PROP(Patches, _Bare) / exp2(spot + 1)) * 2);
                float3 at = mul(unity_ObjectToWorld, float4(b.vertex.xyz, 1)).xyz; float2 cell = floor(fmod(at.xy, 512) * 4 + 0.5), luck = Chance(cell), more = Chance(cell + 57); at.xy += (luck - 0.5) * 0.42;
                float2 uv = at.xy / 7; float worn = tex2Dlod(_Detail, float4(uv * 0.13, 0, 2)).b * 0.75 + tex2Dlod(_Detail, float4(uv.yx * 0.7, 0, 3)).b * 0.25; // the same sum as in Earth.shader: nothing grows on the bare earth there
                float metres = length(at - _WorldSpaceCameraPos), tall = lerp(0.13, 0.46, more.x * more.x) * (1 - shut) * saturate((0.53 - worn) * 25) * saturate((_DaraceGrass.x - metres) / (_DaraceGrass.x * 0.3));
                float turn = (b.color.g + luck.x) * 6.2832; float2 out2 = float2(cos(turn), sin(turn)), side = float2(-out2.y, out2.x); float up = b.uv.y, high = tall * (0.55 + 0.45 * b.color.a);
                float gust = sin(_Time.y * 1.7 + at.x * 0.35 + at.y * 0.22) * 0.5 + sin(_Time.y * 4.3 + at.x * 1.9 + luck.y * 6) * 0.2 + 0.35; float2 bend = out2 * (0.25 + 0.5 * more.y) + float2(-0.62, -0.78) * gust * 0.45;
                float2 from = at.xy - _DaraceYou.xy; float near = saturate(1.6 - length(from) / max(_DaraceYou.w * 0.8, 0.5)); bend += from / max(length(from), 0.1) * near * 1.6 * step(abs(at.z - _DaraceYou.z), 2.5); // pressed aside by your vehicle
                float3 p = at; p.xy += out2 * (b.color.b * 0.13) + bend * (high * up * up) + side * (b.uv.x * (0.014 + 0.0008 * metres) * (1 - 0.55 * up)) * step(0.001, high); p.z -= high * up * (1 - 0.3 * saturate(dot(bend, bend)));
                Pixel o; UNITY_INITIALIZE_OUTPUT(Pixel, o); o.pos = high > 0.004 ? mul(UNITY_MATRIX_VP, float4(p, 1)) : float4(0, 0, 0, 0); o.uv = uv; o.away = p - _WorldSpaceCameraPos; o.normal = normalize(float3(out2 * 0.55 + bend * up * 0.4, -1));
                o.color = float4(lerp(float3(1, 1, 1), more.y > 0.8 ? float3(1.35, 1.15, 0.6) : float3(0.92, 1.1, 0.8), 0.7), up); v.vertex = mul(unity_WorldToObject, float4(p, 1));
            #if defined(SHADOWS_SCREEN) && defined(UNITY_NO_SCREENSPACE_SHADOWS)
                o._ShadowCoord = mul(unity_WorldToShadow[0], float4(p, 1)); // written out, because the usual macro goes back through the patch
            #elif defined(SHADOWS_SCREEN)
                o._ShadowCoord = ComputeScreenPos(o.pos);
            #endif
                return o;
            }
            float4 Frag(Pixel i) : SV_Target
            {
                float metres = length(i.away), up = i.color.a; float3 view = -i.away / metres, n = normalize(i.normal); float shade = Shade(i, metres);
                float3 c = lerp(tex2D(_MainTex, i.uv).rgb, tex2D(_MainTex, i.uv.yx * 0.17 + 0.37).rgb, 0.5) * i.color.rgb * (0.5 + 0.85 * up); // dark at the root, like the ground there
                float through = pow(saturate(-dot(view, _DaraceSunDir.xyz) * 0.6 + 0.4), 2) * up; return Finish(Light(c, 0.85, n, view, shade, 0.3, metres, 0, 0.5 + 0.5 * up) + c * float3(1, 1.05, 0.35) * _DaraceSun.rgb * (through * 0.6 * shade), -view, metres);
            }
            ENDCG
        }
    }
}
