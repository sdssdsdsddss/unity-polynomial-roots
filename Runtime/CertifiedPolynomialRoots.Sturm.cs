using System.Collections.Generic;
namespace Reusable.PolynomialRoots
{
    /// <summary>将 binary64 系数视为精确有理数，用 Sturm 方法隔离实根。</summary>
    public static partial class CertifiedPolynomialRoots
    {
        // Use exact integer sign evaluation throughout rather than the
        // billiards-specific filtered-sign/certificate dependencies.
        internal sealed class SturmChain
        {
            private readonly List<Fraction[]> members = new List<Fraction[]>();
            internal int Count => members.Count;
            internal Fraction[] this[int i] => members[i];
            internal SturmChain(Fraction[] first, Fraction[] second) { Add(first); Add(second); }
            internal void Add(Fraction[] member) => members.Add(member);
            internal int VariationAt(Fraction x, int side) => VariationAt(x, side, out _);
            internal int VariationAt(Fraction x, int side, out bool isRoot)
            {
                isRoot = false;
                int last = 0, changes = 0;
                for (int i = 0; i < Count; ++i)
                {
                    var sign = EvaluateSign(members[i], x);
                    if (i == 0) isRoot = sign == 0;
                    if (sign == 0 && side == 0) continue;
                    if (sign == 0)
                    {
                        var derivative = members[i];
                        int order = 0;
                        while (sign == 0 && derivative.Length > 1)
                        {
                            derivative = Differentiate(derivative);
                            ++order;
                            sign = EvaluateSign(derivative, x);
                        }
                        if (sign == 0) Fail(RootFailureKind.NumericalRootFailure, "Zero Sturm member");
                        if (side < 0 && (order & 1) != 0) sign = -sign;
                    }
                    if (last != 0 && last != sign) ++changes;
                    last = sign;
                }
                return changes;
            }
        }
    }
}
