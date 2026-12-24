// StaticFade, de Ben Lucas. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float n_noise_pixels = 200.0;
static const float static_luminosity = 0.8;
float rnd(float2 st)
{
    return frac(sin(dot(st.xy, float2(10.5302340293, 70.23492931))) * 12345.5453123);
}
float4 staticNoise(float2 st, float offset, float luminosity, float alpha)
{
    float staticR = luminosity * rnd(st * float2(offset * 2.0, offset * 3.0));
    float staticG = luminosity * rnd(st * float2(offset * 3.0, offset * 5.0));
    float staticB = luminosity * rnd(st * float2(offset * 5.0, offset * 7.0));
    return float4(staticR, staticG, staticB, alpha);
}
float staticIntensity(float t)
{
    float transitionProgress = abs(2.0 * (t - 0.5));
    float transformedThreshold = 1.2 * (1.0 - transitionProgress) - 0.1;
    return min(1.0, transformedThreshold);
}
float4 transition(float2 uv)
{
    float baseMix = step(0.5, progress);
    float4 transitionMix = lerp(getFromColor(uv), getToColor(uv), (float4)(baseMix));
    float2 uvStatic = floor(uv * n_noise_pixels) / n_noise_pixels;
    float4 staticColor = staticNoise(uvStatic, progress, static_luminosity, transitionMix.a);
    float staticThresh = staticIntensity(progress);
    float staticMix = step(rnd(uvStatic), staticThresh);
    return lerp(transitionMix, staticColor, (float4)(staticMix));
}
