#ifndef D22_SWEEP_INCLUDED
#define D22_SWEEP_INCLUDED

// The imported pigeon is already in an upstroke. Rotate about the local
// shoulder line, letting the primaries trail the leading edge at each reversal.
void D22Flight(inout float3 p, inout float3 normal, float4 wing)
{
    if (wing.x == 0) return;
    float side = sign(p.y);
    float span = abs(p.y);
    float joint = smoothstep(.075,.16,span);
    float tip = smoothstep(.15,.50,span);
    float flap = smoothstep(-.76,.07,sin(_Time.y*2.1+wing.y));
    float phase = _Time.y*wing.z+wing.y-.62*tip;
    float angle = joint*side*(-.76 + flap*(.74*sin(phase)+.08*sin(2*phase)));
    float s,c;
    sincos(angle,s,c);
    float2x2 rot = float2x2(c,-s,s,c);
    float2 pivot = float2(side*.08,.30);
    p.yz = pivot+mul(rot,p.yz-pivot);
    normal.yz = mul(rot,normal.yz);
}

// Shared world-space cut for the dots and the original triangles, including
// statically batched renderers. x = base, y = inverse height, z = take, w = RMS.
float D22Distance(float3 world, float4 sweep)
{
    if (sweep.z >= 1) return -1;
    float h = (world.y - sweep.x) * sweep.y;
    float2 p = world.xz * sweep.y;
    float ripple = sin(18*p.x + 7*h) * cos(15*p.y - 9*h);
    return h + (.026 + .036*sweep.w)*ripple - lerp(-.08,1.08,sweep.z);
}
#endif
