Shader "D22/Echo"
{
    Properties
    {
        _Rim ("Edge tint", Color) = (.6,.83,.9,1)
        _HardSurface ("Solid casing", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Rim;
                half _HardSurface;
            CBUFFER_END
            struct Vertex { float3 pos:POSITION; half3 normal:NORMAL; half4 color:COLOR; };
            struct Pixel
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half3 color:COLOR;
                float3 local:TEXCOORD2;
            };
            Pixel Vert(Vertex v)
            {
                Pixel p;
                p.world = TransformObjectToWorld(v.pos);
                p.pos = TransformWorldToHClip(p.world);
                p.normal = TransformObjectToWorldNormal(v.normal);
                p.color = v.color.rgb;
                p.local = v.pos;
                return p;
            }
            half4 Frag(Pixel p):SV_Target
            {
                half3 n = normalize(p.normal);
                if (_HardSurface > .5)
                {
                    half shade = saturate(dot(n,normalize(half3(-.36,.78,-.5))));
                    half edgeLight = 1 - saturate(dot(n,GetWorldSpaceNormalizeViewDir(p.world)));
                    return half4(p.color * (.65 + .69*shade) + .09*edgeLight*edgeLight,1);
                }
                half rim = pow(1 - saturate(dot(n, GetWorldSpaceNormalizeViewDir(p.world))), 3.2);
                half lit = saturate(dot(n, half3(-.43,.79,.43)));
                // Fine flecks stay attached to the garment as the actor moves.
                float3 cell = frac(floor(p.local * 165) * float3(.1031,.1030,.0973));
                cell += dot(cell, cell.yzx + 33.33);
                float grain = frac((cell.x + cell.y) * cell.z);
                clip(grain - rim * .12);
                half edge = rim * (.44 + .38 * grain) + step(.982, grain) * .09;
                return half4(p.color * (.59 + lit * .81) + _Rim.rgb * edge, 1);
            }
            ENDHLSL
        }
    }
}
