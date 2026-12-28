// Role 02 - bloom on the real bright sources only. One shader, two uses: a threshold prefilter at
// low resolution, then a separable blur. Filament renders bloom at 384 px wide and so do we.
Shader "L7it/CineBloom"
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
            float _Threshold;
            float _Prefilter;
            float2 _Dir;

            half4 frag (v2f_img i) : SV_Target
            {
                if (_Prefilter > 0.5)
                {
                    float3 c = max(tex2D(_MainTex, i.uv).rgb, 0.0);
                    float lum = dot(c, float3(0.2126, 0.7152, 0.0722));
                    float k = saturate((lum - _Threshold) / max(0.001, _Threshold));
                    return half4(c * k, 1);
                }

                // separable 9-tap gaussian
                float3 sum = tex2D(_MainTex, i.uv).rgb * 0.227027;
                float2 o = _Dir * _MainTex_TexelSize.xy;
                sum += tex2D(_MainTex, i.uv + o * 1.384615).rgb * 0.316216;
                sum += tex2D(_MainTex, i.uv - o * 1.384615).rgb * 0.316216;
                sum += tex2D(_MainTex, i.uv + o * 3.230769).rgb * 0.070270;
                sum += tex2D(_MainTex, i.uv - o * 3.230769).rgb * 0.070270;
                return half4(sum, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
