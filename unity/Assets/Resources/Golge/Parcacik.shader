Shader "Ceyobeam/Parcacik"
{
    Properties { _MainTex ("Doku", 2D) = "white" {} _Ek ("Toplamsal", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex; half _Ek;
            struct a { float4 v : POSITION; fixed4 c : COLOR; float2 uv : TEXCOORD0; };
            struct f { float4 p : SV_POSITION; fixed4 c : COLOR; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };
            f vert(a i) { f o; o.p = UnityObjectToClipPos(i.v); o.c = i.c; o.uv = i.uv; UNITY_TRANSFER_FOG(o, o.p); return o; }
            fixed4 frag(f i) : SV_Target { fixed4 t = tex2D(_MainTex, i.uv) * i.c; UNITY_APPLY_FOG(i.fogCoord, t); t.rgb *= t.a; t.a *= 1 - _Ek; return t; }
            ENDCG
        }
    }
}
