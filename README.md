# Polynomial Roots / 多项式实根求解

Find real roots of polynomials up to degree four inside a bounded interval. Includes approximate and certified modes.

求解给定区间内四次及以下多项式实根，提供快速近似和精确根区间两种选择。

**Unity target:** 2022.3 LTS / Unity 6 · **C#** · **MIT**

## Quick start / 快速开始

1. In Unity, open Window → Package Manager → + → Install package from git URL. Paste:

   `https://github.com/sdssdsdsddss/unity-polynomial-roots.git#v0.1.0`

   或下载 Release ZIP 后解压，选择 Add package from disk，选择根目录的 package.json。
2. Select the package → Samples → Import **Quick Start**. 选择包，导入 Quick Start 示例。
3. Attach to an empty GameObject and play. The console should show approximately 1.41421356 and a bracket containing that root.

新建空物体，挂示例脚本并 Play。Console 应显示约 1.41421356 和包围该根的区间。

完整示例脚本：

```csharp
using System.Collections.Generic;
using UnityEngine;
using Reusable.PolynomialRoots;
public class PolynomialRootsExample : MonoBehaviour
{
    void Start()
    {
        var values = new List<double>();
        var policy = new PolynomialRootPolicy(1e-15, 1e-10, 1e-9, 90);
        PolynomialRootSolver.FindRoots(new double[]{-2,0,1}, 0, 2, values, policy, new PolynomialRootWorkspace());
        Debug.Log($"Approximate root: {values[0]}");
        var brackets = new List<CertifiedPolynomialRoots.RootBracket>();
        CertifiedPolynomialRoots.Isolate(new double[]{-2,0,1}, 0, 2, brackets);
        Debug.Log($"Root interval: [{brackets[0].Lower}, {brackets[0].Upper}]");
    }
}
```

[API 使用手册（中文）](Documentation~/API.zh-CN.md) · [版本记录](CHANGELOG.md) · [MIT License](LICENSE)

> Validation status: standalone C# core tests passed; Unity Editor, rendering and sample Play mode have not yet been run. 以下为预期效果，不是 Unity 实机验证结果。

面向 Unity 的纯 C# 区间实根工具。一个包包含两种模式：可复用工作区的快速近似求根，以及 IEEE-754 double 输入的精确有理数 Sturm 根区间隔离。适合离线轨迹分析、动画曲线和数值模拟中的小次数方程；不是完整物理引擎。

## 安装
解压 ZIP，保留 package.json 所在层级。Unity 2022.3 LTS 或 Unity 6：Window → Package Manager → + → Add package from disk，选择解压目录内的 package.json。不需要额外资源、MonoBehaviour 或第三方插件。

## API
系数按常数项到最高次项排列，支持 0–4 次。例：x²−2 为 new double[]{-2,0,1}。

    using System.Collections.Generic;
    using Reusable.PolynomialRoots;

    var workspace = new PolynomialRootWorkspace(); // 每个工作线程/调用链独占
    var policy = new PolynomialRootPolicy(1e-15, 1e-10, 1e-9, 90);
    var approximate = new List<double>(4);
    PolynomialRootSolver.FindRoots(new double[]{-2,0,1}, 0, 2,
        approximate, policy, workspace);

    var enclosures = new List<CertifiedPolynomialRoots.RootBracket>(4);
    CertifiedPolynomialRoots.Isolate(new double[]{-2,0,1}, 0, 2, enclosures);
    var bracket = enclosures[0]; // [Lower, Upper] 包围 √2；恰可表示时 Lower==Upper

- 快速模式递归求导、按单调区间二分；复用系数、临界点和结果工作列表。ValueTolerance 衡量残差，RootMergeTolerance 控制去重，CoefficientTolerance 控制降阶。它们是近似策略而非严格根证明；过松可能误判近根，过严也可能遗漏近重根。返回有序近似值。不要在多个线程同时使用同一个 workspace。
- 精确模式将输入 double 视为它们实际表示的二进制有理数，使用平方自由分解、Sturm 符号变化和整数计算隔离不同实根，不合并近根；返回可表示的根围栏。若两个根无法用 double 端点分开、预算超出、输入非有限或多项式恒为零，抛出明确异常。它不是对未舍入的原始数学模型的证明，不保证所有极端输入都能成功，且比近似模式昂贵。
- 结果列表在成功时替换；错误时保留调用者原有结果。快速模式的零/退化常数多项式不返回根；精确模式对恒零多项式报错（无限多根）。
- 两个 API 都不依赖 UnityEngine；不修改项目的物理数值容差。

## 验证
云端使用 .NET SDK 8.0.408、C# 9 编译运行，14 组独立测试通过（包括 150 个随机整数根四次式）。另有 netstandard2.1 编译检查。实际 Unity Editor 未启动；Unity EditMode 测试随包提供，尚未在 Unity 中执行。可在项目 manifest 的 testables 加入 com.sdasd.polynomial-roots 后通过 Test Runner 运行。独立验证：dotnet run --project Tests~/Standalone/Standalone.csproj -c Release。

## License

MIT. See [LICENSE](LICENSE).

## Run Unity EditMode tests / Unity 测试

在目标 Unity 工程的 Packages/manifest.json 的根级别加入或扩展 `"testables": ["com.sdasd.polynomial-roots"]`，然后打开 Window → General → Test Runner，切换 EditMode 并运行对应测试。需要安装 Unity Test Framework。
