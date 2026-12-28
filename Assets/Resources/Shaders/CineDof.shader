// Role 02 - the lens. A small disc blur; the composite decides per pixel how much of it to take,
// from the distance to the focus plane. Photo mode only, so the street you walk is always sharp.
Shader "L7it/CineDof"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Radius;

            half4 frag (v2f_img i) : SV_Target
            {
                float3 sum = tex2D(_MainTex, i.uv).rgb;
                float total = 1.0;

                [unroll]
                for (int k = 0; k < 12; k++)
                {
                    float a = (float)k * 2.39996323;
                    float r = sqrt((k + 0.5) / 12.0) * _Radius;
                    float2 off = float2(cos(a), sin(a)) * r * _MainTex_TexelSize.xy;
                    sum += tex2D(_MainTex, i.uv + off).rgb;
                    total += 1.0;
                }

                return half4(sum / total, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
