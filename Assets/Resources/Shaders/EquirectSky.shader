Shader "L7it/EquirectSky"
{
    Properties
    {
        _MainTex ("Sky (equirectangular HDR)", 2D) = "white" {}
        _Exposure ("Exposure", Float) = 1.0
        _Rotation ("Rotation (degrees)", Float) = 0.0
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

            sampler2D _MainTex;
            float _Exposure;
            float _Rotation;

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
                float rot = _Rotation * 0.0174532924;
                float cs = cos(rot), sn = sin(rot);
                float3 r = float3(d.x * cs - d.z * sn, d.y, d.x * sn + d.z * cs);
                float u = atan2(r.z, r.x) * 0.15915494 + 0.5;
                float v = asin(clamp(r.y, -1.0, 1.0)) * 0.31830989 + 0.5;
                float3 c = tex2D(_MainTex, float2(u, 1.0 - v)).rgb * _Exposure;
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
