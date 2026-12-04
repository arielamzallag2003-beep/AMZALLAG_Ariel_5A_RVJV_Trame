// L'aura d'un Écho : un disque de lumière douce, toujours face à la caméra. _Pulse suit le niveau sonore de la source.
Shader "Trame/Lueur"
{
    Properties
    {
        [HDR] _Couleur ("Couleur", Color) = (0.3, 0.9, 1, 1)
        _Intensite ("Intensité", Float) = 0.5
        _Pulse ("Pulsation", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "DisableBatching" = "True" }
        Pass
        {
            Name "Lueur"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Couleur;
                float _Intensite;
                float _Pulse;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 centre = TransformObjectToWorld(float3(0, 0, 0));
                float taille = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float3 droite = UNITY_MATRIX_V[0].xyz, haut = UNITY_MATRIX_V[1].xyz;      // axes de la caméra dans le monde
                o.positionCS = TransformWorldToHClip(centre + (droite * i.positionOS.x + haut * i.positionOS.y) * taille);
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float g = saturate(exp(-dot(p, p) * 5.0) - 0.0067);
                return half4(_Couleur.rgb * (_Intensite * _Pulse * g), 1);
            }
            ENDHLSL
        }
    }
}
