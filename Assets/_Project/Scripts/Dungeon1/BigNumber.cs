using System;

namespace MemoryLobby
{
    /// <summary>
    /// 큰 숫자를 한국식 단위(만, 억, 조)로 줄여 쓴다. 예: 12,345 > 1.23만
    /// 소수점은 반올림하지 않고 버린다 (9999.999만이 1억으로 보이지 않게).
    /// </summary>
    public static class BigNumber
    {
        public static string Format(double value)
        {
            if (value < 0) return "-" + Format(-value);
            if (value < 1e4) return ((long)value).ToString("N0");
            if (value < 1e8) return Truncate(value / 1e4) + "만";
            if (value < 1e12) return Truncate(value / 1e8) + "억";
            return Truncate(value / 1e12) + "조";
        }

        private static string Truncate(double v) => (Math.Floor(v * 100d) / 100d).ToString("0.##");
    }
}
