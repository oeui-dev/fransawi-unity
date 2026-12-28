// Role 02 - light in the air. A radial pass toward the sun: the bright sky is smeared along the
// line to the sun and only where the depth says sky, so the shafts come off the rooftops instead
// of off the buildings in front of the camera. Half resolution, twelve taps.
Shader "L7it/CineShafts"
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
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            float4 _SunScreen;     // xy uv, z visible, w intensity
            float _Length;
            float _Threshold;
            float _Decay;
            float _SkyStart;
            float _SkyEnd;

            half4 frag (v2f_img i) : SV_Target
            {
                if (_SunScreen.z < 0.5) return half4(0, 0, 0, 1);

                float2 delta = (_SunScreen.xy - i.uv) * _Length / 12.0;
                float2 cur = i.uv;
                float3 sum = float3(0, 0, 0);
                float w = 1.0;

                [unroll]
                for (int k = 0; k < 12; k++)
                {
                    cur += delta;
                    float3 s = tex2D(_MainTex, cur).rgb;
                    float lum = max(s.r, max(s.g, s.b));
                    float bright = saturate((lum - _Threshold) / max(0.001, _Threshold));
                    float d = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, cur));
                    float sky = saturate((d - _SkyStart) / max(1.0, _SkyEnd - _SkyStart));
                    sum += s * bright * sky * w;
                    w *= _Decay;
                }

                sum /= 12.0;

                float2 d2 = i.uv - 0.5;
                float falloff = saturate(1.0 - dot(d2, d2) * 1.1);
                return half4(sum * _SunScreen.w * falloff, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
