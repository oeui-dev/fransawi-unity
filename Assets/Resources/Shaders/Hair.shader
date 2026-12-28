// Hair for the cast: the pack's own hair meshes, with a highlight that runs across the strand
// direction instead of sitting in a round dot.
//
// Anisotropy here is the cheap approximation: the tangent is taken across the surface, and the
// specular is a band that follows it (the Kajiya-Kay idea, without the per-strand geometry we
// do not have). The two-lobe trick - one tight, one broad and offset - is what makes hair read
// as hair rather than as a painted helmet.
Shader "L7it/Hair"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.24
        _Shift ("Highlight shift", Range(-1,1)) = 0.12
        _Aniso ("Anisotropy width", Range(1,80)) = 26
        _RimStrength ("Rim", Range(0,1)) = 0.07
        _SpecScale ("Highlight strength", Range(0,1)) = 1.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 310

        CGPROGRAM
        #pragma surface surf L7itHair fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        fixed4 _Color;
        float _Smoothness, _Shift, _Aniso, _RimStrength, _SpecScale;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            o.Gloss = _Smoothness;
            o.Specular = 0.5;
            o.Alpha = 1.0;
        }

        half4 LightingL7itHair (SurfaceOutput s, half3 viewDir, UnityGI gi)
        {
            half3 L = gi.light.dir;
            half3 N = s.Normal;

            // the strand direction, approximated across the surface
            half3 T = normalize(cross(N, half3(0.0, 1.0, 0.0)) + half3(0.0001, 0.0, 0.0));
            half3 h = normalize(L + viewDir);
            half3 shifted = normalize(h + N * _Shift);

            half NdotL = saturate(dot(N, L));
            half3 diffuse = s.Albedo * gi.light.color * (0.35 + 0.65 * NdotL);

            // two lobes: the tight strand highlight and a broader sheen
            half a1 = pow(saturate(1.0 - abs(dot(T, shifted))), _Aniso);
            half a2 = pow(saturate(1.0 - abs(dot(T, shifted))), _Aniso * 0.25) * 0.35;
            half3 spec = gi.light.color * (a1 * 0.30 + a2 * 0.10) * s.Gloss * _SpecScale;

            half rim = pow(1.0 - saturate(dot(N, viewDir)), 3.0) * _RimStrength;

            half4 c;
            c.rgb = diffuse + spec + s.Albedo * rim + s.Albedo * gi.indirect.diffuse;
            c.a = 1.0;
            return c;
        }

        inline void LightingL7itHair_GI (SurfaceOutput s, UnityGIInput data, inout UnityGI gi)
        {
            gi = UnityGlobalIllumination(data, 1.0, s.Normal);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
