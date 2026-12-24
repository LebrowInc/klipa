// DefocusBlur, de Sergey Kosarevsky. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float blurSize = 0.02;
float4 transition(float2 uv)
{
    float T_ = progress;
    float half_ = 0.5;
    float D = (T_ < half_) ? lerp(0.0, blurSize, T_ / half_) : lerp(blurSize, 0.0, (T_ - half_) / half_);
    float4 C0 = getFromColor(uv);
    float4 C1 = getToColor(uv);
    C0 += getFromColor(float2(-0.326, -0.406) * D + uv);
    C1 += getToColor(float2(-0.326, -0.406) * D + uv);
    C0 += getFromColor(float2(-0.840, -0.074) * D + uv);
    C1 += getToColor(float2(-0.840, -0.074) * D + uv);
    C0 += getFromColor(float2(-0.696, 0.457) * D + uv);
    C1 += getToColor(float2(-0.696, 0.457) * D + uv);
    C0 += getFromColor(float2(-0.203, 0.621) * D + uv);
    C1 += getToColor(float2(-0.203, 0.621) * D + uv);
    C0 += getFromColor(float2(0.962, -0.195) * D + uv);
    C1 += getToColor(float2(0.962, -0.195) * D + uv);
    C0 += getFromColor(float2(0.473, -0.480) * D + uv);
    C1 += getToColor(float2(0.473, -0.480) * D + uv);
    C0 += getFromColor(float2(0.519, 0.767) * D + uv);
    C1 += getToColor(float2(0.519, 0.767) * D + uv);
    C0 += getFromColor(float2(0.185, -0.893) * D + uv);
    C1 += getToColor(float2(0.185, -0.893) * D + uv);
    C0 += getFromColor(float2(0.507, 0.064) * D + uv);
    C1 += getToColor(float2(0.507, 0.064) * D + uv);
    C0 += getFromColor(float2(0.896, 0.412) * D + uv);
    C1 += getToColor(float2(0.896, 0.412) * D + uv);
    C0 += getFromColor(float2(-0.322, -0.933) * D + uv);
    C1 += getToColor(float2(-0.322, -0.933) * D + uv);
    C0 += getFromColor(float2(-0.792, -0.598) * D + uv);
    C1 += getToColor(float2(-0.792, -0.598) * D + uv);
    C0 /= 13.0;
    C1 /= 13.0;
    return lerp(C0, C1, (float4)(T_));
}
