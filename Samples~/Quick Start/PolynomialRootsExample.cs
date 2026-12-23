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
