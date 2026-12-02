Shader "LayerLab/SliceClip"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.23, 0.64, 0.96, 1)
        _CutoffY ("World Y Cutoff", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _CutoffY;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float heightWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings Vert(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS);
            output.positionCS = positions.positionCS;
            output.heightWS = positions.positionWS.y;
            output.normalWS = TransformObjectToWorldNormal(input.normalOS, false);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "ClippedMesh"
            Tags { "LightMode"="UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            half4 Frag(Varyings input) : SV_Target
            {
                clip(_CutoffY - input.heightWS);
                float3 normal = input.normalWS;
                float normalLengthSquared = dot(normal, normal);
                // Interpolated or missing mesh normals can be zero at a fragment.
                normal *= rsqrt(max(normalLengthSquared, 1e-12));
                const float3 lightDirection = float3(0.365, 0.836, -0.418);
                float diffuse = saturate(abs(dot(normal, lightDirection)));
                return half4(_BaseColor.rgb * lerp(0.56, 1.0, diffuse), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma multi_compile_instancing

            float Depth(Varyings input) : SV_Target
            {
                clip(_CutoffY - input.heightWS);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
