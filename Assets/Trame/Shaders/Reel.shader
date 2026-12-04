// Le réel, vu par le virtuel : à poser sur un volume qui a la forme d'une chose réelle (la table, une boîte posée près du marqueur).
// On ne voit pas ce volume, on voit l'image de la caméra. Mais :
//  - il écrit dans le tampon de profondeur : un objet virtuel qui passe derrière lui est caché (le réel masque le virtuel) ;
//  - il reçoit les ombres : là où un objet virtuel lui fait de l'ombre, l'image de la caméra est assombrie (le virtuel fait de l'ombre au réel) ;
//  - il porte des ombres (passe ShadowCaster) : la boîte réelle fait de l'ombre aux objets virtuels.
// Dessiné avant tous les objets virtuels (file Geometry-5), juste après l'image de la caméra (Geometry-11).
Shader "Trame/Reel"
{
    Properties
    {
        _Force ("Force de l'ombre reçue", Range(0, 1)) = 0.55
        _Bord ("Fondu vers le bord (0 = aucun)", Range(0, 0.5)) = 0
        [Toggle] _Profondeur ("Cache le virtuel situé derrière (écrit la profondeur)", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-5" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Reel"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_Profondeur]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Force;
                float _Bord;
                float _Profondeur;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half eclaire = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.positionWS));
                float2 c = abs(i.uv - 0.5);
                float bord = _Bord > 0.0 ? 1.0 - smoothstep(0.5 - _Bord, 0.5, max(c.x, c.y)) : 1.0;
                return half4(0, 0, 0, (1.0 - eclaire) * _Force * bord);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            float4 vert(Attributes i) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
            #else
                float3 l = _LightDirection;
            #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite [_Profondeur]
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
