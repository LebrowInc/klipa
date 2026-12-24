// TangentMotionBlur, de chenkai. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
float rand(float2 co)
{
    return frac(sin(dot(co.xy, float2(12.9898, 78.233))) * 43758.5453);
}
float4 motionBlurFrom(float2 _st, float2 speed)
{
    float2 texCoord = _st.xy / ((float2)(1.0)).xy;
    float3 color = ((float3)(0.0));
    float alpha = 0.0;
    float total = 0.0;
    float offset = rand(_st);
    for (float t = 0.0; t <= 20.0; t++)
    {
        float percent = (t + offset) / 20.0;
        float weight = 4.0 * (percent - percent * percent);
        float2 newuv = texCoord + speed * percent;
        newuv = frac(newuv);
        float4 c_ = getFromColor(newuv);
        color += c_.rgb * c_.a * weight;
        alpha += c_.a * weight;
        total += weight;
    }
    return float4(color / max(alpha, 1e-5), alpha / total);
}
float4 motionBlurTo(float2 _st, float2 speed)
{
    float2 texCoord = _st.xy / ((float2)(1.0)).xy;
    float3 color = ((float3)(0.0));
    float alpha = 0.0;
    float total = 0.0;
    float offset = rand(_st);
    for (float t = 0.0; t <= 20.0; t++)
    {
        float percent = (t + offset) / 20.0;
        float weight = 4.0 * (percent - percent * percent);
        float2 newuv = texCoord + speed * percent;
        newuv = frac(newuv);
        float4 c_ = getToColor(newuv);
        color += c_.rgb * c_.a * weight;
        alpha += c_.a * weight;
        total += weight;
    }
    return float4(color / max(alpha, 1e-5), alpha / total);
}
float A(float aA1, float aA2)
{
    return 1.0 - 3.0 * aA2 + 3.0 * aA1;
}
float B(float aA1, float aA2)
{
    return 3.0 * aA2 - 6.0 * aA1;
}
float C(float aA1)
{
    return 3.0 * aA1;
}
float GetSlope(float aT, float aA1, float aA2)
{
    return 3.0 * A(aA1, aA2) * aT * aT + 2.0 * B(aA1, aA2) * aT + C(aA1);
}
float CalcBezier(float aT, float aA1, float aA2)
{
    return ((A(aA1, aA2) * aT + B(aA1, aA2)) * aT + C(aA1)) * aT;
}
float GetTForX(float aX, float mX1, float mX2)
{
    float aGuessT = aX;
    for (int i = 0; i < 4; ++i)
    {
        float currentSlope = GetSlope(aGuessT, mX1, mX2);
        if (currentSlope == 0.0)
        {
            return aGuessT;
        }
        float currentX = CalcBezier(aGuessT, mX1, mX2) - aX;
        aGuessT -= currentX / currentSlope;
    }
    return aGuessT;
}
float KeySpline(float aX, float mX1, float mY1, float mX2, float mY2)
{
    if (mX1 == mY1 && mX2 == mY2)
    {
        return aX;
    }
    return CalcBezier(GetTForX(aX, mX1, mX2), mY1, mY2);
}
float normpdf(float x)
{
    float d = x - 0.5;
    return exp(-20.0 * d * d);
}
float2 rotateUv(float2 uv, float angle, float2 anchor, float zDirection)
{
    uv = uv - anchor;
    float s = sin(angle);
    float c_ = cos(angle);
    float2x2 m = float2x2(c_, -s, s, c_);
    uv = mul(uv, m);
    uv += anchor;
    return uv;
}
float4 transition(float2 uv)
{
    float2 myst = uv;
    float animationTime = progress;
    float easingTime = KeySpline(animationTime, 0.68, 0.01, 0.17, 0.98);
    float blur = max(normpdf(easingTime) - exp(-5.0), 0.0) / (1.0 - exp(-5.0));
    float r = 0.0;
    float rotation = 180.0 / 180.0 * 3.14159;
    if (easingTime <= 0.5)
    {
        r = rotation * easingTime;
    }
    else
    {
        r = -rotation + rotation * easingTime;
    }
    float2 mystCurrent = myst;
    mystCurrent.y *= 1.0 / ratio;
    mystCurrent = rotateUv(mystCurrent, r, float2(1.0, 0.0), -1.0);
    mystCurrent.y *= ratio;
    float timeInterval = 0.0167 * 2.0;
    if (easingTime <= 0.5)
    {
        r = rotation * (easingTime + timeInterval);
    }
    else
    {
        r = -rotation + rotation * (easingTime + timeInterval);
    }
    float2 mystNext = myst;
    mystNext.y *= 1.0 / ratio;
    mystNext = rotateUv(mystNext, r, float2(1.0, 0.0), -1.0);
    mystNext.y *= ratio;
    float2 speed = (mystNext - mystCurrent) / timeInterval * blur * 0.5;
    if (easingTime <= 0.5)
    {
        return motionBlurFrom(mystCurrent, speed);
    }
    else
    {
        return motionBlurTo(mystCurrent, speed);
    }
}
