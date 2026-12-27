Shader "Ceyobeam/MotorSaydam"
{
    Properties { _Color ("Renk", Color) = (1,1,1,.14) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #pragma target 3.5
            #include "MotorEzik.cginc"
            fixed4 _Color;
            struct v2f { float4 p : SV_POSITION; half k : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz, n = UnityObjectToWorldNormal(v.normal); MotorEz(w, n); o.p = mul(UNITY_MATRIX_VP, float4(w, 1)); o.k = 1 - abs(dot(n, normalize(_WorldSpaceCameraPos - w))); return o; }
            fixed4 frag(v2f i) : SV_Target { fixed4 c = _Color; c.a *= .45 + 1.6 * i.k * i.k; return c; }
            ENDCG
        }
    }
    FallBack Off
}
