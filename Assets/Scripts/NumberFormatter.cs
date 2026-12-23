using System;

namespace CookieClicker
{
    public static class NumberFormatter
    {
        private static readonly string[] Suffixes =
        {
            "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc"
        };

        public static string FormatCookies(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "0";
            if (value < 0) value = 0;

            if (value < 1000.0)
            {
                return Math.Floor(value).ToString("N0");
            }

            int suffixIndex = 0;
            double scaled = value;
            while (scaled >= 1000.0 && suffixIndex < Suffixes.Length - 1)
            {
                scaled /= 1000.0;
                suffixIndex++;
            }

            if (scaled >= 100.0) return $"{scaled:F1}{Suffixes[suffixIndex]}";
            if (scaled >= 10.0) return $"{scaled:F2}{Suffixes[suffixIndex]}";
            return $"{scaled:F2}{Suffixes[suffixIndex]}";
        }

        public static string FormatRate(double value)
        {
            if (value <= 0.0) return "0";
            if (value < 10.0) return value.ToString("0.#");
            if (value < 1000.0) return Math.Round(value, 1).ToString("0.#");
            return FormatCookies(value);
        }
    }
}
