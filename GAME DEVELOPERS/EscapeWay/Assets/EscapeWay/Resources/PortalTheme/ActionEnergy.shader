Shader "EscapeWay/Action Energy"
{
    Properties
    {
        _Color ("Color", Color) = (.26, 1, .84, .6)
        _Accent ("Accent", Color) = (.34, .18, 1, 1)
        _Phase ("Phase", Float) = 0
        _Mode ("Mode", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+25" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            fixed4 _Color, _Accent;
            float _Phase, _Mode;

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float r = length(p);
                float a = atan2(p.y, p.x);
                float fade = 1 - smoothstep(.83, 1, r);
                float stitch = .5 + .5 * cos(a * 12);
                float edge = exp(-48 * abs(r - .80));
                float3 color = _Color.rgb;
                float strength;
                if (_Mode < .5)
                {
                    float wave = .5 + .5 * cos(3 * a + 15 * r - 9 * _Phase);
                    strength = fade * (.15 + .7 * pow(wave, 5) * r + .9 * edge + .22 * stitch * edge);
                    color = lerp(_Accent.rgb, _Color.rgb, saturate(.26 + .56 * wave + .35 * edge));
                }
                else if (_Mode < 1.5)
                {
                    float sweep = exp(-22 * abs(r - .75));
                    strength = fade * (sweep * (.36 + .64 * pow(stitch, 5)) + .29 * (1 - r));
                }
                else if (_Mode < 2.5)
                {
                    float border = max(abs(p.x) * .93 + abs(p.y) * .41, abs(p.y) * .92);
                    float ribs = .5 + .5 * cos(26 * abs(p.x) + 10 * p.y);
                    float sweep = exp(-17 * abs(p.y + 1 - 2 * _Phase));
                    strength = .13 + .24 * pow(ribs, 12) + .75 * pow(saturate(border), 5) + .42 * sweep;
                    color = lerp(_Accent.rgb, _Color.rgb, saturate(border + sweep));
                }
                else if (_Mode < 3.5)
                {
                    float corner = max(abs(p.x),abs(p.y));
                    float fracture = .5 + .5*cos(12*a + 5*r - _Phase*9);
                    strength = exp(-24*abs(corner-.69)) * (.45 + .55*fracture) + fade*pow(fracture,7)*.5;
                }
                else if (_Mode < 4.5)
                {
                    float vine = cos(5*a - 13*r + _Phase*9);
                    strength = fade * smoothstep(.43,.99,vine) * (.38+.55*r) + exp(-39*r*r)*.61;
                }
                else if (_Mode < 5.5)
                {
                    float ray = pow(.5+.5*cos(8*a + _Phase*2.9),9);
                    strength = fade * ray * (.79+.22*sin(18*r-_Phase*6)) + edge*.51;
                    color=lerp(_Color.rgb,1,ray*.29);
                }
                else
                {
                    float grain = .72+.28*sin(15*p.y-_Phase*13);
                    strength = exp(-19*abs(p.x)) * fade * grain * 2 + exp(-24*r*r)*.52;
                }
                return fixed4(color, saturate(_Color.a * strength));
            }
            ENDCG
        }
    }
}
