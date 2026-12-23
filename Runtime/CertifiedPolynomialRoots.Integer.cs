using System;
using System.Numerics;

namespace Reusable.PolynomialRoots
{
    /// <summary>将 binary64 系数视为精确有理数，用 Sturm 方法隔离实根。</summary>
    public static partial class CertifiedPolynomialRoots
    {
        // Clearing positive denominators and dividing by positive content
        // preserves every root AND the sign of the polynomial everywhere.
        // Never make a Sturm member monic: that could reverse its sign.
        private static Fraction[] PrimitivePolynomial(Fraction[] source)
        {
            source = Trim(source);
            BigInteger denominator = BigInteger.One;
            foreach (Fraction coefficient in source)
            {
                denominator = denominator /
                    BigInteger.GreatestCommonDivisor(denominator,
                        coefficient.Denominator) * coefficient.Denominator;
                CheckBudget(denominator, BigInteger.One);
            }
            var integers = new BigInteger[source.Length];
            for (int i = 0; i < integers.Length; ++i)
            {
                integers[i] = source[i].Numerator *
                    (denominator / source[i].Denominator);
                CheckBudget(integers[i], BigInteger.One);
            }
            RemovePositiveContent(integers);
            return IntegerFractions(integers);
        }

        private static void RemovePositiveContent(BigInteger[] coefficients)
        {
            BigInteger content = BigInteger.Zero;
            foreach (BigInteger coefficient in coefficients)
            {
                content = BigInteger.GreatestCommonDivisor(content,
                    BigInteger.Abs(coefficient));
                if (content.IsOne) return;
            }
            if (content.IsZero) return;
            for (int i = 0; i < coefficients.Length; ++i)
                coefficients[i] /= content;
        }

        private static Fraction[] IntegerFractions(BigInteger[] coefficients)
        {
            int degree = coefficients.Length - 1;
            while (degree > 0 && coefficients[degree].IsZero) --degree;
            var result = new Fraction[degree + 1];
            for (int i = 0; i <= degree; ++i)
                result[i] = new Fraction(coefficients[i], BigInteger.One);
            return result;
        }

        // Positive pseudo-division: each elimination multiplies the current
        // remainder by |lead(divisor)|, then cancels its leading term. Thus
        // the returned primitive polynomial is a POSITIVE multiple of the
        // rational remainder. This is valid for either divisor orientation,
        // skipped degrees, repeated roots, and negative leading coefficients.
        private static Fraction[] PrimitiveRemainder(
            Fraction[] numerator, Fraction[] divisor)
        {
            if (IsZeroPolynomial(divisor))
                throw new InvalidOperationException("ROOT_ZERO_DIVISOR");
            int degree = divisor.Length - 1;
            var remainder = new BigInteger[numerator.Length];
            for (int i = 0; i < remainder.Length; ++i)
                remainder[i] = numerator[i].Numerator;
            BigInteger lead = divisor[degree].Numerator;
            BigInteger scale = BigInteger.Abs(lead);
            for (int shift = remainder.Length - 1 - degree; shift >= 0; --shift)
            {
                BigInteger top = remainder[degree + shift];
                if (top.IsZero) continue;
                BigInteger factor = lead.Sign > 0 ? top : -top;
                for (int i = 0; i <= degree + shift; ++i)
                    remainder[i] *= scale;
                for (int j = 0; j <= degree; ++j)
                    remainder[shift + j] -= factor * divisor[j].Numerator;
                foreach (BigInteger value in remainder)
                    CheckBudget(value, BigInteger.One);
                RemovePositiveContent(remainder);
            }
            return IntegerFractions(remainder);
        }

        // Homogeneous Horner evaluation at n/d, d>0. Only the sign is
        // needed by Sturm; constructing/reducing a Fraction at each Horner
        // step was unnecessary. All multipliers discarded here are positive.
        // General rational coefficients are supported without any rounding.
        private static int EvaluateSign(Fraction[] polynomial, Fraction at)
        {
            {
            if (at.IsZero) return polynomial[0].Sign;
            int last = polynomial.Length - 1;
            bool integral = true;
            for (int i = 0; i <= last; ++i)
                integral &= polynomial[i].Denominator.IsOne;
            if (integral && at.Denominator.IsPowerOfTwo)
            {
                // Sturm coefficients are primitive integers and every
                // binary64 endpoint / binary midpoint is dyadic. Multiplying
                // by d^k is an exact shift, not a general O(n*m) product of
                // a large integer with a mostly-zero power-of-two buffer.
                int exponent = PositiveIntegerBitLength(at.Denominator) - 1;
                int shift = 0;
                BigInteger value = polynomial[last].Numerator;
                for (int i = last - 1; i >= 0; --i)
                {
                    shift += exponent;
                    value = value * at.Numerator + (polynomial[i].Numerator << shift);
                    CheckBudget(value, BigInteger.One);
                }
                // Same exact-denominator budget as homogeneous evaluation.
                CheckBudget(BigInteger.One, BigInteger.One << shift);
                return value.Sign;
            }
            BigInteger numerator = polynomial[last].Numerator;
            BigInteger coefficientDenominator = polynomial[last].Denominator;
            BigInteger power = BigInteger.One;
            for (int i = last - 1; i >= 0; --i)
            {
                power *= at.Denominator;
                Fraction coefficient = polynomial[i];
                numerator = numerator * at.Numerator * coefficient.Denominator +
                    coefficient.Numerator * coefficientDenominator * power;
                coefficientDenominator *= coefficient.Denominator;
                CheckBudget(numerator, coefficientDenominator * power);
            }
            return numerator.Sign;
        
            }
        }

        private static int PositiveIntegerBitLength(BigInteger value)
        {
            byte[] bytes = value.ToByteArray();
            int last = bytes.Length - 1;
            while (last > 0 && bytes[last] == 0) --last;
            int bits = last * 8;
            byte top = bytes[last];
            while (top != 0) { ++bits; top >>= 1; }
            return bits;
        }
    }
}
