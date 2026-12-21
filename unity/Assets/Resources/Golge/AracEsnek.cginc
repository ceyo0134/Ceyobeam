// Nokta-yay iskeletinden kaplama: her kose en cok 4 noktanin yerel donusumune baglidir.
sampler2D_float _Cer;       // genislik 4, yukseklik _CerH ; 3 satir matris + hasar
float _CerH;
float _Durum[16];

struct appdata_esnek
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float4 texcoord : TEXCOORD0;    // xy: uv, z: durum no, w: parca
    float4 texcoord1 : TEXCOORD1;   // nokta no
    float4 texcoord2 : TEXCOORD2;   // agirlik
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

float4 CerOku(float i, float s) { return tex2Dlod(_Cer, float4((s + .5) * .25, (i + .5) / _CerH, 0, 0)); }

// dinlenme konumundan ezilmis konuma; hasar dondurur
float Esnet(inout float3 p, inout float3 n, float4 id, float4 w)
{
    float4 r0 = 0, r1 = 0, r2 = 0; float d = 0;
    r0 += CerOku(id.x, 0) * w.x; r1 += CerOku(id.x, 1) * w.x; r2 += CerOku(id.x, 2) * w.x; d += CerOku(id.x, 3).x * w.x;
    r0 += CerOku(id.y, 0) * w.y; r1 += CerOku(id.y, 1) * w.y; r2 += CerOku(id.y, 2) * w.y; d += CerOku(id.y, 3).x * w.y;
    r0 += CerOku(id.z, 0) * w.z; r1 += CerOku(id.z, 1) * w.z; r2 += CerOku(id.z, 2) * w.z; d += CerOku(id.z, 3).x * w.z;
    r0 += CerOku(id.w, 0) * w.w; r1 += CerOku(id.w, 1) * w.w; r2 += CerOku(id.w, 2) * w.w; d += CerOku(id.w, 3).x * w.w;
    float3 q = p;
    p = float3(dot(r0.xyz, q) + r0.w, dot(r1.xyz, q) + r1.w, dot(r2.xyz, q) + r2.w);
    float3 c0 = cross(r1.xyz, r2.xyz), c1 = cross(r2.xyz, r0.xyz), c2 = cross(r0.xyz, r1.xyz);
    float3 m = float3(dot(c0, n), dot(c1, n), dot(c2, n));
    n = m / max(length(m), 1e-5);
    // sac burusmasi: kalici ezilme miktarina gore ince kirisiklik
    float k = saturate((d - .012) * 9);
    float3 f = q * float3(17, 21, 15); float3 s = sin(f + 2.1 * sin(f.zxy * .63)), co = cos(f.yzx * 1.7);
    p += n * (s.x * s.y + co.z * .5) * .011 * k;
    n = normalize(n + float3(s.y * co.x, s.z * co.y, s.x * co.z) * .30 * k);
    return d;
}
