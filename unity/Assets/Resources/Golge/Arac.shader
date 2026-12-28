Shader "Ceyobeam/Arac"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _MainTex ("Doku", 2D) = "white" {}
        _Metal ("Metal", Range(0,1)) = 0
        _Puruz ("Parlaklik", Range(0,1)) = .5
        _Ic ("Ic yuz rengi", Color) = (.05,.05,.055,1)
        _Isima ("Isima", Color) = (0,0,0,1)
        _Boya ("Boya mi", Float) = 0
        _Cift ("Iki yuzu de on say", Float) = 0
        _Kes ("Saydam kesme", Float) = .5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard vertex:vert addshadow nolightmap nodynlightmap nodirlightmap nolppv
        #pragma target 3.5
        #pragma multi_compile _ FILM
        #pragma multi_compile_local _ KESIK
        #pragma multi_compile _ YANSIMA
        #include "AracEsnek.cginc"
        sampler2D _MainTex; fixed4 _Color, _Ic, _Isima; half _Metal, _Puruz, _Boya, _Cift, _Kes;
        struct Input { float2 dk; float2 hasar; float2 kirik; float3 ilk; float yon; float3 worldPos; float3 worldNormal; };
        void vert(inout appdata_esnek v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.dk = v.texcoord.xy; o.ilk = v.vertex.xyz;
            
            #ifdef FILM
            int fk = FilmSira(v.texcoord.w); FilmOnce(fk, v.vertex.xyz, v.normal);
            #endif
            float cz, yr; float d = Esnet(v.vertex.xyz, v.normal, v.texcoord1, v.texcoord2, cz, yr);
            #ifdef FILM
            FilmSonra(fk, v.vertex.xyz);
            #endif
           
            // VFACE bazi telefon suruculerinde ters: yon bilgisini normalden kendimiz buluyoruz
            float3 wp = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz, wn = mul((float3x3)unity_ObjectToWorld, v.normal); o.yon = dot(wn, normalize(_WorldSpaceCameraPos - wp));
            if (_Cift > .5 && o.yon < 0) { v.normal = -v.normal; o.yon = -o.yon; }     // mod modellerinde normaller ters olabilir
            o.hasar = float2(d, cz); o.kirik = float2(_Durum[(int)(v.texcoord.z + .5)], yr);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.dk) * _Color;
            #ifdef KESIK
            clip(min(c.a - _Kes, abs(IN.kirik.y) - .97));     // saydam desen + ikiye ayrilan govdenin yirtik kenari
            #endif
            half arka = saturate(-IN.yon * 9 - .9);
            // boyasi sokulen yerler: ezilmenin yogun oldugu noktalarda sac gorunur
            float3 q = IN.ilk * 31; half g = sin(q.x + 3 * sin(q.y * .7)) * sin(q.z * 1.3 + 2 * sin(q.x * .5)) * .5 + .5;
            half soy = _Boya * smoothstep(.55, .75, g * saturate(IN.hasar.x * 9)) ;
            // surtunen yer: suruklenme yonunde uzun cizikler, derinlestikce ciplak metal
            half cs = sin(IN.ilk.y * 260 + 5 * sin(IN.ilk.z * 9)) * .5 + .5, ck = sin(IN.ilk.y * 71 + 2 * sin(IN.ilk.z * 4 + IN.ilk.x * 6)) * .5 + .5;
            half ciz = _Boya * smoothstep(.42, .62, (cs * .55 + ck * .45) * .55 + IN.hasar.y * .75) * saturate(IN.hasar.y * 5); soy = max(soy, ciz);
            c.rgb = lerp(c.rgb, fixed3(.30, .30, .32), soy);
            half kir = step(1.5, IN.kirik.x);
            c.rgb = lerp(c.rgb, c.rgb * .06, kir);
            o.Albedo = lerp(c.rgb, _Ic.rgb, arka * _Boya);
            o.Metallic = lerp(_Metal, .55, soy) * (1 - arka * _Boya);
            o.Smoothness = lerp(_Puruz, .35, max(soy, kir)) * (1 - .8 * arka * _Boya) * (1 - .35 * saturate(IN.hasar.x * 6) * _Boya);
            fixed3 td = tex2D(_MainTex, IN.dk).rgb; o.Emission = _Isima.rgb * td * td * (1 - kir);
            #ifdef YANSIMA
            // boyanin ustundeki cila: cevreyi keskin yansitir, bakis egildikce guclenir
            half cila = _Boya * (1 - arka) * (1 - soy) * (1 - kir);
            if (cila > .01)
            {
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos), N = normalize(IN.worldNormal); half nv = saturate(dot(N, V)), F = .055 + .945 * pow(1 - nv, 5);
                half4 e = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflect(-V, N), .4); o.Emission += min(DecodeHDR(e, unity_SpecCube0_HDR), 4) * F * cila;
                o.Metallic = lerp(o.Metallic, max(o.Metallic, .5), cila); o.Smoothness = lerp(o.Smoothness, max(o.Smoothness, .8), cila); o.Albedo *= lerp(1, 1.25, cila);
            }
            #endif
        }
        ENDCG
    }
    FallBack Off
}
