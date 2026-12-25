// Shared by every solid thing in the town: real sun and shadows, light from the sky, reflections, haze and film-like colours.
#ifndef DARACE_LIGHT
#define DARACE_LIGHT
#include "UnityCG.cginc"
#include "AutoLight.cginc"

// set once by TownView; all values are linear light
float4 _DaraceHaze, _DaraceHazeRange;   // colour; x: where haze starts, y: 1 / its length
float4 _DaraceSun, _DaraceSunDir;       // colour; direction towards the sun
float4 _DaraceFromSky, _DaraceFromSide, _DaraceFromGround;
float4 _DaraceSkyTint, _DaraceNight;      // colour of the sky picture now; x: lamps on, y: stars, zw: how far the picture is turned to put its sun in place
float4 _DaraceBeam, _DaraceBeamDir;       // the player's headlight: place, strength; direction
float _DaraceShadowEnd;                 // shadows fade out before this many metres
sampler2D _DaraceCloudMap; float4 _DaraceClouds; // how thick the clouds are, the same picture side by side; xy: how far the wind has blown it, z: 1 / its width in metres, w: how much sun a cloud takes away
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
    a = float3(dot(a, float3(1.60475, -0.53108, -0.07367)), dot(a, float3(-0.10208, 1.10813, -0.00605)), dot(a, float3(-0.00327, -0.07276, 1.07602)));
    return saturate(lerp(dot(a, float3(0.2126, 0.7152, 0.0722)).xxx, a, 1.22)); // richer colours, like a painted film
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

// turns a direction so that the sun in the sky picture stands where the sun is now
float3 Turned(float3 d) { return float3(d.x * _DaraceNight.z - d.y * _DaraceNight.w, d.y * _DaraceNight.z + d.x * _DaraceNight.w, d.z); }

float3 Beam(float3 n, float3 view, float metres)
{
    float3 p = _WorldSpaceCameraPos - view * metres - _DaraceBeam.xyz; float along = dot(p, _DaraceBeamDir.xyz), side = length(p - _DaraceBeamDir.xyz * along);
    float cone = saturate(1.25 - side / (1 + max(along, 0) * 0.45)), k = cone * cone * saturate(along * 0.5) / (1 + along * along * 0.0012);
    return float3(1, 0.9, 0.72) * (_DaraceBeam.w * k * (0.4 + 0.6 * saturate(-dot(n, normalize(p)))));
}

// metal: 0 paint, cloth, stone; 1 bare metal, which has no colour of its own but tints what it mirrors
float3 Light(float3 colour, float rough, float3 n, float3 view, float shade, float wrap, float metres, float metal = 0)
{
    float3 l = _DaraceSunDir.xyz; float nl = saturate(dot(n, l) * (1 - wrap) + wrap), nv = saturate(dot(n, view)), up = -n.z; // up is -z in this world
    float3 around = up > 0 ? lerp(_DaraceFromSide.rgb, _DaraceFromSky.rgb, up) : lerp(_DaraceFromSide.rgb, _DaraceFromGround.rgb, -up);
    float3 h = normalize(l + view); float nh = saturate(dot(n, h)), lh = saturate(dot(l, h)), r = max(rough * rough, 0.01), d = nh * nh * (r * r - 1) + 1.0001;
    float3 face = lerp(0.04, colour, metal), glint = min(r * r / (max(0.1, lh * lh) * (r + 0.5) * d * d * 4), 300) * face; // face: how much it mirrors, seen straight on
    float3 edge = face + max(1 - rough - face, 0) * pow(1 - nv, 5); float3 mirror = UNITY_SAMPLE_TEXCUBE_LOD(_DaraceSky, Turned(reflect(-view, n)), rough * 6).rgb * _DaraceSkyTint.rgb;
    float3 lit = (around + _DaraceSun.rgb * nl * shade) * (1 - metal); if (_DaraceBeam.w > 0) lit += Beam(n, view, metres); // the sky picture has no headlights in it, so metal gets them here
    return colour * lit + _DaraceSun.rgb * glint * nl * shade + mirror * edge * (1 - rough * 0.5);
}
float4 _DaraceYou; // the player's vehicle: its middle, and how far it reaches from there
// Beside the road, trees and umbrellas come between the camera and the vehicle. There they get a hole with a grainy edge, so that you always see yourself.
void Window(Pixel i, float metres)
{
    float3 to = _DaraceYou.xyz - _WorldSpaceCameraPos; float far = length(to), along = dot(i.away, to) / max(far, 0.01); if (_DaraceYou.w <= 0 || along > far - _DaraceYou.w) return;
    float side = sqrt(max(metres * metres - along * along, 0)), edge = along <= 0.1 ? 0 : side / along * far / 2.6, grain = frac(52.9829 * frac(dot(floor(i.pos.xy), float2(0.06711, 0.005837)))); clip(edge - 0.6 - 0.4 * grain);
}
// The shade of the clouds slides over the town. It is looked up along the way to the sun, so that it climbs a wall as it should.
float Clouds(float3 p) { return 1 - _DaraceClouds.w * tex2D(_DaraceCloudMap, (p.xy + _DaraceSunDir.xy * (p.z / max(_DaraceSunDir.w, 0.2)) - _DaraceClouds.xy) * _DaraceClouds.z).r; }
float Shade(Pixel i, float metres) { return lerp(SHADOW_ATTENUATION(i), 1, saturate((metres / _DaraceShadowEnd - 0.8) * 5)) * Clouds(i.away + _WorldSpaceCameraPos); }
#endif
