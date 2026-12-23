using System;
using System.Collections.Generic;

namespace Reusable.PolynomialRoots
{
    /// <summary>近似策略；各容差和迭代数必须为正。</summary>
    public readonly struct PolynomialRootPolicy
    {
        /// <summary>降阶系数容差。</summary>
        public readonly double
            CoefficientTolerance;

        /// <summary>残差容差。</summary>
        public readonly double
            ValueTolerance;

        /// <summary>近似根去重容差。</summary>
        public readonly double
            RootMergeTolerance;

        /// <summary>二分迭代上限。</summary>
        public readonly int
            BisectionIterations;


        /// <summary>近似策略；各容差和迭代数必须为正。</summary>
        /// <param name="coefficientTolerance">降阶的系数容差。</param>
        /// <param name="valueTolerance">残差阈值。</param>
        /// <param name="rootMergeTolerance">近似根去重阈值。</param>
        /// <param name="bisectionIterations">二分迭代上限。</param>
        public PolynomialRootPolicy(
            double coefficientTolerance,
            double valueTolerance,
            double rootMergeTolerance,
            int bisectionIterations)
        {
            if (
                double.IsNaN(coefficientTolerance) || double.IsInfinity(coefficientTolerance) || coefficientTolerance <= 0d ||
                double.IsNaN(valueTolerance) || double.IsInfinity(valueTolerance) || valueTolerance <= 0d ||
                double.IsNaN(rootMergeTolerance) || double.IsInfinity(rootMergeTolerance) || rootMergeTolerance <= 0d ||
                bisectionIterations <= 0
            )
            {
                throw new ArgumentOutOfRangeException(
                    nameof(coefficientTolerance),
                    "Polynomial root policy must contain positive values."
                );
            }


            CoefficientTolerance =
                coefficientTolerance;

            ValueTolerance =
                valueTolerance;

            RootMergeTolerance =
                rootMergeTolerance;

            BisectionIterations =
                bisectionIterations;
        }
    }


    /// <summary>近似求解区间内实根。</summary>
    public static class PolynomialRootSolver
    {
        /// <summary>近似求根，成功后按升序替换结果；失败保留原结果。</summary>
        /// <param name="coefficients">常数项到最高次项，1 至 5 个系数。</param>
        /// <param name="min">区间左端点。</param>
        /// <param name="max">区间右端点。</param>
        /// <param name="results">调用方提供的结果列表。</param>
        /// <param name="policy">非默认、正容差策略。</param>
        /// <param name="workspace">可选独占工作区，null 时新建。</param>
        /// <remarks>Approximate real roots in [min,max], ascending coefficients. Replaces results only on success. Workspace instance must not be shared concurrently. For certified root counts/enclosures use CertifiedPolynomialRoots.Isolate.</remarks>
        public static void FindRoots(double[] coefficients, double min, double max,
            List<double> results, PolynomialRootPolicy policy,
            PolynomialRootWorkspace workspace = null)
        {
            if (coefficients == null) throw new ArgumentNullException(nameof(coefficients));
            if (results == null) throw new ArgumentNullException(nameof(results));
            if (coefficients.Length < 1 || coefficients.Length > 5)
                throw new ArgumentOutOfRangeException(nameof(coefficients));
            if (double.IsInfinity(max-min) || double.IsNaN(max-min) || min > max)
                throw new ArgumentOutOfRangeException(nameof(max));
            if (policy.CoefficientTolerance <= 0 || policy.ValueTolerance <= 0 ||
                policy.RootMergeTolerance <= 0 || policy.BisectionIterations <= 0)
                throw new ArgumentException("Use an initialized policy.", nameof(policy));
            workspace = workspace ?? new PolynomialRootWorkspace();
            var staged = workspace.PrepareTopLevelRoots();
            CollectRoots(coefficients, coefficients.Length-1, min, max, policy, staged, workspace);
            staged.Sort();
            results.Clear();
            results.AddRange(staged);
        }

        private const int CachedPointValueCapacity =
            32;


        internal static void CollectRoots(
            double[] coefficients,
            int degree,
            double minTime,
            double maxTime,
            PolynomialRootPolicy policy,
            List<double> roots)
        {
            CollectRootsCore(
                coefficients,
                degree,
                minTime,
                maxTime,
                policy,
                roots,

                workspace:
                    null,

                recursionDepth:
                    0,

                allowWorkspace:
                    false
            );
        }


        internal static void CollectRoots(
            double[] coefficients,
            int degree,
            double minTime,
            double maxTime,
            PolynomialRootPolicy policy,
            List<double> roots,
            PolynomialRootWorkspace workspace)
        {
            bool allowWorkspace =
                workspace != null &&
                workspace
                    .SupportsRequestedDegree(
                        degree
                    );


            CollectRootsCore(
                coefficients,
                degree,
                minTime,
                maxTime,
                policy,
                roots,
                workspace,
                recursionDepth:
                    0,
                allowWorkspace
            );
        }


