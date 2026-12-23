# 多项式实根求解 · API 使用手册

求解给定区间内四次及以下多项式实根，提供快速近似和精确根区间两种选择。
## 公共接口

### `Runtime/CertifiedPolynomialRoots.Integer.cs`

`public static partial class CertifiedPolynomialRoots`

将 binary64 系数视为精确有理数，用 Sturm 方法隔离实根。


### `Runtime/CertifiedPolynomialRoots.Sturm.cs`

`public static partial class CertifiedPolynomialRoots`

将 binary64 系数视为精确有理数，用 Sturm 方法隔离实根。


### `Runtime/CertifiedPolynomialRoots.cs`

`public static partial class CertifiedPolynomialRoots`

将 binary64 系数视为精确有理数，用 Sturm 方法隔离实根。


`public readonly struct RootBracket`

包含一个不同实根的 double 闭区间。


`public readonly double Lower;`

根区间左端点。


`public readonly double Upper;`

根区间右端点。


`public RootBracket(double lower, double upper)`

包含一个不同实根的 double 闭区间。

- `lower`：左端点。
- `upper`：右端点。

`public bool IsExactlyRepresentable`

两端点相等时为 true。


`public static void Isolate( double[] coefficientsAscending, double minTime, double maxTime, List<RootBracket> roots)`

精确隔离不同实根；超出数值或工作预算时抛出异常。成功替换结果列表。

- `coefficientsAscending`：升序系数数组，1 至 5 项。
- `minTime`：闭区间左端点。
- `maxTime`：闭区间右端点。
- `roots`：调用方传入的根区间列表。

### `Runtime/PolynomialRootSolver.cs`

`public readonly struct PolynomialRootPolicy`

近似策略；各容差和迭代数必须为正。


`public readonly double CoefficientTolerance;`

降阶系数容差。


`public readonly double ValueTolerance;`

残差容差。


`public readonly double RootMergeTolerance;`

近似根去重容差。


`public readonly int BisectionIterations;`

二分迭代上限。


`public PolynomialRootPolicy( double coefficientTolerance, double valueTolerance, double rootMergeTolerance, int bisectionIterations)`

近似策略；各容差和迭代数必须为正。

- `coefficientTolerance`：降阶的系数容差。
- `valueTolerance`：残差阈值。
- `rootMergeTolerance`：近似根去重阈值。
- `bisectionIterations`：二分迭代上限。

`public static class PolynomialRootSolver`

近似求解区间内实根。


`public static void FindRoots(double[] coefficients, double min, double max, List<double> results, PolynomialRootPolicy policy, PolynomialRootWorkspace workspace = null)`

近似求根，成功后按升序替换结果；失败保留原结果。

- `coefficients`：常数项到最高次项，1 至 5 个系数。
- `min`：区间左端点。
- `max`：区间右端点。
- `results`：调用方提供的结果列表。
- `policy`：非默认、正容差策略。
- `workspace`：可选独占工作区，null 时新建。

### `Runtime/PolynomialRootWorkspace.cs`

`public sealed class PolynomialRootWorkspace`

可复用临时缓冲区；每个并发调用独占一份。


`public PolynomialRootWorkspace()`

可复用临时缓冲区；每个并发调用独占一份。


### `Runtime/RootIsolationException.cs`

`public enum RootFailureKind`

精确求根失败类别。


`public sealed class RootIsolationException : ArithmeticException`

精确求根失败详情。


`public RootFailureKind Kind`

失败类别。


`public RootIsolationException(RootFailureKind kind, string message) : base(message)`

精确求根失败详情。

- `kind`：失败类别。
- `message`：诊断信息。

## 快速集成与预期结果
新建空物体，挂示例脚本并 Play。Console 应显示约 1.41421356 和包围该根的区间。
## 生命周期与限制
详见主 README 的使用契约、参数单位及验证说明。所有示例预期值尚未在 Unity Editor 实机运行。
