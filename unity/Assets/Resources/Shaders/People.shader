// The people in the street, many in one mesh: Game/Crowd.cs says where each of them stands and Sim/Passers.cs which limb every point is on. The limbs are swung here, so walking costs the processor nothing.
Shader "Darace/People"
{
    Properties { _MainTex ("Cloth", 2D) = "white" {} }
    CGINCLUDE
    #define MANY 24
    float4 _At[MANY]; // where they stand, from the middle of this mesh, and how big they are; size 0 is nobody
    float4 _Go[MANY]; // which way they face, how far into their step, and how far they swing; below 0 they fall over
    void Turn(inout float3 p, inout float3 n, float joint, float soft, float by)
    {   // turns what is below a joint about the sideways axis. Here z is up
        by *= saturate((joint + soft - p.z) / (2.0 * soft)); float s = sin(by), c = cos(by); float2 q = float2(p.y, p.z - joint);
        p.yz = float2(q.x * c - q.y * s, joint + q.x * s + q.y * c); n.yz = float2(n.y * c - n.z * s, n.y * s + n.z * c);
    }
    // vertex and normal as in the mesh, uv.x = limb * 16 + across, uv.y = person * 256 + cloth * 16 + up. Gives back uv and the number of the cloth
    void Walk(inout float4 vertex, inout float3 normal, float2 uv, out float3 cloth)
    {
        int who = (int)(uv.y / 256.0); float limb = floor(uv.x / 16.0), rest = uv.y - who * 256.0, kind = floor(rest / 16.0); cloth = float3(uv.x - limb * 16.0, rest - kind * 16.0, kind);
        float4 at = _At[who], go = _Go[who]; float3 p = float3(vertex.xy, -vertex.z), n = float3(normal.xy, -normal.z); float amp = max(go.w, 0.0), fall = saturate(-go.w), s = sin(go.z), c = cos(go.z);
        if (limb == 1.0 || limb == 2.0 || limb > 6.5)
        {
            float side = limb == 1.0 || limb == 7.0 ? 1.0 : -1.0, under = limb > 6.5 ? 1.0 : 0.0; Turn(p, n, 0.49, 0.06, -(0.1 + max(0.0, c * side) * lerp(0.95, 0.4, under)) * amp - fall * 0.5 * (side + 1.0)); Turn(p, n, 0.9, 0.08, s * side * lerp(0.5, 0.27, under) * amp + 0.02 + fall * 0.35 * side);
        }
        else if (limb == 3.0 || limb == 4.0) { float side = limb == 3.0 ? -1.0 : 1.0; Turn(p, n, 1.1, 0.05, 0.2 + (0.25 + max(0.0, s * side) * 0.25) * amp + fall * 0.9); Turn(p, n, 1.38, 0.05, s * side * 0.42 * amp - 0.03 + fall * 1.9); }
        else if (limb == 5.0)
        {   // the skirt goes along with the legs under it
            float low = max(0.0, 0.92 - p.z), t = sin(s * 0.27 * amp) * low, w = saturate(0.5 - p.x / 0.16), o = t * (2.0 * w - 1.0); p.y += p.y > 0.0 ? max(o, 0.0) * 1.15 * min(1.0, p.y / 0.06) : min(o - 0.07 * amp * low, 0.0) * 1.35 * min(1.0, -p.y / 0.06);
        }
        p.z -= 0.022 * amp * abs(s); if (fall > 0.0) { float a = fall * 1.5, u = sin(a), v = cos(a); p.yz = float2(p.y * v + p.z * u, p.z * v - p.y * u + 0.13 * fall); n.yz = float2(n.y * v + n.z * u, n.z * v - n.y * u); }
        p *= at.w; vertex.xyz = at.xyz + float3(go.y * p.x + go.x * p.y, go.y * p.y - go.x * p.x, -p.z); normal = float3(go.y * n.x + go.x * n.y, go.y * n.y - go.x * n.x, -n.z);
    }
    ENDCG
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite On
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex PeopleVert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Darace.cginc"
            struct Person { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; float3 away : TEXCOORD1; float3 normal : TEXCOORD2; float4 color : TEXCOORD3; SHADOW_COORDS(4) };
            Person PeopleVert(Point v)
            {
                Person o; UNITY_INITIALIZE_OUTPUT(Person, o); float3 cloth; Walk(v.vertex, v.normal, v.uv, cloth); o.uv = cloth; o.pos = UnityObjectToClipPos(v.vertex);
                o.away = mul(unity_ObjectToWorld, v.vertex).xyz - _WorldSpaceCameraPos; o.normal = UnityObjectToWorldNormal(v.normal); o.color = float4(ToLinear(v.color.rgb), v.color.a); TRANSFER_SHADOW(o); return o;
            }
            float4 Frag(Person q) : SV_Target
            {
                Pixel i; UNITY_INITIALIZE_OUTPUT(Pixel, i); i.pos = q.pos; i.away = q.away; i.normal = q.normal; i.color = q.color; float metres = length(q.away); Window(i, metres);
                float3 view = -q.away / metres, n = normalize(q.normal); if (dot(n, view) < 0) n = -n;
                float kind = floor(q.uv.z + 0.5); float2 spot = (float2(fmod(kind, 4), 3 - floor(kind / 4)) + clamp(frac(q.uv.xy), 0.006, 0.994)) * 0.25; // one square of the cloth picture, laid out again and again
                float3 c = i.color.rgb * tex2Dgrad(_MainTex, spot, ddx(q.uv.xy) * 0.25, ddy(q.uv.xy) * 0.25).rgb; float metal = i.color.a > 0.002 && i.color.a < 0.061 ? 1 : 0, rough = metal > 0 ? i.color.a * 17 : max(i.color.a, 0.06);
                float shade = lerp(SHADOW_ATTENUATION(q), 1, saturate((metres / _DaraceShadowEnd - 0.8) * 5)) * Clouds(q.away + _WorldSpaceCameraPos); return float4(Finish(Light(c, rough, n, view, shade, 0, metres, metal), metres), 1);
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
            Cast ShadowVert(appdata_base v) { Cast o; float3 cloth; Walk(v.vertex, v.normal, v.texcoord.xy, cloth); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 ShadowFrag(Cast i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
