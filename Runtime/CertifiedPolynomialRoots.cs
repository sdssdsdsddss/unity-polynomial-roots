using System;
using System.Collections.Generic;
using System.Numerics;

namespace Reusable.PolynomialRoots
{
    /// <summary>将 binary64 系数视为精确有理数，用 Sturm 方法隔离实根。</summary>
    /// <remarks>Exact binary64-coefficient real-root isolation. Maximum polynomial degree: 4.  Engine-independent, exact arithmetic on binary64 coefficients.  Rational arithmetic and Sturm counting are exact. Root interval endpoints use double.</remarks>
    public static partial class CertifiedPolynomialRoots
    {
        /// <summary>包含一个不同实根的 double 闭区间。</summary>
        public readonly struct RootBracket
        {
            /// <summary>根区间左端点。</summary>
            public readonly double Lower;
            /// <summary>根区间右端点。</summary>
            public readonly double Upper;

            /// <summary>包含一个不同实根的 double 闭区间。</summary>
            /// <param name="lower">左端点。</param>
            /// <param name="upper">右端点。</param>
            public RootBracket(double lower, double upper)
            {
                Lower = lower;
                Upper = upper;
            }

            /// <summary>两端点相等时为 true。</summary>
            public bool IsExactlyRepresentable =>
                Lower == Upper;
        }

        private const int MaximumDegree = 4;
        private const int MaximumWorkIntervals = 16384;
        private const int MaximumIntegerBytes = 16384;

        private static readonly Fraction Zero =
            new Fraction(BigInteger.Zero, BigInteger.One);

        private static readonly Fraction One =
            new Fraction(BigInteger.One, BigInteger.One);

        private static readonly BigInteger[] BinaryPowersOfTwo =
            BuildBinaryPowersOfTwo();

        private static BigInteger[] BuildBinaryPowersOfTwo()
        {
            var powers = new BigInteger[1075];
            powers[0] = BigInteger.One;
            for (int i = 1; i < powers.Length; ++i)
                powers[i] = powers[i - 1] << 1;
            return powers;
        }

        internal readonly struct Fraction
        {
            internal readonly BigInteger Numerator;
            internal readonly BigInteger Denominator;

            internal bool IsZero => Numerator.IsZero;
            internal int Sign => Numerator.Sign;

            internal Fraction(
                BigInteger numerator,
                BigInteger denominator)
            {
                if (denominator.IsZero)
                {
                    throw new InvalidOperationException(
                        "ROOT_ZERO_DENOMINATOR");
                }

                if (denominator.Sign < 0)
                {
                    numerator = -numerator;
                    denominator = -denominator;
                }

                if (numerator.IsZero || denominator.IsOne)
                {
                    Numerator = numerator;
                    Denominator = numerator.IsZero ? BigInteger.One : denominator;
                    CheckBudget(Numerator, Denominator);
                    return;
                }

                BigInteger gcd =
                    BigInteger.GreatestCommonDivisor(
                        BigInteger.Abs(numerator),
                        denominator);

                Numerator = numerator / gcd;
                Denominator = denominator / gcd;

                CheckBudget(Numerator, Denominator);
            }

            private Fraction(BigInteger numerator, BigInteger denominator,
                bool alreadyReduced)
            {
                Numerator = numerator;
                Denominator = denominator;
                CheckBudget(numerator, denominator);
            }

            internal static Fraction FromDouble(double value)
            {
            {
                if (!IsFinite(value))
                {
                    Fail(
                        RootFailureKind.NonFiniteNumeric,
                        "ROOT_NONFINITE_COEFFICIENT");
                }

                long raw =
                    BitConverter.DoubleToInt64Bits(value);

                long mantissa =
                    raw & 0x000fffffffffffffL;

                int exponentBits =
                    (int)((raw >> 52) & 0x7ffL);

                if (exponentBits != 0)
                {
                    mantissa |= 1L << 52;
                }

                if (raw < 0)
                {
                    mantissa = -mantissa;
                }

                if (mantissa == 0)
                {
                    return Zero;
                }

                int shift = exponentBits == 0
                    ? -1074
                    : exponentBits - 1075;

                // A binary64 value is mantissa * 2^shift. Strip powers of
                // two using the original 53-bit integer, so its reduced
                // rational needs neither BigInteger GCD nor a global cache.
                // This also avoids cross-worker dictionary Count locks.
                while ((mantissa & 1L) == 0L)
                {
                    mantissa >>= 1;
                    ++shift;
                }
                return shift >= 0
                    ? new Fraction(new BigInteger(mantissa) << shift,
                        BigInteger.One, true)
                    : new Fraction(new BigInteger(mantissa),
                        BinaryPowersOfTwo[-shift], true);
            
            }
        }

            // C# operator overloads must be public static.

            public static Fraction operator +(
                Fraction a,
                Fraction b)
            {
                if (a.IsZero) return b;
                if (b.IsZero) return a;
                if (a.Denominator == b.Denominator)
                    return new Fraction(a.Numerator + b.Numerator, a.Denominator);
                return new Fraction(
                    a.Numerator * b.Denominator +
                    b.Numerator * a.Denominator,
                    a.Denominator * b.Denominator);
            }

            public static Fraction operator -(
                Fraction a,
                Fraction b)
            {
                if (b.IsZero) return a;
                if (a.IsZero) return -b;
                if (a.Denominator == b.Denominator)
                    return new Fraction(a.Numerator - b.Numerator, a.Denominator);
                return new Fraction(
                    a.Numerator * b.Denominator -
                    b.Numerator * a.Denominator,
                    a.Denominator * b.Denominator);
            }

            public static Fraction operator -(Fraction a)
            {
                return new Fraction(
                    -a.Numerator,
                    a.Denominator, true);
            }

            public static Fraction operator *(
                Fraction a,
                Fraction b)
            {
                if (a.IsZero || b.IsZero) return Zero;
                if (a.Numerator.IsOne && a.Denominator.IsOne) return b;
                if (b.Numerator.IsOne && b.Denominator.IsOne) return a;
                return new Fraction(
                    a.Numerator * b.Numerator,
                    a.Denominator * b.Denominator);
            }

            public static Fraction operator /(
                Fraction a,
                Fraction b)
            {
                if (b.IsZero)
                {
                    throw new InvalidOperationException(
                        "ROOT_DIVIDE_BY_ZERO");
                }

                if (a.IsZero) return Zero;
                if (b.Numerator.IsOne && b.Denominator.IsOne) return a;

                return new Fraction(
                    a.Numerator * b.Denominator,
                    a.Denominator * b.Numerator);
            }
        }

