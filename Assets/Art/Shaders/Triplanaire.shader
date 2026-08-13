// Projette une matière en espace monde, sur les trois axes, et la multiplie à la teinte du rôle.
//
// POURQUOI CE SHADER EXISTE
//
// Le décor est bâti en primitives étirées : un mur de cave est un cube mis à 14 × 4 × 1, un sol un
// cube mis à 40 × 0,2 × 40. Les UV d'un cube vont de 0 à 1 par face, quelle que soit sa taille —
// une texture posée dessus s'étire donc de 14 mètres en largeur et de 4 en hauteur sur la même
// face, et le motif y devient une bouillie allongée. Le placage n'est pas réglable par matériau :
// un même rôle sert des murs de longueurs différentes, et la palette veut un matériau par rôle et
// non par objet.
//
// La projection triplanaire supprime la question : les coordonnées ne viennent plus du maillage
// mais de la position dans le monde, si bien qu'un mètre de mur porte toujours un mètre de matière,
// qu'il soit long de quatre mètres ou de quarante. Aucun UV à refaire, aucun maillage à dupliquer,
// et un seul matériau par rôle comme avant.
//
// LA TEINTE RESTE LA PALETTE
//
// _BaseColor est gardé, sous ce nom exact, parce que tout le jeu écrit déjà dedans : MaterialBuilder
// à la construction, TintGroup et EnemyTelegraph à l'exécution pour l'annonce d'un coup. La matière
// ne remplace pas la couleur, elle la module.
//
// Le grain est normalisé autour d'un gris de référence avant d'être multiplié. Sans cela une
// texture de pierre, dont la luminance tourne autour de la moitié, assombrirait tout le jeu de
// moitié à son arrivée, et il faudrait reprendre les soixante-douze couleurs de la palette.

Shader "Donjon/Triplanaire"
{
    Properties
    {
        [MainColor] _BaseColor("Teinte du rôle", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Matière", 2D) = "white" {}

        _MetresParMotif("Mètres par motif", Float) = 2.0
        _Force("Force de la matière", Range(0, 1)) = 1.0

        // La luminance autour de laquelle le grain est neutre. Une carte de couleur ordinaire tourne
        // autour de la moitié ; c'est ce qui permet de multiplier sans assombrir.
        _Neutre("Gris de référence", Range(0.05, 1)) = 0.5

        _Smoothness("Lissage", Range(0, 1)) = 0.1
        _Metallic("Métal", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Un seul bloc, décrit à l'identique dans chaque passe : c'est la condition pour que le
            // regroupement de rendu d'URP accepte ce shader.
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float _MetresParMotif;
                float _Force;
                float _Neutre;
                float _Smoothness;
                float _Metallic;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fogCoord   : TEXCOORD2;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 3);
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = normals.normalWS;
                output.fogCoord = ComputeFogFactor(positions.positionCS.z);

                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
                OUTPUT_SH(normals.normalWS, output.vertexSH);

                return output;
            }

            // Les trois plaquages, mêlés selon l'orientation de la surface. La puissance quatre
            // resserre le mélange : sans elle, une face franchement verticale porterait encore un
            // quart du plaquage du dessus, et le motif y paraîtrait dédoublé.
            half3 Matiere(float3 positionWS, float3 normalWS)
            {
                float3 melange = pow(abs(normalWS), 4.0);
                melange /= max(melange.x + melange.y + melange.z, 1e-4);

                float echelle = max(_MetresParMotif, 1e-3);

                half3 surX = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, positionWS.zy / echelle).rgb;
                half3 surY = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, positionWS.xz / echelle).rgb;
                half3 surZ = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, positionWS.xy / echelle).rgb;

                return surX * melange.x + surY * melange.y + surZ * melange.z;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 normalWS = normalize(input.normalWS);

                half3 grain = Matiere(input.positionWS, normalWS) / max(_Neutre, 0.05);
                half3 albedo = _BaseColor.rgb * lerp(half3(1.0, 1.0, 1.0), grain, _Force);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1.0;
                surface.alpha = 1.0;

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.normalWS = normalWS;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.fogCoord = input.fogCoord;
                lighting.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, normalWS);
                lighting.shadowMask = half4(1.0, 1.0, 1.0, 1.0);

                half4 color = UniversalFragmentPBR(lighting, surface);
                color.rgb = MixFog(color.rgb, lighting.fogCoord);
                color.a = 1.0;

                return color;
            }
            ENDHLSL
        }
    }

    // Les passes d'ombre et de profondeur viennent d'URP Lit, qui les fait déjà bien et lit les
    // mêmes _BaseMap et _BaseColor. Une ombre n'a que faire du plaquage : elle ne retient que la
    // silhouette, la même des deux côtés.
    Fallback "Universal Render Pipeline/Lit"
}
