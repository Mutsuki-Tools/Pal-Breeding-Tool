namespace PalworldMechanics.Randomness;

/// <summary>
/// 遊戲的亂數來源：伺服器所有配種判定都呼叫 C 執行階段的 <c>rand()</c>，再取 <c>&amp; 0x7FFF</c>（0..32767）。
/// 原型以這個介面注入亂數，測試可以逐次指定 rand 值，依虛擬碼推導確定的結果。
/// </summary>
public interface IGameRandom
{
    /// <summary>下一個 <c>rand() &amp; 0x7FFF</c>，範圍 0..32767。</summary>
    int Next();
}

/// <summary>依序回傳預先指定的 rand 值；用完再抽會拋出例外，可確認規則抽了幾次。</summary>
public sealed class ScriptedRandom(params int[] values) : IGameRandom
{
    private int _position;

    public int Consumed => _position;

    public int Next()
    {
        if (_position >= values.Length)
        {
            throw new InvalidOperationException($"預先指定的 rand 值已用完（共 {values.Length} 個）。");
        }

        var value = values[_position++];
        if (value is < 0 or > RandomMath.RandMax)
        {
            throw new ArgumentOutOfRangeException(nameof(values), value, "rand() & 0x7FFF 的範圍是 0..32767。");
        }

        return value;
    }
}

/// <summary>以 <see cref="System.Random"/> 產生 0..32767，用於模擬；不重現遊戲的亂數序列。</summary>
public sealed class SystemGameRandom(int seed) : IGameRandom
{
    private readonly Random _random = new(seed);

    public int Next() => _random.Next(RandomMath.RandMax + 1);
}

/// <summary>
/// 遊戲把 rand 值換成機率或索引的幾種固定寫法（全部是 float32 運算，常數直讀自伺服器執行檔，A（虛擬碼））。
/// </summary>
public static class RandomMath
{
    public const int RandMax = 0x7FFF;

    /// <summary>1/32767（0x146122F30，位元 0x38000100）。</summary>
    public static readonly float InvRandMax = BitConverter.Int32BitsToSingle(0x38000100);

    /// <summary>
    /// 索引 0..n−1：<c>min((int)((float)r × (float)n × InvRandMax), n−1)</c>；n &lt; 1 時回傳 0 且不抽亂數。
    /// 見於被動遺傳 0x142D39FF0、突變 0x142D1D620、潛力值蛋糕加成 0x142D3B100。
    /// </summary>
    public static int Index(IGameRandom random, int n)
    {
        if (n < 1)
        {
            return 0;
        }

        var value = (int)((float)random.Next() * (float)n * InvRandMax);
        return Math.Min(value, n - 1);
    }

    /// <summary>機率判定：<c>(float)r × InvRandMax &lt; chance</c>（突變 0x142CA77A0、頭目 0x142D1E0F0）。</summary>
    public static bool Below(IGameRandom random, float chance) => (float)random.Next() * InvRandMax < chance;

    /// <summary>
    /// 依權重抽索引（0x142B3E540）：只保留權重 &gt; 0 的項目，總和 W；
    /// t ＝ (float)r × InvRandMax × W，回傳第一個「累計權重 ≥ t」的原始索引；都沒有時回傳 −1。
    /// 權重陣列為空時不抽亂數、回傳 −1。
    /// </summary>
    public static int WeightedIndex(IGameRandom random, IReadOnlyList<float> weights)
    {
        var kept = new List<(int Index, float Weight)>();
        var total = 0f;
        for (var i = 0; i < weights.Count; i++)
        {
            if (weights[i] > 0f)
            {
                total += weights[i];
                kept.Add((i, weights[i]));
            }
        }

        if (weights.Count == 0)
        {
            return -1;
        }

        var threshold = (float)random.Next() * InvRandMax * total;
        var cumulative = 0f;
        foreach (var (index, weight) in kept)
        {
            cumulative += weight;
            if (threshold <= cumulative)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// UE <c>FMath::RoundToInt</c> 的 float 版：<c>CVTSS2SI(x + x + 0.5) &gt;&gt; 1</c>（CVTSS2SI 採最近偶數捨入）。
    /// 呼叫端傳入已加倍、已乘係數並加上 0.5 的值時，用 <see cref="RoundHalfShift"/>。
    /// </summary>
    public static int RoundHalfShift(float doubledPlusHalf) => Cvtss2si(doubledPlusHalf) >> 1;

    /// <summary>x86 <c>CVTSS2SI</c>（預設 MXCSR：最近偶數捨入）。</summary>
    public static int Cvtss2si(float value) => (int)MathF.Round(value, MidpointRounding.ToEven);

    /// <summary>
    /// 列舉全部 32,768 個 rand 值，回傳每個結果的次數。只適用於「單次抽亂數」的判定。
    /// </summary>
    public static IReadOnlyDictionary<T, int> EnumerateSingleDraw<T>(Func<IGameRandom, T> draw)
        where T : notnull
    {
        var counts = new Dictionary<T, int>();
        for (var r = 0; r <= RandMax; r++)
        {
            var result = draw(new ScriptedRandom(r));
            counts[result] = counts.GetValueOrDefault(result) + 1;
        }

        return counts;
    }
}
