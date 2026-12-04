// Les signes lumineux de la scène avec RA, dessinés par-dessus l'image de la caméra (mélange additif) sur un simple carré :
//   _Forme = 0 : un cadre autour d'un marqueur reconnu (on voit tout de suite quel marqueur est suivi) ;
//   _Forme = 1 : des ondes qui s'élargissent sur la table, sous une source sonore, au rythme du son qu'elle émet (_Pulse).
Shader "Trame/Signe"
{
    Properties
    {
        [HDR] _Couleur ("Couleur", Color) = (0.3, 0.9, 1, 1)
        _Intensite ("Intensité", Float) = 1
        _Forme ("Forme (0 : cadre, 1 : ondes)", Float) = 0
        _Pulse ("Pulsation", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Signe"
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
                float _Forme;
                float _Pulse;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.uv = i.uv * 2.0 - 1.0; return o; }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y, a;
                if (_Forme < 0.5)
                {
                    float2 q = abs(i.uv); float m = max(q.x, q.y);
                    float trait = smoothstep(0.84, 0.88, m) * (1.0 - smoothstep(0.94, 0.99, m));
                    float coin = smoothstep(0.45, 0.7, min(q.x, q.y));                    // les coins sont plus marqués que les côtés
                    a = trait * (0.35 + 0.65 * coin) * (0.8 + 0.2 * sin(t * 3.0));
                }
                else
                {
                    float r = length(i.uv);
                    float onde = pow(0.5 + 0.5 * sin(r * 26.0 - t * 7.0), 4.0);
                    a = onde * saturate(1.0 - r) * saturate(1.0 - r) * smoothstep(0.08, 0.2, r) * _Pulse;
                }
                return half4(_Couleur.rgb * (a * _Intensite), 1);
            }
            ENDHLSL
        }
    }
}
