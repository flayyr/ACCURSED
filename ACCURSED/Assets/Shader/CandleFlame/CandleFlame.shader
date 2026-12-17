Shader "Accursed/CandleFlame"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}

        [Header(Flame)]
        _FlameBase ("Wick Height In Quad", Range(0, 0.6)) = 0.28
        _Brightness ("Brightness", Range(0, 4)) = 1.2
        [Toggle] _ClipInner ("Keep Inner Layers Inside Outer", Float) = 1

        [Header(Ink Outline)]
        _OutlineColor ("Outline Color (alpha = amount)", Color) = (0.12, 0.04, 0.02, 0.7)
        _OutlineWidth ("Outline Width", Range(0, 1)) = 0.12
        _OutlineTaper ("Outline Thin Toward Tip", Range(0, 1)) = 0.3

        [Header(Outer)]
        _OuterColor ("Color (alpha = opacity)", Color) = (0.85, 0.25, 0.08, 1)
        [IntRange] _OuterTips ("Tips Across", Range(1, 8)) = 1
        _OuterSpread ("Tip Spread", Range(0, 0.9)) = 0.0
        _OuterWidth ("Tongue Half Width", Range(0.005, 0.3)) = 0.085
        _OuterHeight ("Height", Range(0.02, 0.8)) = 0.42
        _OuterYOffset ("Base Offset", Range(-0.3, 0.3)) = 0.0
        _OuterCenterBias ("Taller In Center", Range(0, 1)) = 0.3
        _OuterFan ("Fan Outward", Range(-1, 1)) = 0.0
        _OuterRoundness ("Base Roundness", Range(0.05, 1)) = 0.35
        _OuterTipSharpness ("Tip Sharpness", Range(0.3, 3)) = 1.1
        _OuterSoftness ("Edge Softness", Range(0.01, 0.5)) = 0.1
        _OuterFlicker ("Height Flicker", Range(0, 0.6)) = 0.14
        _OuterFlickerSpeed ("Flicker Speed", Range(0, 20)) = 7
        _OuterSway ("Sway", Range(0, 2)) = 0.6
        _OuterSwaySpeed ("Sway Speed", Range(0, 10)) = 2.2
        _OuterLick ("Edge Licks", Range(0, 0.6)) = 0.22
        _OuterLickSpeed ("Lick Speed", Range(0, 10)) = 4

        [Header(Mid)]
        _MidColor ("Color (alpha = opacity)", Color) = (1, 0.62, 0.18, 1)
        [IntRange] _MidTips ("Tips Across", Range(1, 8)) = 1
        _MidSpread ("Tip Spread", Range(0, 0.9)) = 0.0
        _MidWidth ("Tongue Half Width", Range(0.005, 0.3)) = 0.06
        _MidHeight ("Height", Range(0.02, 0.8)) = 0.32
        _MidYOffset ("Base Offset", Range(-0.3, 0.3)) = -0.01
        _MidCenterBias ("Taller In Center", Range(0, 1)) = 0.3
        _MidFan ("Fan Outward", Range(-1, 1)) = 0.0
        _MidRoundness ("Base Roundness", Range(0.05, 1)) = 0.35
        _MidTipSharpness ("Tip Sharpness", Range(0.3, 3)) = 1.2
        _MidSoftness ("Edge Softness", Range(0.01, 0.5)) = 0.12
        _MidFlicker ("Height Flicker", Range(0, 0.6)) = 0.16
        _MidFlickerSpeed ("Flicker Speed", Range(0, 20)) = 8
        _MidSway ("Sway", Range(0, 2)) = 0.5
        _MidSwaySpeed ("Sway Speed", Range(0, 10)) = 2.6
        _MidLick ("Edge Licks", Range(0, 0.6)) = 0.18
        _MidLickSpeed ("Lick Speed", Range(0, 10)) = 5

        [Header(Core)]
        _CoreColor ("Color (alpha = opacity)", Color) = (1, 0.95, 0.8, 1)
        [IntRange] _CoreTips ("Tips Across", Range(1, 8)) = 1
        _CoreSpread ("Tip Spread", Range(0, 0.9)) = 0.0
        _CoreWidth ("Tongue Half Width", Range(0.005, 0.3)) = 0.034
        _CoreHeight ("Height", Range(0.02, 0.8)) = 0.2
        _CoreYOffset ("Base Offset", Range(-0.3, 0.3)) = -0.025
        _CoreCenterBias ("Taller In Center", Range(0, 1)) = 0.3
        _CoreFan ("Fan Outward", Range(-1, 1)) = 0.0
        _CoreRoundness ("Base Roundness", Range(0.05, 1)) = 0.4
        _CoreTipSharpness ("Tip Sharpness", Range(0.3, 3)) = 1.4
        _CoreSoftness ("Edge Softness", Range(0.01, 0.5)) = 0.15
        _CoreFlicker ("Height Flicker", Range(0, 0.6)) = 0.2
        _CoreFlickerSpeed ("Flicker Speed", Range(0, 20)) = 9
        _CoreSway ("Sway", Range(0, 2)) = 0.35
        _CoreSwaySpeed ("Sway Speed", Range(0, 10)) = 3
        _CoreLick ("Edge Licks", Range(0, 0.6)) = 0.1
        _CoreLickSpeed ("Lick Speed", Range(0, 10)) = 6

        [HideInInspector] _Seed ("Seed", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _FlameBase;
                float _Brightness;
                float _ClipInner;
                float4 _OutlineColor;
                float _OutlineWidth;
                float _OutlineTaper;
                float4 _OuterColor;
                float _OuterTips;
                float _OuterSpread;
                float _OuterWidth;
                float _OuterHeight;
                float _OuterYOffset;
                float _OuterCenterBias;
                float _OuterFan;
                float _OuterRoundness;
                float _OuterTipSharpness;
                float _OuterSoftness;
                float _OuterFlicker;
                float _OuterFlickerSpeed;
                float _OuterSway;
                float _OuterSwaySpeed;
                float _OuterLick;
                float _OuterLickSpeed;
                float4 _MidColor;
                float _MidTips;
                float _MidSpread;
                float _MidWidth;
                float _MidHeight;
                float _MidYOffset;
                float _MidCenterBias;
                float _MidFan;
                float _MidRoundness;
                float _MidTipSharpness;
                float _MidSoftness;
                float _MidFlicker;
                float _MidFlickerSpeed;
                float _MidSway;
                float _MidSwaySpeed;
                float _MidLick;
                float _MidLickSpeed;
                float4 _CoreColor;
                float _CoreTips;
                float _CoreSpread;
                float _CoreWidth;
                float _CoreHeight;
                float _CoreYOffset;
                float _CoreCenterBias;
                float _CoreFan;
                float _CoreRoundness;
                float _CoreTipSharpness;
                float _CoreSoftness;
                float _CoreFlicker;
                float _CoreFlickerSpeed;
                float _CoreSway;
                float _CoreSwaySpeed;
                float _CoreLick;
                float _CoreLickSpeed;
                float _Seed;
            CBUFFER_END

            #include "CF_Layer.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            FlameLayer OuterLayer()
            {
                FlameLayer layer;
                layer.tips = _OuterTips;
                layer.spread = _OuterSpread;
                layer.width = _OuterWidth;
                layer.height = _OuterHeight;
                layer.yOffset = _OuterYOffset;
                layer.centerBias = _OuterCenterBias;
                layer.fan = _OuterFan;
                layer.roundness = _OuterRoundness;
                layer.tipSharpness = _OuterTipSharpness;
                layer.softness = _OuterSoftness;
                layer.flicker = _OuterFlicker;
                layer.flickerSpeed = _OuterFlickerSpeed;
                layer.sway = _OuterSway;
                layer.swaySpeed = _OuterSwaySpeed;
                layer.lick = _OuterLick;
                layer.lickSpeed = _OuterLickSpeed;
                return layer;
            }

            FlameLayer MidLayer()
            {
                FlameLayer layer;
                layer.tips = _MidTips;
                layer.spread = _MidSpread;
                layer.width = _MidWidth;
                layer.height = _MidHeight;
                layer.yOffset = _MidYOffset;
                layer.centerBias = _MidCenterBias;
                layer.fan = _MidFan;
                layer.roundness = _MidRoundness;
                layer.tipSharpness = _MidTipSharpness;
                layer.softness = _MidSoftness;
                layer.flicker = _MidFlicker;
                layer.flickerSpeed = _MidFlickerSpeed;
                layer.sway = _MidSway;
                layer.swaySpeed = _MidSwaySpeed;
                layer.lick = _MidLick;
                layer.lickSpeed = _MidLickSpeed;
                return layer;
            }

            FlameLayer CoreLayer()
            {
                FlameLayer layer;
                layer.tips = _CoreTips;
                layer.spread = _CoreSpread;
                layer.width = _CoreWidth;
                layer.height = _CoreHeight;
                layer.yOffset = _CoreYOffset;
                layer.centerBias = _CoreCenterBias;
                layer.fan = _CoreFan;
                layer.roundness = _CoreRoundness;
                layer.tipSharpness = _CoreTipSharpness;
                layer.softness = _CoreSoftness;
                layer.flicker = _CoreFlicker;
                layer.flickerSpeed = _CoreFlickerSpeed;
                layer.sway = _CoreSway;
                layer.swaySpeed = _CoreSwaySpeed;
                layer.lick = _CoreLick;
                layer.lickSpeed = _CoreLickSpeed;
                return layer;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float seed = _Seed * 17.31;

                FlameLayer outerLayer = OuterLayer();
                float outerEdge;
                float midEdge;
                float coreEdge;
                float outer = CF_LayerCoverage(input.uv, outerLayer, _FlameBase, t, seed, _OutlineTaper, outerEdge);
                float mid = CF_LayerCoverage(input.uv, MidLayer(), _FlameBase, t, seed + 101.3, 0.0, midEdge);
                float core = CF_LayerCoverage(input.uv, CoreLayer(), _FlameBase, t, seed + 211.7, 0.0, coreEdge);

                mid *= lerp(1.0, outer, _ClipInner);
                core *= lerp(1.0, mid, _ClipInner);

                outer *= _OuterColor.a;
                mid *= _MidColor.a;
                core *= _CoreColor.a;

                float body = max(outer, max(mid, core));
                half3 color = _OuterColor.rgb;
                color = lerp(color, _MidColor.rgb, mid);
                color = lerp(color, _CoreColor.rgb, core);
                color *= _Brightness;

                float outlineWidth = _OutlineWidth * outerLayer.width;
                float outline = CF_Outline(outerEdge, outlineWidth, outerLayer.softness * outlineWidth * 0.5) * (1.0 - body) * _OutlineColor.a;

                float alpha = saturate(body + outline) * input.color.a;
                half3 rgb = (color * input.color.rgb * body + _OutlineColor.rgb * outline) * input.color.a;
                return half4(rgb, alpha);
            }

            ENDHLSL
        }
    }
}