        private readonly struct WorkInterval
        {
            internal readonly double Left;
            internal readonly double Right;
            internal readonly int LeftVariation;
            internal readonly int RightVariation;
            internal readonly bool RightIsRoot;
            internal int RootCount => LeftVariation - RightVariation;

            internal WorkInterval(
                double left,
                double right,
                int leftVariation, int rightVariation, bool rightIsRoot)
            {
                Left = left;
                Right = right;
                LeftVariation = leftVariation;
                RightVariation = rightVariation;
                RightIsRoot = rightIsRoot;
            }
        }

        /// <summary>精确隔离不同实根；超出数值或工作预算时抛出异常。成功替换结果列表。</summary>
        /// <param name="coefficientsAscending">升序系数数组，1 至 5 项。</param>
        /// <param name="minTime">闭区间左端点。</param>
        /// <param name="maxTime">闭区间右端点。</param>
        /// <param name="roots">调用方传入的根区间列表。</param>
        /// <remarks>Returns sorted distinct root enclosures inside the closed interval [minTime, maxTime].  Does not merge distinct nearby roots.</remarks>
        public static void Isolate(
            double[] coefficientsAscending,
            double minTime,
            double maxTime,
            List<RootBracket> roots)
        {
            if (coefficientsAscending == null)
            {
                throw new ArgumentNullException(
                    nameof(coefficientsAscending));
            }

            if (roots == null)
            {
                throw new ArgumentNullException(
                    nameof(roots));
            }

            if (coefficientsAscending.Length == 0 ||
                coefficientsAscending.Length > MaximumDegree + 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(coefficientsAscending));
            }

            if (!IsFinite(minTime) ||
                !IsFinite(maxTime) ||
                minTime > maxTime ||
                !IsFinite(maxTime - minTime))
            {
                Fail(
                    RootFailureKind.InvalidInterval,
                    "ROOT_INVALID_INTERVAL");
            }

            var input =
                new Fraction[coefficientsAscending.Length];

            for (int i = 0; i < input.Length; i++)
            {
                input[i] =
                    Fraction.FromDouble(
                        coefficientsAscending[i]);
            }

            IsolateRationalPolynomial(input, minTime, maxTime, roots);
        }

        // Common exact Sturm back-end. The legacy API still receives
        // already-rounded double coefficients; the feature-specific API
        // below builds all coefficients from the original binary64 inputs.
        private static void IsolateRationalPolynomial(
            Fraction[] input,
            double minTime,
            double maxTime,
            List<RootBracket> roots)
        {
            IsolateRationalPolynomial(input, minTime, maxTime, roots,
                out _);
        }

