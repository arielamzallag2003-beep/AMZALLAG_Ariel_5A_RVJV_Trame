// La matière du monde : tout objet qui porte ce shader est fait de fils du Void, plus ou moins avancés dans leur « création ».
// En chaque point, une valeur de création C (0 à 1) décide de ce que l'on voit :
//   C faible : quelques fils épars, chacun s'arrêtant à un endroit différent (bords effilochés, trous : on voit au travers) ;
//   C moyen  : un tissage de plus en plus serré ;
//   C fort   : la matière est entièrement créée (une pierre appareillée), on ne distingue plus les fils.
// C vient d'un bruit dans l'espace, diminue vers le haut de l'objet (ou vers le bord, pour l'île) et respire lentement dans le temps.
// Shader éclairé (lumières des Échos, ombres portées et reçues), sans texture : il s'applique à n'importe quelle forme simple.
// Dans les scènes du projet, toutes les ruines sont réglées sur « matière entièrement créée » : on ne voit que la pierre appareillée.
Shader "Trame/Matiere"
{
    Properties
    {
        _Couleur ("Couleur de la matière créée", Color) = (0.46, 0.45, 0.48, 1)
        _CouleurFil ("Couleur des fils", Color) = (0.38, 0.39, 0.44, 1)
        _Pas ("Pas du tissage (m)", Float) = 0.031
        _Lisse ("Lissé de la matière", Range(0, 1)) = 0.25
        _Lueur ("Lueur propre de la matière", Range(0, 1)) = 0.1
        _Base ("Création de base", Range(0, 1.5)) = 0.85
        _Bruit ("Part du bruit", Range(0, 1)) = 0.45
        _Echelle ("Échelle du bruit (1/m)", Float) = 0.45
        _HautDefait ("Défait vers le haut", Range(0, 1.5)) = 0.9
        _DebutDefait ("Hauteur où cela commence (0 à 1)", Range(0, 1)) = 0.45
        _BordDefait ("Défait vers le bord (disque)", Range(0, 1.5)) = 0
        _DebutBord ("Rayon où cela commence (0 à 1)", Range(0, 1)) = 0.6
        _Souffle ("Respiration de la création", Range(0, 0.3)) = 0.06
        _DemiHauteur ("Demi-hauteur de la forme dans son repère", Float) = 0.5
        _Cylindre ("Enroulé autour d'un cylindre (0 ou 1)", Float) = 0
        _Rayon ("Rayon du cylindre (m)", Float) = 0.45
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Couleur;
            float4 _CouleurFil;
            float _Pas;
            float _Lisse;
            float _Lueur;
            float _Base;
            float _Bruit;
            float _Echelle;
            float _HautDefait;
            float _DebutDefait;
            float _BordDefait;
            float _DebutBord;
            float _Souffle;
            float _DemiHauteur;
            float _Cylindre;
            float _Rayon;
        CBUFFER_END

        float Hasard(float n) { return frac(sin(n * 127.1) * 43758.5453); }
        float Hasard3(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }
        float Bruit3(float3 p)
        {
            float3 i = floor(p); float3 f = frac(p); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hasard3(i), Hasard3(i + float3(1, 0, 0)), f.x), lerp(Hasard3(i + float3(0, 1, 0)), Hasard3(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hasard3(i + float3(0, 0, 1)), Hasard3(i + float3(1, 0, 1)), f.x), lerp(Hasard3(i + float3(0, 1, 1)), Hasard3(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        // la valeur de création en un point
        float Creation(float3 positionWS, float3 positionOS)
        {
            float b = 0.55 * Bruit3(positionWS * _Echelle) + 0.3 * Bruit3(positionWS * _Echelle * 2.1 + 7.0) + 0.15 * Bruit3(positionWS * _Echelle * 4.3 + 13.0);
            float haut = saturate(positionOS.y / _DemiHauteur * 0.5 + 0.5);
            float bord = saturate(length(positionOS.xz) * 2.0);
            return saturate(_Base + _Bruit * (b - 0.5) * 2.0
                            - _HautDefait * smoothstep(_DebutDefait, 1.0, haut) - _BordDefait * smoothstep(_DebutBord, 1.0, bord)
                            + _Souffle * sin(_Time.y * 0.55 + b * 14.0));
        }

        // coordonnées du tissage (en mètres) sur la face, et les deux axes du monde qui leur correspondent
        void Plan(float3 positionWS, float3 positionOS, float3 normalWS, out float2 uv, out float3 axeU, out float3 axeV)
        {
            float3 a = abs(normalWS);
            if (a.y > a.x && a.y > a.z) { uv = positionWS.xz; axeU = float3(1, 0, 0); axeV = float3(0, 0, 1); }
            else if (_Cylindre > 0.5)
            {
                uv = float2(atan2(positionOS.z, positionOS.x) * _Rayon, positionWS.y);
                axeU = normalize(cross(float3(0, 1, 0), normalWS)); axeV = float3(0, 1, 0);
            }
            else if (a.x > a.z) { uv = positionWS.zy; axeU = float3(0, 0, 1); axeV = float3(0, 1, 0); }
            else { uv = positionWS.xy; axeU = float3(1, 0, 0); axeV = float3(0, 1, 0); }
        }

        // relief en un point de la face : le tissage, la pierre, et leur mélange selon la création
        float Relief(float2 uv, float c, out float surFil, out float teinteFil, out float pierre)
        {
            float2 g = uv / _Pas; float2 id = floor(g); float2 f = frac(g) - 0.5;
            float dessus = step(0.5, frac((id.x + id.y) * 0.5)) * 2.0 - 1.0;          // toile : un dessus, un dessous
            float largeur = lerp(0.8, 1.02, smoothstep(0.34, 0.6, c));                // le tissage se resserre quand la création avance
            float hw = sqrt(saturate(1.0 - (f.x / (largeur * 0.5)) * (f.x / (largeur * 0.5))));
            float hf = sqrt(saturate(1.0 - (f.y / (largeur * 0.5)) * (f.y / (largeur * 0.5))));
            hw *= step(0.03 + 0.24 * Hasard(id.x * 1.3 + 3.1), c);                    // chaque fil a son propre seuil : il s'arrête où il veut
            hf *= step(0.03 + 0.24 * Hasard(id.y * 1.7 + 91.3), c);
            float zw = hw * (0.62 + 0.38 * dessus * cos(PI * f.y)), zf = hf * (0.62 - 0.38 * dessus * cos(PI * f.x));
            float tissu = max(zw, zf);
            surFil = step(0.03, tissu);
            teinteFil = zw >= zf ? 0.82 + 0.36 * Hasard(id.x + 5.1) : 0.82 + 0.36 * Hasard(id.y + 17.7);
            // la pierre : des assises de blocs décalés, séparées par des joints
            float rang = floor(uv.y / 0.34);
            float2 bloc = float2(uv.x / 0.72 + 0.5 * frac(rang * 0.5) * 2.0, uv.y / 0.34);
            float2 dj = abs(frac(bloc) - 0.5);
            pierre = smoothstep(0.0, 0.012 / 0.72, 0.5 - dj.x) * smoothstep(0.0, 0.012 / 0.34, 0.5 - dj.y);
            float cree = smoothstep(0.52, 0.74, c);
            return lerp(tissu, 0.55 + 0.45 * pierre, cree);
        }

        // tout ce dont une passe a besoin : couleur, normale, et si le point existe (sinon il est percé)
        void Surface(float3 positionWS, float3 positionOS, float3 normalWS, out float3 albedo, out float3 normale, out float existe)
        {
            float c = Creation(positionWS, positionOS);
            float2 uv; float3 axeU, axeV; Plan(positionWS, positionOS, normalWS, uv, axeU, axeV);
            float surFil, teinte, pierre, s2, t2, p2;
            float h = Relief(uv, c, surFil, teinte, pierre);
            float e = _Pas * 0.07;
            float hu = Relief(uv + float2(e, 0), c, s2, t2, p2), hv = Relief(uv + float2(0, e), c, s2, t2, p2);
            normale = normalize(normalWS - (axeU * (hu - h) + axeV * (hv - h)) * (_Pas * 0.55 / e));
            float cree = smoothstep(0.52, 0.74, c);
            float grain = 0.8 + 0.4 * Bruit3(positionWS * 5.0);
            float3 matiere = _Couleur.rgb * grain * (0.55 + 0.45 * pierre);
            float3 fil = _CouleurFil.rgb * teinte * (0.4 + 0.6 * h);
            albedo = surFil > 0.5 ? lerp(fil, matiere, cree) : matiere * (0.35 + 0.65 * cree);
            existe = max(surFil, step(0.56, c));
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionOS : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionOS = i.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 n = normalize(i.normalWS) * (IS_FRONT_VFACE(face, 1.0, -1.0));
                float3 albedo, normale; float existe;
                Surface(i.positionWS, i.positionOS, n, albedo, normale, existe);
                clip(existe - 0.5);

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = normale;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.bakedGI = SampleSH(normale);
                d.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.smoothness = _Lisse;
                s.emission = albedo * _Lueur;
                s.occlusion = 1.0;
                s.alpha = 1.0;
                s.normalTS = float3(0, 0, 1);
                return UniversalFragmentPBR(d, s);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionOS : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionOS = i.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 versLumiere = normalize(_LightPosition - o.positionWS);
            #else
                float3 versLumiere = _LightDirection;
            #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS, versLumiere)));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 albedo, normale; float existe;
                Surface(i.positionWS, i.positionOS, normalize(i.normalWS), albedo, normale, existe);
                clip(existe - 0.5);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionOS : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionOS = i.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 albedo, normale; float existe;
                Surface(i.positionWS, i.positionOS, normalize(i.normalWS), albedo, normale, existe);
                clip(existe - 0.5);
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }
}
