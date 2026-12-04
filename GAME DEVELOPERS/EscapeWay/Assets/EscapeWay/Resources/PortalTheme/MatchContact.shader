Shader "EscapeWay/Match Contact"
{
    Properties
    {
        _Tint ("Tint", Color) = (.02,.04,.05,.62)
        _Progress ("Progress", Range(0,1)) = 0
        _Surface ("Surface", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+5" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Tint;
            float _Progress, _Surface;

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float r = length(p);
                float mask;
                if (_Surface < .5)
                {
                    mask = .7 * (1 - smoothstep(.10,.98,r)) + .3 * (1 - smoothstep(.06,.53,r));
                }
                else
                {
                    float t = _Progress;
                    float edge = 1 - smoothstep(.74,1,r);
                    float impression = 1 - smoothstep(.12,.27,length(p * float2(1.3,1) - float2(0,-.14)));
                    if (_Surface < 1.5)
                    {
                        float2 gravel = frac(p * (8 - t * 5) + float2(t*.48,t*.69)) - .5;
                        float drift = 1 - smoothstep(.047,.21,length(gravel));
                        mask = edge * (drift * .65 + impression * .19);
                    }
                    else if (_Surface < 2.5)
                    {
                        float2 crystals = abs(frac(p * (6 - t * 3)) - .5);
                        float dust = 1 - smoothstep(.04,.20,crystals.x + crystals.y);
                        mask = edge * (dust * .59 + .30 * impression);
                    }
                    else
                    {
                        float diamond = abs(p.x) + abs(p.y);
                        float node = 1 - smoothstep(.018,.087,abs(diamond - (.27 + t * .46)));
                        float circuit = (1 - smoothstep(.02,.09,abs(p.x))) * (1 - smoothstep(.36,.88,abs(p.y)));
                        mask = edge * (node * .74 + circuit * .39);
                    }
                    mask *= 1 - smoothstep(.12,1,t);
                }
                return fixed4(_Tint.rgb,_Tint.a * mask);
            }
            ENDCG
        }
    }
}