        private static void CollectRootsCore(
            double[] coefficients,
            int degree,
            double minTime,
            double maxTime,
            PolynomialRootPolicy policy,
            List<double> roots,
            PolynomialRootWorkspace workspace,
            int recursionDepth,
            bool allowWorkspace)
        {
            if (coefficients == null)
            {
                throw new ArgumentNullException(
                    nameof(coefficients)
                );
            }


            if (roots == null)
            {
                throw new ArgumentNullException(
                    nameof(roots)
                );
            }


            if (
                degree < 0 ||
                degree >= coefficients.Length
            )
            {
                throw new ArgumentOutOfRangeException(
                    nameof(degree)
                );
            }


            if (
                double.IsNaN(minTime) ||
                double.IsInfinity(minTime) ||
                double.IsNaN(maxTime) ||
                double.IsInfinity(maxTime) ||
                minTime > maxTime
            )
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxTime),
                    "Polynomial root interval must be finite and ordered."
                );
            }


            /*
             * Preserve coefficient validation before degree trimming.
             */
            for (
                int i = 0;
                i <= degree;
                i++
            )
            {
                if (
                    double.IsNaN(
                        coefficients[i]
                    ) ||
                    double.IsInfinity(
                        coefficients[i]
                    )
                )
                {
                    throw new RootIsolationException(RootFailureKind.NonFiniteNumeric, "Polynomial coefficient is non-finite.");
                }
            }


            while (
                degree > 0 &&
                Math.Abs(
                    coefficients[degree]
                ) <
                policy.CoefficientTolerance
            )
            {
                degree--;
            }


            if (degree == 0)
            {
                return;
            }


            // =========================================================
            // Linear
            // =========================================================

            if (degree == 1)
            {
                double root =
                    -coefficients[0] /
                    coefficients[1];


                if (
                    root >=
                        minTime &&

                    root <=
                        maxTime
                )
                {
                    AddUniqueRoot(
                        roots,
                        root,
                        policy.RootMergeTolerance
                    );
                }


                return;
            }


            // =========================================================
            // Derivative workspace
            // =========================================================

            double[] derivative;


            if (allowWorkspace)
            {
                derivative =
                    workspace
                        .GetDerivativeBuffer(
                            recursionDepth
                        );
            }
            else
            {
                derivative =
                    new double[degree];
            }


            for (
                int i = 1;
                i <= degree;
                i++
            )
            {
                derivative[i - 1] =
                    coefficients[i] *
                    i;
            }


            List<double> criticalPoints;


            if (allowWorkspace)
            {
                criticalPoints =
                    workspace
                        .PrepareCriticalPoints(
                            recursionDepth
                        );
            }
            else
            {
                criticalPoints =
                    new List<double>();
            }


            CollectRootsCore(
                derivative,
                degree - 1,
                minTime,
                maxTime,
                policy,
                criticalPoints,
                workspace,
                recursionDepth + 1,
                allowWorkspace
            );


            criticalPoints.Sort();


            List<double> points;


            if (allowWorkspace)
            {
                points =
                    workspace
                        .PreparePoints(
                            recursionDepth
                        );
            }
            else
            {
                points =
                    new List<double>();
            }


            points.Add(
                minTime
            );


            for (
                int i = 0;
                i < criticalPoints.Count;
                i++
            )
            {
                double point =
                    criticalPoints[i];


                if (
                    point >
                        minTime +
                        policy.RootMergeTolerance &&

                    point <
                        maxTime -
                        policy.RootMergeTolerance
                )
                {
                    points.Add(
                        point
                    );
                }
            }


            points.Add(
                maxTime
            );


            /*
             * Exact endpoint Evaluate reuse.
             *
             * Values only become reusable after the original Evaluate
             * succeeds.
             */
            Span<double> pointValues =
                stackalloc double[
                    CachedPointValueCapacity
                ];


            bool canReusePointValues =
                points.Count <=
                CachedPointValueCapacity;


            // =========================================================
            // Critical points themselves can be repeated roots.
            // =========================================================

            for (
                int i = 0;
                i < points.Count;
                i++
            )
            {
                double value =
                    Evaluate(
                        coefficients,
                        degree,
                        points[i]
                    );


                if (canReusePointValues)
                {
                    pointValues[i] =
                        value;
                }


                if (
                    Math.Abs(value) <=
                    policy.ValueTolerance
                )
                {
                    AddUniqueRoot(
                        roots,
                        points[i],
                        policy.RootMergeTolerance
                    );
                }
            }


            // =========================================================
            // Monotonic intervals
            // =========================================================

            for (
                int i = 0;
                i < points.Count - 1;
                i++
            )
            {
                double left =
                    points[i];

                double right =
                    points[i + 1];


                double leftValue;
                double rightValue;


                if (canReusePointValues)
                {
                    leftValue =
                        pointValues[i];

                    rightValue =
                        pointValues[i + 1];
                }
                else
                {
                    leftValue =
                        Evaluate(
                            coefficients,
                            degree,
                            left
                        );


                    rightValue =
                        Evaluate(
                            coefficients,
                            degree,
                            right
                        );
                }


                if (
                    leftValue == 0d || rightValue == 0d || (leftValue > 0d) == (rightValue > 0d)
                )
                {
                    continue;
                }


                double root =
                    BisectRoot(
                        coefficients,
                        degree,
                        left,
                        right,
                        policy,

                        hasInitialLeftValue:
                            canReusePointValues,

                        initialLeftValue:
                            leftValue
                    );


                AddUniqueRoot(
                    roots,
                    root,
                    policy.RootMergeTolerance
                );
            }
        }


        private static double BisectRoot(
    double[] coefficients,
    int degree,
    double left,
    double right,
    PolynomialRootPolicy policy,
    bool hasInitialLeftValue,
    double initialLeftValue)
        {
            double leftValue;


            if (hasInitialLeftValue)
            {
                leftValue =
                    initialLeftValue;
            }
            else
            {
                leftValue =
                    Evaluate(
                        coefficients,
                        degree,
                        left
                    );
            }


            /*
             * Cache only the immediately previous successful
             * middle evaluation.
             *
             * Raw IEEE-754 bits preserve +0 / -0 distinction.
             */
            bool hasPreviousSuccessfulMiddle =
                false;


            long previousSuccessfulMiddleBits =
                0L;


            double previousSuccessfulMiddleValue =
                0d;


            for (
                int i = 0;
                i < policy.BisectionIterations;
                i++
            )
            {
                double middle =
                    left + (right - left) * 0.5d;


                long middleBits =
                    BitConverter
                        .DoubleToInt64Bits(
                            middle
                        );


                bool sameMiddleBits =
                    hasPreviousSuccessfulMiddle &&
                    middleBits ==
                        previousSuccessfulMiddleBits;


                double middleValue;


                if (sameMiddleBits)
                {
                    middleValue =
                        previousSuccessfulMiddleValue;
                }
                else
                {
                    middleValue =
                        Evaluate(
                            coefficients,
                            degree,
                            middle
                        );


                    /*
                     * Publish only after successful Evaluate.
                     */
                    previousSuccessfulMiddleBits =
                        middleBits;


                    previousSuccessfulMiddleValue =
                        middleValue;


                    hasPreviousSuccessfulMiddle =
                        true;
                }


                /*
                 * Preserve the original multiplication / comparison and
                 * endpoint-update semantics for this iteration.
                 */
                if (
                    middleValue == 0d || (leftValue > 0d) != (middleValue > 0d)
                )
                {
                    right =
                        middle;
                }
                else
                {
                    left =
                        middle;


                    leftValue =
                        middleValue;
                }


                /*
                 * Bisection midpoint stagnation.
                 *
                 * Bit-exact stagnation termination.
                 *
                 * IMPORTANT:
                 *
                 * We exit only AFTER executing the complete original branch
                 * for the first iteration whose midpoint is bit-identical to
                 * the immediately preceding successfully-evaluated midpoint.
                 *
                 * At this point no later configured bisection iteration can
                 * modify left, right, or leftValue:
                 *
                 * - the same IEEE-754 midpoint will be regenerated;
                 * - the cached middleValue is the same exact double;
                 * - the same endpoint update is therefore repeated;
                 * - no later Evaluate call would occur in the original path.
                 *
                 * Consequently the final:
                 *
                 *     (left + right) * 0.5
                 *
                 * is bit-identical to the result after executing all remaining
                 * configured iterations.
                 *
                 * This does NOT change:
                 *
                 * - BisectionIterations policy;
                 * - coefficient/value/root-merge tolerances;
                 * - the first occurrence of any Evaluate;
                 * - NumericalRootFailure ordering;
                 * - root insertion / merge ordering;
                 * - Root ordering semantics.
                 */
                if (sameMiddleBits)
                {
                    break;
                }
            }


            return
                left + (right - left) * 0.5d;
        }


        private static double Evaluate(
            double[] coefficients,
            int degree,
            double value)
        {
            double result =
                coefficients[degree];


            /*
             * Frozen Horner operation order.
             */
            for (
                int i = degree - 1;
                i >= 0;
                i--
            )
            {
                result =
                    result *
                    value +
                    coefficients[i];
            }


            if (
                double.IsNaN(result) ||
                double.IsInfinity(result)
            )
            {
                throw new RootIsolationException(RootFailureKind.NumericalRootFailure, "Polynomial evaluation became non-finite.");
            }


            return result;
        }


        private static void AddUniqueRoot(
            List<double> roots,
            double root,
            double mergeTolerance)
        {
            if (
                double.IsNaN(root) ||
                double.IsInfinity(root)
            )
            {
                throw new RootIsolationException(RootFailureKind.NumericalRootFailure, "Polynomial root is non-finite.");
            }


            for (
                int i = 0;
                i < roots.Count;
                i++
            )
            {
                if (
                    Math.Abs(
                        roots[i] -
                        root
                    ) <=
                    mergeTolerance
                )
                {
                    return;
                }
            }


            roots.Add(
                root
            );
        }
    }
}
