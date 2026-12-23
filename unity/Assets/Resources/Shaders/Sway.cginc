// Moves a vehicle's body on its springs while the wheels stay on the road. x: roll and y: pitch as slopes, z: height in metres.
#ifndef DARACE_SWAY
#define DARACE_SWAY
float3 Sprung(float3 p, float4 sway)
{
    float up = -p.z, k = saturate((up - 0.45) * 2.2); // below half a metre are the wheels
    return p + k * float3(-sway.x * (up - 0.45), -sway.y * (up - 0.45), -(sway.z + p.x * sway.x + p.y * sway.y));
}
// The bodaboda rider: x and y: his body sways sideways and forward, z: he bounces on the seat, w: his foot shifts gear. "part" is the last part of the colour, see Loosen in Models.cs.
float3 Riding(float3 p, float part, float4 rider)
{
    float body = part < 0.5 ? 1 - part / 0.49 : 0, foot = part > 0.5 && part < 0.99 ? (0.988 - part) / 0.478 : 0, up = max(-p.z - 1.1, 0);
    p += body * float3(rider.x * up, rider.y * up, -rider.z); return p + foot * rider.w * float3(-0.03, 0.07, -0.17);
}
#endif
