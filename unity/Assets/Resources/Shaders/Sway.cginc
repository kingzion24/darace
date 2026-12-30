// What a vehicle's shader needs to move its parts. The order: Riding, Turned, Sprung.
#ifndef DARACE_SWAY
#define DARACE_SWAY
// The wheels roll, and the front ones steer, with the bars and the hands on them. part, for each point: its wheel's place x and y and its radius, 0 when it does not roll; and how much it steers.
// wheels: x: metres driven, y: how far they are turned to the right, in radians. fork: a point on the line the bars turn about (forward, height) and its direction; 0 for cars, whose wheels turn upright on the spot.
void Turned(inout float3 p, inout float3 n, float4 part, float4 wheels, float4 fork)
{
    if (abs(wheels.x) + abs(wheels.y) == 0) return; // everything else in the town has no such numbers
    float s, c; if (part.z > 0.01) { sincos(wheels.x / part.z, s, c); float2 q = float2(p.y - part.y, -p.z - part.z); p.yz = float2(part.y + q.x * c + q.y * s, -part.z - q.y * c + q.x * s); n.yz = float2(n.y * c - n.z * s, n.z * c + n.y * s); }
    float3 at = fork.w > 0 ? float3(0, fork.x, -fork.y) : float3(part.xy, 0), up = fork.w > 0 ? float3(0, fork.z, -fork.w) : float3(0, 0, -1), d = p - at;
    sincos(wheels.y * part.w, s, c); p = at + d * c + cross(up, d) * s + up * dot(up, d) * (1 - c); n = n * c + cross(up, n) * s + up * dot(up, n) * (1 - c);
}
// The body moves on its springs while the wheels stay on the road. sway: x: roll and y: pitch as slopes, z: height in metres; radius: 0 for what is not a wheel.
float3 Sprung(float3 p, float4 sway, float radius)
{
    float up = -p.z, k = radius > 0.01 ? 0 : saturate((up - 0.45) * 2.2);
    return p + k * float3(-sway.x * (up - 0.45), -sway.y * (up - 0.45), -(sway.z + p.x * sway.x + p.y * sway.y));
}
// The bodaboda rider: x and y: his body sways sideways and forward, z: he bounces on the seat, w: his foot shifts gear. "part" is the last part of the colour, see tools/models/vehicles.py.
float3 Riding(float3 p, float part, float4 rider)
{
    float body = part < 0.5 ? 1 - part / 0.49 : 0, foot = part > 0.5 && part < 0.99 ? (0.988 - part) / 0.478 : 0, up = max(-p.z - 0.9, 0);
    p += body * float3(rider.x * up, rider.y * up, -rider.z); return p + foot * rider.w * float3(-0.03, 0.07, -0.17);
}
#endif
