Shader "Ceyobeam/AracCam"
{
    Properties { _Color ("Renk", Color) = (.02,.025,.03,.72) _Cat ("Catlak yerleri", Vector) = (-.28,1.14,.34,1.05) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard vertex:vert alpha:premul nolightmap nodynlightmap nodirlightmap nolppv noshadow
        #pragma target 3.5
        #pragma multi_compile _ FILM
        #include "AracEsnek.cginc"
        fixed4 _Color; float4 _Cat;
        struct Input { float3 ilk; float2 durum; float3 nrm; };
        void vert(inout appdata_esnek v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); o.ilk = v.vertex.xyz;
            float s = _Durum[(int)(v.texcoord.z + .5)];
            o.nrm = abs(v.normal); 
            #ifdef FILM
            int fk = FilmSira(v.texcoord.w); FilmOnce(fk, v.vertex.xyz, v.normal);
            #endif
            float cz, yr; Esnet(v.vertex.xyz, v.normal, v.texcoord1, v.texcoord2, cz, yr);
            #ifdef FILM
            FilmSonra(fk, v.vertex.xyz);
            #endif
            o.durum = float2(s, yr);
            if (s > 1.99) v.vertex.xyz = float3(0, -9999, 0);     // kirilan cam yok olur, yerine kiriklar sacilir
        }
        float Rnd(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            clip(abs(IN.durum.y) - .97); half catlak = 0;
            if (IN.durum.x > .5)
            {   // cam parca parca dokulur: duzensiz kucuk parcalar, once darbe yerinin cevresi
                float3 b = normalize(IN.nrm + 1e-4); float2 q = b.y > .75 ? IN.ilk.xz : b.x > .6 ? IN.ilk.zy : float2(IN.ilk.x, IN.ilk.y * 1.25 - IN.ilk.z * .35); q *= 13; float2 hc = floor(q); float en = 9, no = 0, ikinci = 9;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 g = hc + float2(x, y); float2 m2 = g + float2(Rnd(g), Rnd(g + 37.7)); float u = length(q - m2); if (u < en) { ikinci = en; en = u; no = Rnd(g + 11.3); } else if (u < ikinci) ikinci = u; }
                float dok = IN.durum.x - 1; float2 dm = float2(IN.ilk.x, IN.ilk.y * 1.25 - IN.ilk.z * .35 + .2) - _Cat.xy; float onCam = step(b.x, .6) * step(0, IN.ilk.z); float yakin = saturate(length(dm) * .8);
                float sira = lerp(no, no * .45 + yakin * .55, onCam); clip(sira - dok * 1.04 + .0001); catlak = smoothstep(.09, .02, ikinci - en) * .75;
                // orumcek agi catlak: iki merkezden isinsal + halka cizgiler
                if (onCam > .5) for (int k = 0; k < 2; k++)
                {
                    float2 m = k == 0 ? _Cat.xy : _Cat.zw; float2 d = float2(IN.ilk.x, IN.ilk.y * 1.25 - IN.ilk.z * .35 + .2) - m; float r = length(d), a = atan2(d.y, d.x) * 3.3;
                    float i = floor(a), f = frac(a) - .5 - (Rnd(float2(i, floor(r * 7 + k))) - .5) * .5; float isin = smoothstep(.06 / (r * 3 + .3), 0, abs(f) * r * 1.2) ;
                    float h = r * 11 + Rnd(float2(i, k)) * 1.4; float halka = smoothstep(.09, 0, abs(frac(h) - .5)) * smoothstep(.75, .1, r);
                    catlak = max(catlak, max(isin * smoothstep(1.1, .1, r), halka));
                }
            }
            o.Albedo = lerp(_Color.rgb, 1, catlak); o.Metallic = 0; o.Smoothness = .96 - catlak * .7; o.Alpha = saturate(_Color.a + catlak * .5);
        }
        ENDCG
    }
    FallBack Off
}
