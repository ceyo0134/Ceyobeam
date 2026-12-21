Shader "Ceyobeam/Sehir"
{
    Properties { _MainTex ("Doku", 2D) = "white" {} _Color ("Renk", Color) = (1,1,1,1) _Puruz ("Parlaklik", Range(0,1)) = .15 _Cam ("Pencere yansimasi", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard addshadow nolightmap nodynlightmap nodirlightmap
        #pragma target 3.0
        #pragma multi_compile_instancing
        sampler2D _MainTex; fixed4 _Color; half _Puruz, _Cam;
        struct Input { float2 uv_MainTex; fixed4 color : COLOR; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = t.rgb * lerp(IN.color.rgb, 1, t.a * _Cam) * _Color.rgb;
            o.Smoothness = lerp(_Puruz, .85, t.a * _Cam); o.Metallic = t.a * _Cam * .35;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
