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

// tanitim filmi: parcalar havadan gelip yerine oturur. K: kayma (w: gizli), D: donme, O: donme ortasi, T: dunyada kayma
float4 _FilmK[40], _FilmD[40], _FilmO[40], _FilmT[40]; float _FilmNo;
int FilmSira(float parca) { int k = (int)(parca + .5); return k == 0 ? (int)(_FilmNo + .5) : k; }
float3 FilmDon(float4 q, float3 v) { return v + 2 * cross(q.xyz, cross(q.xyz, v) + q.w * v); }
void FilmOnce(int k, inout float3 p, inout float3 n) { p = FilmDon(_FilmD[k], p - _FilmO[k].xyz) + _FilmO[k].xyz + _FilmK[k].xyz; n = FilmDon(_FilmD[k], n); }
void FilmSonra(int k, inout float3 p) { p += _FilmT[k].xyz; if (_FilmK[k].w > .5) p = float3(0, -900, 0); }

float4 CerOku(float i, float s) { return tex2Dlod(_Cer, float4((s + .5) * .25, (i + .5) / _CerH, 0, 0)); }

// dinlenme konumundan ezilmis konuma; hasar dondurur. cizik: soyulan boya. yari: ikiye ayrilinca -1/+1, kopuk yirtik ucgenlerde ara deger
float Esnet(inout float3 p, inout float3 n, float4 id, float4 w, out float cizik, out float yari)
{
    float4 r0 = 0, r1 = 0, r2 = 0; float d = 0;
    float4 hx = CerOku(id.x, 3), hy = CerOku(id.y, 3), hz = CerOku(id.z, 3), hw = CerOku(id.w, 3);
    float4 yn = float4(hx.z, hy.z, hz.z, hw.z); yari = 1;
    if (dot(abs(yn), 1) > .5) { yari = dot(yn, w) >= 0 ? 1 : -1; w *= step(0, yn * yari); w /= max(dot(w, 1), 1e-5); }     // kose yalniz kendi yarisinin noktalarini izler
    cizik = hx.y * w.x + hy.y * w.y + hz.y * w.z + hw.y * w.w; d = hx.x * w.x + hy.x * w.y + hz.x * w.z + hw.x * w.w;
    r0 += CerOku(id.x, 0) * w.x; r1 += CerOku(id.x, 1) * w.x; r2 += CerOku(id.x, 2) * w.x;
    r0 += CerOku(id.y, 0) * w.y; r1 += CerOku(id.y, 1) * w.y; r2 += CerOku(id.y, 2) * w.y;
    r0 += CerOku(id.z, 0) * w.z; r1 += CerOku(id.z, 1) * w.z; r2 += CerOku(id.z, 2) * w.z;
    r0 += CerOku(id.w, 0) * w.w; r1 += CerOku(id.w, 1) * w.w; r2 += CerOku(id.w, 2) * w.w;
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
