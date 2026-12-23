using System;
using System.Collections.Generic;

namespace Reusable.PolynomialRoots
{
    /// <summary>可复用临时缓冲区；每个并发调用独占一份。</summary>
    /// <remarks>Reusable execution-only workspace for bounded polynomial root isolation.  IMPORTANT:  - This is not Physics state. - It does not cache roots across candidates. - It does not cache values across authoritative snapshots. - It does not alter root acceptance or ordering. - One caller owns each workspace instance. - Do not share a workspace across simultaneous calls.  Quartic callers use degree &lt;= 4. The solver retains its allocation fallback for larger degrees.</remarks>
    public sealed class PolynomialRootWorkspace
    {
        internal const int MaximumSupportedDegree =
            4;

        /*
         * Conservative empty-output R4 bound is <= 29.
         *
         * Capacity 32 is only an initial List capacity.
         * List growth is still legal and is never truncated.
         */
        private const int InitialListCapacity =
            32;


        private readonly double[][]
            derivativeBuffers;

        private readonly List<double>[]
            criticalPointBuffers;

        private readonly List<double>[]
            pointBuffers;


        private readonly double[]
            topLevelCoefficients;

        private readonly List<double>
            topLevelRoots;


        /// <summary>可复用临时缓冲区；每个并发调用独占一份。</summary>
        public PolynomialRootWorkspace()
        {
            derivativeBuffers =
                new double[
                    MaximumSupportedDegree
                ][];

            criticalPointBuffers =
                new List<double>[
                    MaximumSupportedDegree
                ];

            pointBuffers =
                new List<double>[
                    MaximumSupportedDegree
                ];


            for (
                int i = 0;
                i < MaximumSupportedDegree;
                i++
            )
            {
                derivativeBuffers[i] =
                    new double[
                        MaximumSupportedDegree
                    ];

                criticalPointBuffers[i] =
                    new List<double>(
                        InitialListCapacity
                    );

                pointBuffers[i] =
                    new List<double>(
                        InitialListCapacity
                    );
            }


            topLevelCoefficients =
                new double[
                    MaximumSupportedDegree + 1
                ];

            topLevelRoots =
                new List<double>(
                    InitialListCapacity
                );
        }


        internal bool SupportsRequestedDegree(
            int degree)
        {
            return
                degree >= 0 &&
                degree <=
                    MaximumSupportedDegree;
        }


        internal double[]
            PrepareTopLevelCoefficients()
        {
            /*
             * Every caller overwrites all five
             * degree-4 coefficients before use.
             *
             * Deliberately do not clear the array.
             */
            return
                topLevelCoefficients;
        }


        internal List<double>
            PrepareTopLevelRoots()
        {
            topLevelRoots.Clear();

            return
                topLevelRoots;
        }


        internal double[]
            GetDerivativeBuffer(
                int recursionDepth)
        {
            ValidateRecursionDepth(
                recursionDepth
            );

            /*
             * The solver overwrites indices [0, degree).
             * Stale tail elements are never read.
             */
            return
                derivativeBuffers[
                    recursionDepth
                ];
        }


        internal List<double>
            PrepareCriticalPoints(
                int recursionDepth)
        {
            ValidateRecursionDepth(
                recursionDepth
            );


            List<double> result =
                criticalPointBuffers[
                    recursionDepth
                ];


            result.Clear();

            return result;
        }


        internal List<double>
            PreparePoints(
                int recursionDepth)
        {
            ValidateRecursionDepth(
                recursionDepth
            );


            List<double> result =
                pointBuffers[
                    recursionDepth
                ];


            result.Clear();

            return result;
        }


        private static void
            ValidateRecursionDepth(
                int recursionDepth)
        {
            if (
                recursionDepth < 0 ||
                recursionDepth >=
                    MaximumSupportedDegree
            )
            {
                throw new InvalidOperationException(
                    "Polynomial root workspace recursion depth exceeded its degree-4 execution contract."
                );
            }
        }
    }
}
