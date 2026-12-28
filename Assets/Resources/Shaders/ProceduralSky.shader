// Role 02 - the sky the build can always fall back on. The HDRI the pipeline downloads may or may
// not be there; this is committed code, so there is always a sky, always with the sun in it, and
// always in the same place as the directional light.
Shader "L7it/ProceduralSky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.22, 0.42, 0.70, 1)
        _Horizon ("Horizon", Color) = (0.86, 0.82, 0.76, 1)
        _SunDir ("Sun direction", Vector) = (0, 0.3, 1, 0)
        _SunColor ("Sun colour", Color) = (1, 0.90, 0.72, 1)
        _SunGlow ("Sun glow", Float) = 0.55
        _Haze ("Horizon haze", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Zenith;
            float4 _Horizon;
            float4 _SunDir;
            float4 _SunColor;
            float _SunGlow;
            float _Haze;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);

                float3 c = lerp(_Horizon.rgb, _Zenith.rgb, pow(up, 0.55));
                // the haze band that makes a low sun read as low
                c = lerp(c, _Horizon.rgb, pow(saturate(1.0 - up), 7.0) * _Haze);

                float3 sd = normalize(_SunDir.xyz);
                float cosA = saturate(dot(d, sd));
                c += _SunColor.rgb * pow(cosA, 10.0) * _SunGlow;
                c += _SunColor.rgb * pow(cosA, 1400.0) * 9.0;

                return float4(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
