Shader "Custom/WaterTilemap"
{
    Properties
    {
        _MainTex          ("Tilemap Texture",      2D)           = "white" {}
        [Normal]
        _NormalMap        ("Water Normal Map",     2D)           = "bump"  {}

        [Header(Wave Settings)]
        _NormalTiling     ("Normal Map Tiling",    Float)        = 1.5
        _WaveSpeed        ("Wave Speed",           Float)        = 0.3
        _NormalStrength   ("Wave Strength",        Range(0,3))   = 1.2

        [Header(Water Color)]
        _DeepColor        ("Deep Water Color",     Color)        = (0.02, 0.18, 0.55, 1)
        _ShallowColor     ("Shallow Water Color",  Color)        = (0.08, 0.50, 0.85, 1)
        _ColorBlend       ("Color Blend",          Range(0,1))   = 0.70

        [Header(Specular Highlights)]
        _SpecularColor    ("Specular Color",       Color)        = (0.85, 0.95, 1.0, 1)
        _SpecularPower    ("Specular Power",       Range(4,256)) = 48
        _SpecularIntensity("Specular Intensity",   Range(0,1))   = 0.55
    }

    SubShader
    {
        Tags
        {
            "Queue"          = "Transparent"
            "RenderType"     = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull   Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // -- Textures ----------------------------------------------
            TEXTURE2D(_MainTex);   SAMPLER(sampler_MainTex);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            // -- Per-material constants --------------------------------
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _NormalMap_ST;
                float  _NormalTiling;
                float  _WaveSpeed;
                float  _NormalStrength;
                float4 _DeepColor;
                float4 _ShallowColor;
                float  _ColorBlend;
                float4 _SpecularColor;
                float  _SpecularPower;
                float  _SpecularIntensity;
            CBUFFER_END

            // -- Vertex input / output ---------------------------------
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float4 color       : COLOR;
                float3 worldPos    : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // -- Vertex shader -----------------------------------------
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color       = IN.color;
                // World position drives normal-map UVs
                // -> waves are seamless across every tile boundary, no atlas bleeding
                OUT.worldPos    = TransformObjectToWorld(IN.positionOS.xyz);
                return OUT;
            }

            // -- Fragment shader ---------------------------------------
            float4 frag(Varyings IN) : SV_Target
            {
                // Tilemap sprite -- keep alpha to mark where water actually is
                float4 baseTex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color;
                if (baseTex.a < 0.01) discard;

                // -- Dual-layer normal map (world-space UVs) -----------
                float2 worldUV = IN.worldPos.xy * _NormalTiling;
                float  t       = _Time.y * _WaveSpeed;

                // Two layers scroll in different directions at different scales
                // to produce a non-repeating, organic wave pattern
                float2 uvA = worldUV + float2( t,        t * 0.35);
                float2 uvB = worldUV * 1.37 + float2(-t * 0.60, t * 0.55);

                // UnpackNormalScale handles Unity's platform-specific normal encoding
                // (works whether the texture is imported as "Normal Map" or not)
                float3 nA = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvA), _NormalStrength);
                float3 nB = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvB), _NormalStrength);

                // Whiteout blending -- more accurate than simple addition
                float3 normal = normalize(float3(nA.xy + nB.xy, nA.z * nB.z));

                // -- Fake directional light ----------------------------
                float3 lightDir = normalize(float3(0.45, 0.75, 1.0));

                // Diffuse: darker in wave troughs, brighter on crests
                float diffuse = saturate(dot(normal, lightDir));

                // Blinn-Phong specular (camera = top-down -> viewDir = (0,0,1))
                float3 halfDir = normalize(lightDir + float3(0, 0, 1));
                float  spec    = pow(saturate(dot(normal, halfDir)), _SpecularPower)
                               * _SpecularIntensity;

                // -- Water colour --------------------------------------
                // Remap normal.z to [0,1] for deep/shallow gradient
                float  depth      = saturate(normal.z * 0.5 + 0.5);
                float3 waterColor = lerp(_DeepColor.rgb, _ShallowColor.rgb, depth);

                // Blend over the original tile colour
                float3 color = lerp(baseTex.rgb, waterColor, _ColorBlend);

                // Apply diffuse variation + specular glint
                color *= (0.65 + 0.35 * diffuse);
                color += _SpecularColor.rgb * spec;

                return float4(color, baseTex.a);
            }
            ENDHLSL
        }
    }
}