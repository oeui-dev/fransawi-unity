// World-space triplanar-ish UVs: texel density stays constant whatever the object scale,
// so every wall, kerb and box can share one material and still batch.
Shader "L7it/WorldUV"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Scale ("Repeats per metre", Float) = 0.4
        _BumpScale ("Normal strength", Float) = 1.0
        _Glossiness ("Smoothness", Range(0,1)) = 0.15
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _Grime ("Grime", Range(0,1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        fixed4 _Color;
        float _Scale, _BumpScale, _Glossiness, _Metallic, _Grime;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 lp = mul(unity_WorldToObject, float4(IN.worldPos, 1.0)).xyz;
            float3 n = abs(normalize(IN.worldNormal));
            float2 uv;
            if (n.y >= n.x && n.y >= n.z)      uv = lp.xz;
            else if (n.x >= n.z)               uv = lp.zy;
            else                               uv = lp.xy;
            uv *= _Scale;

            fixed4 c = tex2D(_MainTex, uv);
            fixed3 tint = c.rgb * _Color.rgb;

            // dirt collects near the ground
            float dirt = saturate(1.0 - (IN.worldPos.y - 0.1) * 0.55) * _Grime;
            tint = lerp(tint, tint * 0.62 + fixed3(0.06, 0.055, 0.05), dirt);

            o.Albedo = tint;
            o.Normal = UnpackNormal(tex2D(_BumpMap, uv)) * _BumpScale;
            o.Normal = normalize(o.Normal);
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness * (1.0 - dirt * 0.5);
            o.Alpha = 1.0;
        }
        ENDCG
    }
    Fallback "Standard"
}
