Shader "D22/Returning Surface"
{
    Properties
    {
        _BaseMap ("Base", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0,1)) = .32
        _Metallic ("Metallic", Range(0,1)) = 0
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        _MetallicGlossMap ("Mask", 2D) = "white" {}
        _Sweep ("Height and sound", Vector) = (0,1,0,0)
        _VertexInk ("Use vertex pigment", Float) = 0
        _Wing ("Flight", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_local _ _NORMALMAP
            #pragma multi_compile_local_fragment _ _METALLICSPECGLOSSMAP
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #include "../../Shaders/D22Sweep.hlsl"
            float4 _Sweep, _Wing;
            half _VertexInk;
            void Vert(Attributes input, half4 ink:COLOR, out Varyings output, out half3 pigment:COLOR)
            {
                D22Flight(input.positionOS.xyz, input.normalOS, _Wing);
                output = LitPassVertex(input);
                pigment = ink.rgb;
            }
            void Frag(Varyings input, half3 pigment:COLOR, out half4 color:SV_Target0)
            {
                float d = D22Distance(input.positionWS,_Sweep);
                clip(-d);
                LitPassFragment(input,color);
                if (_VertexInk>.5)
                {
                    half3 n = normalize(input.normalWS);
                    half rim = pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(input.positionWS))),3.2);
                    color.rgb = pigment*(.59+.81*saturate(dot(n,half3(-.43,.79,.43)))) + half3(.2,.4,.48)*rim;
                }
                color.rgb += half3(1.9,.83,.22) * (1-smoothstep(0,.022,abs(d)));
            }
            ENDHLSL
        }
    }
}
