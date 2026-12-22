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
        #include "AracEsnek.cginc"
        fixed4 _Color; float4 _Cat;
        struct Input { float3 ilk; float durum; float hasar; };
        void vert(inout appdata_esnek v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); o.ilk = v.vertex.xyz;
            float s = _Durum[(int)(v.texcoord.z + .5)];
            o.hasar = Esnet(v.vertex.xyz, v.normal, v.texcoord1, v.texcoord2); o.durum = s;
            if (s > 1.5) v.vertex.xyz = float3(0, -9999, 0);     // kirilan cam yok olur, yerine kiriklar sacilir
        }
        float Rnd(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half catlak = 0;
            if (IN.durum > .5)
            {   // orumcek agi catlak: iki merkezden isinsal + halka cizgiler
                for (int k = 0; k < 2; k++)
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