        // The exact root comparison needs this very same Sturm chain to certify
        // its unique bracket and to compare later roots. Retain the chain
        // built for isolation instead of rebuilding the identical exact
        // rational polynomial for every published root certificate.
        private static void IsolateRationalPolynomial(
            Fraction[] input,
            double minTime,
            double maxTime,
            List<RootBracket> roots,
            out SturmChain isolationSturm)
        {
            {
            isolationSturm = null;
            // Do not publish partial results on failure.
            var staged =
                new List<RootBracket>(MaximumDegree);

            Fraction[] polynomial = PrimitivePolynomial(input);

            if (polynomial.Length == 1)
            {
                if (polynomial[0].IsZero)
                {
                    Fail(
                        RootFailureKind.NumericalRootFailure,
                        "ROOT_IDENTICALLY_ZERO_POLYNOMIAL");
                }

                roots.Clear();
                return;
            }

            Fraction[] derivative =
                Differentiate(polynomial);

            Fraction[] gcd =
                Gcd(polynomial, derivative);

            Divide(
                polynomial,
                gcd,
                out Fraction[] squareFree,
                out Fraction[] remainder);

            if (!IsZeroPolynomial(remainder))
            {
                Fail(
                    RootFailureKind.NumericalRootFailure,
                    "ROOT_SQUAREFREE_DIVISION_FAILED");
            }

            var chain =
                MakeSturmChain(Trim(squareFree));
            isolationSturm = chain;

            Fraction leftR =
                Fraction.FromDouble(minTime);

            Fraction rightR =
                Fraction.FromDouble(maxTime);

            int initialLeftVariation = chain.VariationAt(leftR, 0, out bool leftIsRoot);
            int initialRightVariation = chain.VariationAt(rightR, 0, out bool rightIsRoot);
            if (leftIsRoot)
            {
                staged.Add(
                    new RootBracket(minTime, minTime));
            }

            if (minTime == maxTime)
            {
                roots.Clear();
                roots.AddRange(staged);
                return;
            }

            int total =
                initialLeftVariation - initialRightVariation;

            if (total < 0 ||
                total > polynomial.Length - 1)
            {
                Fail(
                    RootFailureKind.NumericalRootFailure,
                    "ROOT_INVALID_STURM_COUNT");
            }

            var intervals =
                new Stack<WorkInterval>();

            intervals.Push(
                new WorkInterval(
                    minTime,
                    maxTime,
                    initialLeftVariation, initialRightVariation, rightIsRoot));

            int examined = 0;

            while (intervals.Count != 0)
            {
                if (++examined > MaximumWorkIntervals)
                {
                    Fail(
                        RootFailureKind.GuardExceeded,
                        "ROOT_ISOLATION_BUDGET_EXCEEDED");
                }

                WorkInterval next =
                    intervals.Pop();

                if (next.RootCount == 0)
                {
                    continue;
                }

                // A root exactly on the right endpoint.
                if (next.RootCount == 1 && next.RightIsRoot)
                {
                    staged.Add(
                        new RootBracket(
                            next.Right,
                            next.Right));

                    continue;
                }

                double middle =
                    next.Left +
                    (next.Right - next.Left) * 0.5d;

                if (middle <= next.Left ||
                    middle >= next.Right)
                {
                    if (next.RootCount != 1)
                    {
                        Fail(
                            RootFailureKind.NumericalRootFailure,
                            "ROOT_AMBIGUOUS_REPRESENTABLE_ORDER");
                    }

                    staged.Add(
                        new RootBracket(
                            next.Left,
                            next.Right));

                    continue;
                }

                int middleVariation = chain.VariationAt(
                    Fraction.FromDouble(middle), 0, out bool middleIsRoot);
                int leftCount = next.LeftVariation - middleVariation;

                int rightCount =
                    next.RootCount - leftCount;

                if (leftCount < 0 ||
                    rightCount < 0 ||
                    leftCount + rightCount != next.RootCount)
                {
                    Fail(
                        RootFailureKind.NumericalRootFailure,
                        "ROOT_SPLIT_COUNT_MISMATCH");
                }

                // LIFO: process left half first.
                intervals.Push(
                    new WorkInterval(
                        middle,
                        next.Right,
                        middleVariation, next.RightVariation, next.RightIsRoot));

                intervals.Push(
                    new WorkInterval(
                        next.Left,
                        middle,
                        next.LeftVariation, middleVariation, middleIsRoot));
            }

            roots.Clear();
            roots.AddRange(staged);
        
            }
        }


