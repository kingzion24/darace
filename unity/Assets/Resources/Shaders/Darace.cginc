// Shared by every solid thing in the town: real sun and shadows, light from the sky, reflections, haze and film-like colours.
#ifndef DARACE_LIGHT
#define DARACE_LIGHT
#include "UnityCG.cginc"
#include "AutoLight.cginc"

// set once by TownView; all values are linear light
float4 _DaraceHaze, _DaraceHazeRange;   // colour; x: where haze starts, y: 1 / its length
float4 _DaraceSun, _DaraceSunDir;       // colour; direction towards the sun
float4 _DaraceFromSky, _DaraceFromSide, _DaraceFromGround;
float _DaraceShadowEnd;                 // shadows fade out before this many metres
UNITY_DECLARE_TEXCUBE(_DaraceSky);                // the sky, from sharp to blurry in its smaller copies
sampler2D _MainTex, _Detail; float4 _MainTex_ST, _Tint;

struct Point { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
struct Pixel { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 away : TEXCOORD1; float3 normal : TEXCOORD2; float4 color : TEXCOORD3; SHADOW_COORDS(4) };

float3 ToLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

// the ACES film curve
float3 Film(float3 c)
{
    c /= 0.6;
    float3 a = float3(dot(c, float3(0.59719, 0.35458, 0.04823)), dot(c, float3(0.07600, 0.90834, 0.01566)), dot(c, float3(0.02840, 0.13383, 0.83777)));
    a = (a * (a + 0.0245786) - 0.000090537) / (a * (0.983729 * a + 0.4329510) + 0.238081);
    return saturate(float3(dot(a, float3(1.60475, -0.53108, -0.07367)), dot(a, float3(-0.10208, 1.10813, -0.00605)), dot(a, float3(-0.00327, -0.07276, 1.07602))));
}
float3 Finish(float3 c, float metres) { return Film(lerp(c, _DaraceHaze.rgb, saturate((metres - _DaraceHazeRange.x) * _DaraceHazeRange.y))); }

Pixel Vert(Point v)
{
    Pixel o; UNITY_INITIALIZE_OUTPUT(Pixel, o); o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex);
    o.away = mul(unity_ObjectToWorld, v.vertex).xyz - _WorldSpaceCameraPos; o.normal = UnityObjectToWorldNormal(v.normal); o.color = float4(ToLinear(v.color.rgb), v.color.a); TRANSFER_SHADOW(o); return o;
}

// bends the surface direction by a picture (xy: -1..1), working out how the picture lies from the screen
float3 Bend(float3 n, float2 bump, float3 p, float2 uv)
{
    float3 px = ddx(p), py = ddy(p), a = cross(py, n), b = cross(n, px); float2 ux = ddx(uv), uy = ddy(uv); float s = dot(cross(px, py), n) < 0 ? -1 : 1;
    float3 t = (a * ux.x + b * uy.x) * s, u = (a * ux.y + b * uy.y) * s; float k = 1 / sqrt(max(max(dot(t, t), dot(u, u)), 1e-20));
    return normalize(t * (bump.x * k) + u * (bump.y * k) + n * sqrt(saturate(1 - dot(bump, bump))));
}

float3 Light(float3 colour, float rough, float3 n, float3 view, float shade, float wrap)
{
    float3 l = _DaraceSunDir.xyz; float nl = saturate(dot(n, l) * (1 - wrap) + wrap), nv = saturate(dot(n, view)), up = -n.z; // up is -z in this world
    float3 around = up > 0 ? lerp(_DaraceFromSide.rgb, _DaraceFromSky.rgb, up) : lerp(_DaraceFromSide.rgb, _DaraceFromGround.rgb, -up);
    float3 h = normalize(l + view); float nh = saturate(dot(n, h)), lh = saturate(dot(l, h)), r = max(rough * rough, 0.01), d = nh * nh * (r * r - 1) + 1.0001;
    float glint = min(r * r / (max(0.1, lh * lh) * (r + 0.5) * d * d * 4) * 0.04, 12);
    float edge = 0.04 + max(1 - rough - 0.04, 0) * pow(1 - nv, 5); float3 mirror = UNITY_SAMPLE_TEXCUBE_LOD(_DaraceSky, reflect(-view, n), rough * 6).rgb;
    return colour * (around + _DaraceSun.rgb * nl * shade) + _DaraceSun.rgb * glint * nl * shade + mirror * edge * (1 - rough * 0.5);
}
float Shade(Pixel i, float metres) { return lerp(SHADOW_ATTENUATION(i), 1, saturate((metres / _DaraceShadowEnd - 0.8) * 5)); }
#endif
