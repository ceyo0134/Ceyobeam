Shader "Ceyobeam/Sehir"
{
    Properties { _MainTex ("Doku", 2D) = "white" {} _Color ("Renk", Color) = (1,1,1,1) _Puruz ("Parlaklik", Range(0,1)) = .15 _Cam ("Pencere yansimasi", Range(0,1)) = 0 _Yans ("Yerde yansima", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard addshadow nolightmap nodynlightmap nodirlightmap
        #pragma target 3.5
        #pragma multi_compile _ YANSIMA
        #pragma multi_compile_instancing
        sampler2D _MainTex; fixed4 _Color; half _Puruz, _Cam, _Yans; sampler2D _YansTex; float _YansY;
        float YR(float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 9281.7); }
        float YG(float2 p) { float2 i = floor(p), k = frac(p); k = k * k * (3 - 2 * k); return lerp(lerp(YR(i), YR(i + float2(1, 0)), k.x), lerp(YR(i + float2(0, 1)), YR(i + 1), k.x), k.y); }
        struct Input { float2 uv_MainTex; fixed4 color : COLOR; float3 worldPos; float3 worldNormal; float4 screenPos; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = t.rgb * lerp(IN.color.rgb, 1, t.a * _Cam) * _Color.rgb;
            o.Smoothness = lerp(_Puruz, .85, t.a * _Cam); o.Metallic = t.a * _Cam * .35;
            #ifdef YANSIMA
            // islak asfalt: duz zeminde aynalanan goruntu. kare hedef = kup yansima cekimi, orada atlanir
            half yer = _Yans * saturate((IN.worldNormal.y - .97) * 40) * step(abs(IN.worldPos.y - _YansY), .12) * step(1, abs(_ScreenParams.x - _ScreenParams.y));
            if (yer > .01)
            {
                float3 V = _WorldSpaceCameraPos - IN.worldPos; float uz = length(V); half f = pow(1 - saturate(V.y / uz), 4); float2 w = IN.worldPos.xz;
                half su = smoothstep(.50, .66, YG(w * .16) * .65 + YG(w * .47 + 7) * .35), dag = 1 - su; float2 uv = IN.screenPos.xy / IN.screenPos.w + (t.rg - .24) * float2(.05, .10) * (dag * .8 + .1);
                float bl = .016 * dag, mp = lerp(.6, 2.4, dag); half3 y = tex2Dlod(_YansTex, float4(uv, 0, mp)).rgb * .4 + tex2Dlod(_YansTex, float4(uv + float2(0, bl), 0, mp)).rgb * .3 + tex2Dlod(_YansTex, float4(uv - float2(0, bl), 0, mp)).rgb * .3;
                o.Albedo *= lerp(1, lerp(.82, .55, su), yer); o.Smoothness = lerp(o.Smoothness, lerp(.42, .78, su), yer); o.Emission = y * lerp(.07 + .50 * f, .24 + .62 * f, su) * yer;
            }
            #endif
        }
        ENDCG
    }
    FallBack "Diffuse"
}