        private static SturmChain MakeSturmChain(
            Fraction[] squareFree)
        {
            {
            squareFree = PrimitivePolynomial(squareFree);
            var chain = new SturmChain(squareFree,
                PrimitivePolynomial(Differentiate(squareFree)));

            while (!IsZeroPolynomial(
                chain[chain.Count - 1]))
            {
                Fraction[] a =
                    chain[chain.Count - 2];

                Fraction[] b =
                    chain[chain.Count - 1];

                Fraction[] remainder = PrimitiveRemainder(a, b);

                if (IsZeroPolynomial(remainder))
                {
                    break;
                }

                for (int i = 0;
                     i < remainder.Length;
                     i++)
                {
                    remainder[i] =
                        -remainder[i];
                }

                chain.Add(Trim(remainder));

                if (chain.Count > MaximumDegree + 2)
                {
                    Fail(
                        RootFailureKind.GuardExceeded,
                        "ROOT_STURM_CHAIN_GUARD");
                }
            }

            return chain;
        
            }
        }

        private static int Variation(
            SturmChain chain,
            Fraction at)
        {
            return chain.VariationAt(at, 0);
        }

        private static Fraction Evaluate(
            Fraction[] polynomial,
            Fraction at)
        {
            Fraction result =
                polynomial[polynomial.Length - 1];

            for (int i = polynomial.Length - 2;
                 i >= 0;
                 i--)
            {
                result =
                    result * at +
                    polynomial[i];
            }

            return result;
        }

        private static Fraction[] Gcd(
            Fraction[] a,
            Fraction[] b)
        {
            {
            a = PrimitivePolynomial(a);
            b = PrimitivePolynomial(b);
            while (!IsZeroPolynomial(b))
            {
                Fraction[] remainder = PrimitiveRemainder(a, b);

                a = b;
                b = remainder;
            }

            Fraction leading =
                a[a.Length - 1];

            for (int i = 0;
                 i < a.Length;
                 i++)
            {
                a[i] =
                    a[i] / leading;
            }

            return a;
        
            }
        }

        private static void Divide(
            Fraction[] numerator,
            Fraction[] divisor,
            out Fraction[] quotient,
            out Fraction[] remainder)
        {
            {
            if (IsZeroPolynomial(divisor))
            {
                throw new InvalidOperationException(
                    "ROOT_ZERO_DIVISOR");
            }

            int n = numerator.Length - 1;
            int d = divisor.Length - 1;

            quotient =
                new Fraction[Math.Max(1, n - d + 1)];

            for (int i = 0;
                 i < quotient.Length;
                 i++)
            {
                quotient[i] = Zero;
            }

            remainder =
                (Fraction[])numerator.Clone();

            for (int shift = n - d;
                 shift >= 0;
                 shift--)
            {
                Fraction factor =
                    remainder[d + shift] /
                    divisor[d];

                quotient[shift] = factor;

                for (int j = 0;
                     j <= d;
                     j++)
                {
                    remainder[shift + j] =
                        remainder[shift + j] -
                        factor * divisor[j];
                }
            }

            quotient = Trim(quotient);
            remainder = Trim(remainder);
        
            }
        }

        private static Fraction[] Differentiate(
            Fraction[] polynomial)
        {
            if (polynomial.Length == 1)
            {
                return new[] { Zero };
            }

            var derivative =
                new Fraction[polynomial.Length - 1];

            for (int i = 1;
                 i < polynomial.Length;
                 i++)
            {
                derivative[i - 1] =
                    polynomial[i] *
                    new Fraction(
                        new BigInteger(i),
                        BigInteger.One);
            }

            return Trim(derivative);
        }

        private static Fraction[] Trim(
            Fraction[] polynomial)
        {
            int degree =
                polynomial.Length - 1;

            while (degree > 0 &&
                   polynomial[degree].IsZero)
            {
                degree--;
            }

            if (degree + 1 ==
                polynomial.Length)
            {
                return polynomial;
            }

            var result =
                new Fraction[degree + 1];

            Array.Copy(
                polynomial,
                result,
                result.Length);

            return result;
        }

        private static bool IsZeroPolynomial(
            Fraction[] polynomial)
        {
            return polynomial.Length == 1 &&
                   polynomial[0].IsZero;
        }

        private static void CheckBudget(
            BigInteger numerator,
            BigInteger denominator)
        {
            if (numerator.ToByteArray().Length >
                    MaximumIntegerBytes ||
                denominator.ToByteArray().Length >
                    MaximumIntegerBytes)
            {
                Fail(
                    RootFailureKind.GuardExceeded,
                    "ROOT_EXACT_INTEGER_BUDGET_EXCEEDED");
            }
        }

        private static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        private static void Fail(RootFailureKind kind, string detail) => throw new RootIsolationException(kind, detail);
    }
}
