// Moves a vehicle's body on its springs while the wheels stay on the road. x: roll and y: pitch as slopes, z: height in metres.
#ifndef DARACE_SWAY
#define DARACE_SWAY
float3 Sprung(float3 p, float4 sway)
{
    float up = -p.z, k = saturate((up - 0.45) * 2.2); // below half a metre are the wheels
    return p + k * float3(-sway.x * (up - 0.45), -sway.y * (up - 0.45), -(sway.z + p.x * sway.x + p.y * sway.y));
}
#endif
