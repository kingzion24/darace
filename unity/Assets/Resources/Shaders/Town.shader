// Walls, roofs, bark: a photo of the surface, and a second picture with its direction (red, green), roughness (blue) and what is not metal (alpha; a picture without alpha has no metal).
Shader "Darace/Town"
{
    Properties
    {
        _MainTex ("Surface", 2D) = "white" {} [NoScaleOffset] _Detail ("Direction and roughness", 2D) = "bump" {}
        _Lit ("Lights at night: 1 windows, 2 shops, 3 billboards, 4 the rooms of stock.jpg", Float) = 0
        _Sway ("A vehicle's body on its springs: roll, pitch, height", Vector) = (0,0,0,0)
        _Rider ("The rider: sideways, forward, bounce, foot", Vector) = (0,0,0,0)
        _Wheels ("Vehicles: metres driven, how far the front wheels are turned", Vector) = (0,0,0,0) _Fork ("The line the bars turn about", Vector) = (0,0,0,0)
        _Relief ("0: the last part of the second picture says what is not metal; more: it is the height, and this is how deep the surface is", Float) = 0
        _Corners ("1: the last part of a colour says how dark it is there, at the foot of a wall and under a roof", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite On
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex TownVert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Darace.cginc"
            float _Lit, _Corners, _Relief; float4 _Sway, _Rider, _Wheels, _Fork;
            #include "Sway.cginc"
            struct Wall { Pixel p; float dark : TEXCOORD5; };
            struct Moving { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; float4 part : TEXCOORD1; };
            // the last part of a wall's colour says how dark its corner is. After that is read, it says how much bare metal is left: a coloured iron sheet is painted, so the stronger its colour, the less
            Wall TownVert(Moving t) { Point v; v.vertex = t.vertex; v.normal = t.normal; v.uv = t.uv; v.color = t.color; Wall o; o.dark = (1 - v.color.a) * _Corners; float3 p = Riding(v.vertex.xyz, v.color.a, _Rider); Turned(p, v.normal, t.part, _Wheels, _Fork); v.vertex.xyz = Sprung(p, _Sway, _Wheels.z * t.part.z); float top = max(v.color.r, max(v.color.g, v.color.b)); v.color.a = saturate(1.3 - 2.6 * (top - min(v.color.r, min(v.color.g, v.color.b))) / max(top, 0.01)); o.p = Vert(v); return o; }
            // some rooms have a lamp on; open shops light up their shelves, and the signs above them
            float3 Lamps(float2 uv, float3 c, float rough, float seed)
            {
                if (_Lit > 3.5) return c * float3(3, 2.4, 1.55) + float3(0.03, 0.02, 0.01); if (_Lit > 2.5) return c * 1.1;
                float2 room = floor(uv * 4); float who = frac(sin(dot(room, float2(12.9898, 78.233)) + floor(seed * 60 + 0.5) * 7.31) * 43758.5453), warm = frac(who * 17.3);
                if (_Lit < 1.5) return step(who, 0.42) * (1 - smoothstep(0.12, 0.24, rough)) * lerp(float3(0.95, 0.5, 0.17), float3(0.6, 0.72, 0.8), step(0.72, warm)) * (0.35 + 0.5 * warm);
                float v = frac(uv.y * 2) * 0.5, u = frac(uv.x * 4); float door = step(v, 0.192) * step(0.012, v) * step(abs(u - 0.5), 0.41) * step(0.55, rough), sign = step(0.21, v) * step(v, 0.275);
                return door * (c * float3(5, 3.9, 2.4) + float3(0.09, 0.06, 0.025)) + sign * c * 0.55;
            }
            float4 Frag(Wall w) : SV_Target
            {
                Pixel i = w.p; float metres = length(i.away); float3 view = -i.away / metres, n = normalize(i.normal); if (dot(n, view) < 0) n = -n;
                float2 uv = i.uv; float4 d = tex2D(_Detail, uv); if (_Relief * _DaraceFancy.y > 0) { uv = Deeper(uv, d.a, _Relief * 0.65 * saturate(2 - metres * 0.05), n, i.away, view); d = tex2D(_Detail, uv); }
                n = Bend(n, d.xy * 2 - 1, i.away, i.uv); float metal = _Relief > 0 ? 0 : (1 - d.a) * i.color.a, open = _Relief > 0 ? Hollow(d.a, _Relief) : 1;
                float3 c = tex2D(_MainTex, uv).rgb * i.color.rgb * (1 - w.dark * w.dark), o = Light(c, d.b, n, view, Shade(i, metres), 0, metres, metal, open); float lamp = 0; if (_Lit * _DaraceNight.x > 0) { float3 on = _DaraceNight.x * Lamps(uv, c, d.b, i.color.r + i.color.b); o += on; lamp = max(on.r, max(on.g, on.b)) * 0.4; }
                return Finish(o, -view, metres, lamp);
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
            float4 _Sway, _Rider, _Wheels, _Fork;
            #include "Sway.cginc"
            struct Cast { V2F_SHADOW_CASTER; };
            Cast ShadowVert(appdata_full v) { Cast o; float3 p = Riding(v.vertex.xyz, v.color.a, _Rider); Turned(p, v.normal, v.texcoord1, _Wheels, _Fork); v.vertex.xyz = Sprung(p, _Sway, _Wheels.z * v.texcoord1.z); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 ShadowFrag(Cast i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
