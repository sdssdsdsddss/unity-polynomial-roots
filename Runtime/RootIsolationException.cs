using System;
namespace Reusable.PolynomialRoots
{
    /// <summary>精确求根失败类别。</summary>
    public enum RootFailureKind { NonFiniteNumeric, InvalidInterval, NumericalRootFailure, GuardExceeded }
    /// <summary>精确求根失败详情。</summary>
    public sealed class RootIsolationException : ArithmeticException
    {
        /// <summary>失败类别。</summary>
        public RootFailureKind Kind { get; }
        /// <summary>精确求根失败详情。</summary>
        /// <param name="kind">失败类别。</param>
        /// <param name="message">诊断信息。</param>
        public RootIsolationException(RootFailureKind kind, string message) : base(message) { Kind = kind; }
    }
}
