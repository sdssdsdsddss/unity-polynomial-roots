using System;
using System.Collections.Generic;
using NUnit.Framework;
using Reusable.PolynomialRoots;
namespace Reusable.PolynomialRoots.Tests
{
    public class PolynomialRootTests
    {
        [Test] public void ExactRepeatedEndpointRoots()
        {
            // (x+1)^2(x-2)^2
            var roots = new List<CertifiedPolynomialRoots.RootBracket>();
            CertifiedPolynomialRoots.Isolate(new double[]{4,4,-3,-2,1},-1,2,roots);
            Assert.That(roots.Count, Is.EqualTo(2));
            Assert.That(roots[0].Lower, Is.EqualTo(-1d));
            Assert.That(roots[0].Upper, Is.EqualTo(-1d));
            Assert.That(roots[1].Lower, Is.EqualTo(2d));
            Assert.That(roots[1].Upper, Is.EqualTo(2d));
        }
        [Test] public void ExactIrrationalEnclosure()
        {
            var roots = new List<CertifiedPolynomialRoots.RootBracket>();
            CertifiedPolynomialRoots.Isolate(new double[]{-2,0,1},0,2,roots);
            Assert.That(roots.Count, Is.EqualTo(1));
            Assert.That(roots[0].Lower, Is.LessThanOrEqualTo(Math.Sqrt(2)));
            Assert.That(roots[0].Upper, Is.GreaterThanOrEqualTo(Math.Sqrt(2)));
        }
        [Test] public void InvalidExactInputDoesNotPublishPartialResults()
        {
            var roots = new List<CertifiedPolynomialRoots.RootBracket>
            { new CertifiedPolynomialRoots.RootBracket(7,7) };
            Assert.Throws<RootIsolationException>(() => CertifiedPolynomialRoots.Isolate(new double[]{0,0}, -1, 1, roots));
            Assert.That(roots.Count, Is.EqualTo(1));
            Assert.That(roots[0].Lower, Is.EqualTo(7d));
        }
        [Test] public void WorkspaceReuseClearsOldRoots()
        {
            var roots = new List<double>();
            var policy = new PolynomialRootPolicy(1e-15,1e-10,1e-9,90);
            var workspace = new PolynomialRootWorkspace();
            PolynomialRootSolver.FindRoots(new double[]{-1,0,1}, -2,2, roots,policy,workspace);
            Assert.That(roots.Count,Is.EqualTo(2));
            PolynomialRootSolver.FindRoots(new double[]{-1,1}, -2,2,roots,policy,workspace);
            Assert.That(roots, Is.EqualTo(new double[]{1}));
        }
    }
}

