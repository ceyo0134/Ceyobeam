// Motorun ezilme kafesi (Cekirdek/MotorEzik.cs ile ayni duzen: 5 x 3 x 8 nokta, motor eksenine gore metre)
float4 _Ez[120]; float _EzVar; float4x4 _MT, _MTi;
float3 EzikAl(float3 p)
{
    float3 f = clamp((p - float3(-.32, -.15, -.37)) / float3(.16, .285, .1328571), 0, float3(3.999, 1.999, 6.999)); int3 i = (int3)f; f -= i; int b = (i.z * 3 + i.y) * 5 + i.x;
    float3 a = lerp(lerp(_Ez[b].xyz, _Ez[b + 1].xyz, f.x), lerp(_Ez[b + 5].xyz, _Ez[b + 6].xyz, f.x), f.y), c = lerp(lerp(_Ez[b + 15].xyz, _Ez[b + 16].xyz, f.x), lerp(_Ez[b + 20].xyz, _Ez[b + 21].xyz, f.x), f.y);
    return lerp(a, c, f.z) * saturate(1 + (p.z + .37) * 1.8);
}
// dunya konumunu ve normalini ezilmis haline getirir
void MotorEz(inout float3 w, inout float3 n)
{
    if (_EzVar < .5) return; float3 p = mul(_MT, float4(w, 1)).xyz, d = EzikAl(p); if (dot(d, d) < 1e-6) return;
    float3 m = mul((float3x3)_MT, n), q = float3(dot(EzikAl(p + float3(.05, 0, 0)) - d, m), dot(EzikAl(p + float3(0, .05, 0)) - d, m), dot(EzikAl(p + float3(0, 0, .05)) - d, m)) * 20;
    float k = saturate(length(d) * 9); float3 g = p * float3(63, 71, 57), s = sin(g + 2 * sin(g.zxy * .6));      // dokum yuzeyi puruzlu kirilir
    d += normalize(m + 1e-5) * s.x * s.y * .006 * k; m = normalize(m - q + s.yzx * .35 * k); w = mul(_MTi, float4(p + d, 1)).xyz; n = normalize(mul((float3x3)_MTi, m));
}
