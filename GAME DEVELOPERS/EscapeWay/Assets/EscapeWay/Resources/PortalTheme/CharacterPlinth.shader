Shader "EscapeWay/Character Plinth"
{
    Properties
    {
        _Accent ("Inlay", Color) = (.35, .76, .76, 1)
        _Radiance ("Inlay Light", Range(0, 1)) = .48
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 180
        CGPROGRAM
        #pragma surface Stone Standard vertex:ReadVertex fullforwardshadows
        #pragma target 3.0

        struct Input
        {
            float2 planar;
            float2 band;
        };

        fixed4 _Accent;
        half _Radiance;

        void ReadVertex(inout appdata_full mesh, out Input data)
        {
            UNITY_INITIALIZE_OUTPUT(Input, data);
            data.planar = mesh.texcoord.xy;
            data.band = mesh.texcoord1.xy;
        }

        void Stone(Input data, inout SurfaceOutputStandard output)
        {
            float2 stoneUV = data.planar;
            float distanceFromCenter = length(stoneUV);
            float grain = sin(dot(stoneUV, float2(194, 237))) * sin(dot(stoneUV, float2(-271, 88)));
            half inlay = max(data.band.x, data.band.y *
                (1 - smoothstep(.003, .009, abs(distanceFromCenter - .404))));
            half3 stone = lerp(half3(.12, .18, .23), half3(.22, .31, .36), data.band.y);
            stone *= 1 + .052 * grain;
            // A broad occlusion under the body and a tighter ellipse under each foot.
            float2 foot = float2((abs(stoneUV.x) - .106) * 9.3, stoneUV.y * 8.6);
            float2 body = stoneUV * float2(3.9, 5.2);
            half contact = .42 * exp(-dot(foot, foot)) + .29 * exp(-dot(body, body));
            stone *= 1 - contact * data.band.y;
            output.Albedo = lerp(stone, _Accent.rgb * .69, inlay);
            output.Emission = stone * .12 + _Accent.rgb * (inlay * _Radiance * .5);
            output.Metallic = lerp(.13, .57, inlay);
            output.Smoothness = lerp(.47, .83, inlay);
            output.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
