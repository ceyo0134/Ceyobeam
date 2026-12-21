Shader "Ceyobeam/Gok"
{
    Properties { _Ust ("Ust", Color) = (.16,.36,.68,1) _Ufuk ("Ufuk", Color) = (.72,.80,.88,1) _Alt ("Alt", Color) = (.36,.38,.38,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Ust, _Ufuk, _Alt;
            struct f { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            f vert(float4 v : POSITION) { f o; o.p = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float R(float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 9281.7); }
            float G(float2 p) { float2 i = floor(p), k = frac(p); k = k * k * (3 - 2 * k); return lerp(lerp(R(i), R(i + float2(1, 0)), k.x), lerp(R(i + float2(0, 1)), R(i + 1), k.x), k.y); }
            fixed4 frag(f i) : SV_Target
            {
                float3 d = normalize(i.d); float y = d.y;
                float3 c = y > 0 ? lerp(_Ufuk.rgb, _Ust.rgb, pow(saturate(y), .55)) : lerp(_Ufuk.rgb, _Alt.rgb, saturate(-y * 6));
                if (y > .02) { float2 u = d.xz / (y + .12) * 1.6; float b = G(u) * .5 + G(u * 2.1 + 3) * .3 + G(u * 4.3 + 7) * .2; c = lerp(c, 1, smoothstep(.52, .82, b) * saturate(y * 5) * .75); }
                float s = saturate(dot(d, _WorldSpaceLightPos0.xyz)); c += float3(1, .9, .7) * (pow(s, 900) * 6 + pow(s, 12) * .12);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
