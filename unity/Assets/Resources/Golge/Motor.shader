Shader "Ceyobeam/Motor"
{
    Properties { _Color ("Renk", Color) = (1,1,1,1) _Metal ("Metal", Range(0,1)) = 0 _Puruz ("Parlaklik", Range(0,1)) = .5 _Isima ("Isima", Color) = (0,0,0,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard vertex:vert nolightmap nodynlightmap nodirlightmap nolppv
        #pragma target 3.5
        #include "MotorEzik.cginc"
        fixed4 _Color; half4 _Isima; half _Metal, _Puruz;
        struct Input { float3 worldPos; };
        void vert(inout appdata_base v) { float3 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz, n = UnityObjectToWorldNormal(v.normal); MotorEz(w, n); v.vertex.xyz = mul(unity_WorldToObject, float4(w, 1)).xyz; v.normal = normalize(mul((float3x3)unity_WorldToObject, n)); }
        void surf(Input IN, inout SurfaceOutputStandard o) { o.Albedo = _Color.rgb; o.Metallic = _Metal; o.Smoothness = _Puruz; o.Emission = _Isima.rgb + _Color.rgb * .06; }
        ENDCG
    }
    FallBack Off
}
