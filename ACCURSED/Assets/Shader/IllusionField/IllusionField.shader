Shader "Accursed/IllusionField"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}

        [Header(Shockwave Ripple)]
        _RippleWidth ("Ripple Width (fraction of max radius)", Range(0.01, 0.3)) = 0.06
        _RippleStrength ("Ripple Bend Near Center (world units)", Range(0, 0.5)) = 0.15
        _RippleAmplitudeAtMax ("Amplitude At Max Radius (x)", Range(0, 1)) = 0.25
        _RippleFalloff ("Amplitude Falloff Curve (1 = linear)", Range(0.25, 4)) = 0.5
        _RippleHighlight ("Ripple Highlight", Range(0, 1)) = 0.35
        _RippleShadow ("Ripple Self Shadow", Range(0, 1)) = 0.3
        _RippleCastShadow ("Ripple Cast Shadow", Range(0, 1)) = 0.35
        _RippleCastDistance ("Cast Shadow Distance (fraction of max radius)", Range(0, 0.15)) = 0.03

        [Header(Lighting)]
        _LightDirection ("Direction Toward Light (xy)", Vector) = (-0.6, 0.8, 0, 0)
        _HighlightColor ("Highlight Color (alpha = max amount)", Color) = (1, 0.98, 0.9, 0.6)
        _ShadowColor ("Shadow Color (alpha = max amount)", Color) = (0.05, 0.04, 0.08, 0.6)

        [Header(Gravity Well)]
        _GravityStrength ("Pull Toward Center (world units)", Range(0, 1)) = 0.15

        [Header(Grayscale Area)]
        _GrayAmount ("Grayscale Amount", Range(0, 1)) = 1
        _GrayTint ("Gray Tint (white = neutral)", Color) = (1, 1, 1, 1)
        _GrayContrast ("Gray Contrast", Range(0.5, 2)) = 1.1
        _GrayLag ("Edge Lag Behind Ripple (fraction of max radius)", Range(0, 0.3)) = 0.03
        _GraySoftness ("Edge Softness Into Band (fraction of max radius)", Range(0.005, 0.4)) = 0.06

        [Header(Radial Smear Band)]
        _BandWidth ("Smear Length Outward (fraction of max radius)", Range(0.01, 0.5)) = 0.12
        _BandSoftness ("Smear Outer Softness (fraction of max radius)", Range(0.005, 0.2)) = 0.04
        _SmearAngle ("Smear Amount At Gray Edge (degrees, counterclockwise)", Range(0, 60)) = 14
        _SmearStreaks ("Streak Length Variation", Range(0, 1)) = 0.45
        _SmearStreakDetail ("Streak Count", Range(1, 30)) = 9
        _SmearDrift ("Streak Drift (radians per second)", Range(-2, 2)) = 0.15
        _ChromaStrength ("Color Split At Smear Edge (world units)", Range(0, 0.3)) = 0.08
        _ChromaShimmer ("Color Split Shimmer", Range(0, 1)) = 0.3

        [Header(Debug)]
        _DebugColor ("Max Radius Ring Color", Color) = (1, 0, 0.6, 1)
        _DebugThickness ("Max Radius Ring Thickness (fraction of max radius)", Range(0.002, 0.05)) = 0.01

        [HideInInspector] _EdgeRadius ("Edge Radius", Float) = 0.85
        [HideInInspector] _WorldRadius ("World Radius", Float) = 5
        [HideInInspector] _Radius ("Radius", Float) = 0
        [HideInInspector] _Active ("Active", Float) = 0
        [HideInInspector] _UseGravity ("Use Gravity", Float) = 1
        [HideInInspector] _UseGrayscale ("Use Grayscale", Float) = 1
        [HideInInspector] _UseChroma ("Use Chroma", Float) = 1
        [HideInInspector] _Seed ("Seed", Float) = 0
        [HideInInspector] _ShowDebug ("Show Debug", Float) = 1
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

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM

            #pragma vertex IllusionFieldVert
            #pragma fragment IllusionFieldFrag

            #include "IllusionField.hlsl"

            ENDHLSL
        }
    }
}
