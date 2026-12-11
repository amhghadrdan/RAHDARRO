Shader "EscapeWay/Arena Light"
{
    Properties
    {
        _FieldColor ("Tint", Color) = (0.32, 0.9, 0.89, 0.5)
        _Style ("Shape", Float) = 0
        _Variant ("State", Float) = 0
        _Clock ("Presentation time", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float4 _FieldColor;
            float _Style, _Variant, _Clock;

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord * 2 - 1;
                return output;
            }

            float Ink(float distance, float width)
            {
                return 1 - smoothstep(width, width + .016, abs(distance));
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv;
                float radius = length(p);
                float edge = max(abs(p.x), abs(p.y));
                float vignette = saturate(1 - radius);
                float t = _Clock;
                float ink = 0;
                float wash = 0;

                if (_Style < .5) // Forest water and ice caustics
                {
                    float a = sin(p.x * 17 + p.y * 11 + sin(p.y * 8 + t * .6));
                    float b = sin(p.y * 22 - p.x * 7 - t * .71);
                    ink = smoothstep(1.34, 1.94, a + b) * vignette;
                    wash = vignette * vignette * .6;
                }
                else if (_Style < 1.5) // Lava fissures, hot or cooled
                {
                    float crack = p.x + .26 * sin(7 * p.y) + .13 * sin(19 * p.y);
                    float branch = abs(crack + .58 * p.y * sign(p.x));
                    float interior = 1 - smoothstep(.7, 1, edge);
                    ink = max(Ink(crack, .034), Ink(branch, .015) * .68) * interior;
                    ink += Ink(edge - .82, .017) * _Variant * .56;
                    wash = (max(0, 1 - abs(crack) * 2.7) * .35 + .12) * interior;
                    ink *= lerp(.5, .88 + .12 * sin(t * 3.2 + p.y * 3), _Variant);
                }
                else if (_Style < 2.5) // Portal entrance lens
                {
                    float turn = atan2(p.y, p.x) * 2.0;
                    float spiral = cos(23 * radius - turn + t * 1.55);
                    ink = .76 * Ink(radius - .8, .039) + .63 * Ink(radius - .64, .011);
                    ink += smoothstep(.19, .97, spiral) * saturate(1 - radius * 1.32) * .58;
                    wash = .5 * vignette;
                }
                else if (_Style < 3.5) // Portal exit
                {
                    float diamond = (abs(p.x) + abs(p.y)) * .83;
                    ink = .68 * Ink(diamond - .71, .025) + .57 * Ink(radius - .44, .020);
                    ink += Ink(diamond - (.21 + .12 * sin(t * 2.3)), .019) * .79;
                    wash = .34 * vignette;
                }
                else if (_Style < 4.5) // Neon circuit and trap pads
                {
                    float2 q = abs(p);
                    float rail = max(q.x + q.y * .37, q.y + q.x * .37);
                    float trace = Ink(q.y - (.39 + q.x * .38), .023) * step(.23, q.x);
                    trace += Ink(q.x - .23, .017) * step(q.y, .52);
                    float pulse = .38 + .62 * smoothstep(.05, .92, cos(t * 3.7 - (q.x + q.y) * 7));
                    ink = (Ink(rail - .82, .02) + trace * pulse) * step(edge, .92);
                    ink += Ink(q.x + q.y - .19, .029) * lerp(.55, pulse, _Variant);
                    wash = vignette * lerp(.12, .43, _Variant);
                }
                else if (_Style < 5.5) // Mist and pools of light beyond the table
                {
                    wash = vignette * vignette * (.76 + .13 * sin(p.x * 7 + p.y * 6 + t * .35));
                }
                else if (_Style < 6.5) // Waterfall and icefall
                {
                    float stream = .67 + .16 * sin(p.x * 28 + sin(p.y * 12 + t * 2.1));
                    ink = stream * (.72 + .28 * sin(p.y * 26 + t * 6.2));
                    wash = (1 - smoothstep(.68, 1, abs(p.x))) * (1 - smoothstep(.42, 1, abs(p.y)));
                    ink *= wash;
                }
                else if (_Style < 7.5) // Obstruction marker
                {
                    float diamond = abs(p.x) + abs(p.y);
                    ink = Ink(edge - .81, .02) * .48 + Ink(diamond - .54, .02) * .48;
                    wash = vignette * .42;
                }
                else // Center goal
                {
                    float diamond = abs(p.x) + abs(p.y);
                    float plate = 1 - smoothstep(.80, .86, diamond);
                    float rim = Ink(diamond - .66, .053);
                    float core = 1 - smoothstep(.14, .20, diamond);
                    float detail = max(rim, core);
                    float3 color = lerp(float3(.07, .06, .09), _FieldColor.rgb, detail);
                    return float4(color, max(plate * .9, detail) * _FieldColor.a);
                }

                float alpha = saturate(ink + wash) * _FieldColor.a;
                return float4(lerp(_FieldColor.rgb * .58, _FieldColor.rgb, saturate(ink)), alpha);
            }
            ENDCG
        }
    }
}
