// Role 02 - the look. One pass: exposure, contact occlusion, light in the air, the lens, a filmic
// shoulder, a split grade (cool shade, warm light), contrast, saturation, vignette and grain.
// Grading happens in display space and is converted back, so the result is the same whatever the
// pipeline does after.
Shader "L7it/CinePost"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
        _AOTex ("Occlusion", 2D) = "white" {}
        _ShaftTex ("Shafts", 2D) = "black" {}
        _DofTex ("Lens", 2D) = "black" {}
        _BloomTex ("Bloom", 2D) = "black" {}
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
            sampler2D _AOTex;
            sampler2D _ShaftTex;
            sampler2D _DofTex;
            sampler2D _BloomTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _MainTex_TexelSize;

            float _Exposure;
            float _Shoulder;
            float _Contrast;
            float _Saturation;
            float _Vignette;
            float _Grain;
            float _Fade;
            float _AOAmount;
            float _ShaftAmount;
            float _DofAmount;
            float _BloomAmount;
            float _Focus;
            float _FocusRange;
            float4 _ShadowTint;
            float4 _HighTint;
            float _Lift;          // film black: nothing sits at zero
            float4 _MidWarm;      // the warm push that lands on the mids, not the highlights
            float _MidWarmAmount;
            float _HighDesat;     // 0 = highlights keep their colour, 1 = highlights go to their own luma

            // Narkowicz's ACES fit: cheap, stable, and it rolls the sky off instead of clipping it.
            float3 Tonemap(float3 x)
            {
                float a = 2.51, b = 0.03, c = 2.43, d = 0.59, e = 0.14;
                return saturate((x * (a * x + b)) / (x * (c * x + d) + e));
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            half4 frag (v2f_img i) : SV_Target
            {
                float3 lin = max(tex2D(_MainTex, i.uv).rgb, 0.0) * _Exposure;

                // contact occlusion, multiplied in linear before the shoulder
                // FLOORED at 0.60: occlusion may darken a surface by at most 40%. Measured on the
                // combined build, the AO pass returned 0 over 45-95% of the frame - a road seen at a
                // grazing angle has a depth-derived normal that puts every sample behind its own plane,
                // so occ came back at the maximum and the whole surface went to black. A contact shadow
                // is worth 40% of the light; it is never worth the picture.
                float ao = max(tex2D(_AOTex, i.uv).r, 0.60);
                lin *= lerp(1.0, ao, _AOAmount);

                // light in the air
                if (_ShaftAmount > 0.0) lin += tex2D(_ShaftTex, i.uv).rgb * _ShaftAmount;

                // bloom, only where the scene is genuinely bright
                if (_BloomAmount > 0.0) lin += tex2D(_BloomTex, i.uv).rgb * _BloomAmount;

                // the lens: only photo mode asks for this
                if (_DofAmount > 0.0)
                {
                    float z = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv));
                    float coc = saturate(abs(z - _Focus) / max(1.0, _FocusRange)) * _DofAmount;
                    float3 lens = max(tex2D(_DofTex, i.uv).rgb, 0.0) * _Exposure;
                    lin = lerp(lin, lens, saturate(coc));
                }

                // The curve belongs in LINEAR light. Running it on gamma-encoded values compresses
                // the wrong range: it lifts the blacks and clips the highlights, which is exactly
                // the pale, washed frame this used to produce.
                float3 c = Tonemap(lin * _Shoulder);

                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif

                // The film black is applied once, at the end of the grade, as a lift and not a clamp.
                // It used to be done here with a smoothstep, which compressed everything under 0.45
                // toward the same value before the contrast ever saw it. See where it lands below.
                float3 film = float3(_Lift, _Lift, _Lift);

                // Split grade: shade leans cool, the lit side leans warm. This is the single
                // change that stops the frame reading as grey.
                float luma = dot(c, float3(0.2126, 0.7152, 0.0722));
                float3 tint = lerp(_ShadowTint.rgb, _HighTint.rgb, saturate(luma * 1.7));
                c *= tint;

                // Warm the mids: peaks at luma 0.5, fades to nothing in the shade and the highlights.
                float mid = 1.0 - saturate(abs(luma * 2.0 - 1.0));
                c *= lerp(float3(1.0, 1.0, 1.0), _MidWarm.rgb, mid * _MidWarmAmount);

                c = saturate((c - 0.5) * _Contrast + 0.5);

                luma = dot(c, float3(0.2126, 0.7152, 0.0722));
                c = lerp(luma.xxx, c, _Saturation);

                // A bright source desaturates toward white as it approaches the top of the range. Without
                // this a sodium lamp stays saturated orange to its core and the pool reads as paint.
                float hi = saturate((luma - 0.70) / 0.30);
                float3 hl = dot(c, float3(0.2126, 0.7152, 0.0722)).xxx;
                c = lerp(c, hl, hi * _HighDesat);

                // The film black is a lift, not a clamp: c = film + (1 - film) * c maps black to film,
                // leaves white at 1 and pins nothing. The toe lerp that used to sit at the top of this
                // block compressed every value under 0.45 toward film, so by the time the contrast at
                // 1.18 ran, the whole shade was one number, and max(c, film) then held 70% of the
                // shopfront strip at exactly 0.08. That is why that strip showed no hue and no
                // modelling: it was not dark, it was constant. A lift keeps the ordering, so the
                // shade's own differences survive and the black point becomes a choice rather than
                // a side effect of the contrast pivot.
                c = film + (1.0 - film) * c;

                float2 d = i.uv - 0.5;
                d.x *= 1.05;
                float v = saturate(1.0 - dot(d, d) * _Vignette * 3.0);
                c *= lerp(1.0, v, 0.9);

                float g = Hash(i.uv * _ScreenParams.xy + frac(_Time.y) * 61.0) - 0.5;
                c += g * _Grain;

                c = saturate(c) * _Fade;

                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif

                return half4(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
