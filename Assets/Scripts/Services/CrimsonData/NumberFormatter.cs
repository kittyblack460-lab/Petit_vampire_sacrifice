using System;
using UnityEngine;

namespace CrimsonCampus
{
    internal static class NumberFormatter
    {
        public static string FormatNumber(double n)
        {
            if (double.IsNaN(n) || double.IsInfinity(n)) return "0";
            if (Math.Abs(n) < 1000) return Math.Floor(n).ToString("N0");
            string[] units = { "", "K", "M", "B", "T", "Qa", "Qi" };
            int t = (int)Math.Floor(Math.Log10(Math.Abs(n)) / 3.0);
            if (t >= units.Length) return n.ToString("0.00e0");
            double v = n / Math.Pow(1000.0, t);
            return (v >= 100 ? v.ToString("0.0") : v.ToString("0.00")) + units[t];
        }
    }
}
