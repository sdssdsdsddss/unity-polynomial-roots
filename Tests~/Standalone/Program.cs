using System;
using System.Collections.Generic;
using Reusable.PolynomialRoots;
class Program
{
    static int tests;
    static void Check(bool ok, string msg) { if (!ok) throw new Exception(msg); }
    static void Run(string name, Action a) { a(); ++tests; Console.WriteLine("PASS " + name); }
    static double[] Poly(params double[] roots)
    {
        double[] p = {1};
        foreach(var r in roots) { var q=new double[p.Length+1]; for(int i=0;i<p.Length;i++){q[i]-=p[i]*r;q[i+1]+=p[i];} p=q; }
        return p;
    }
    static void Exact(double[] p, double min, double max, params double[] exp)
    {
        var roots=new List<CertifiedPolynomialRoots.RootBracket>();
        CertifiedPolynomialRoots.Isolate(p,min,max,roots);
        Check(roots.Count==exp.Length,$"count expected {exp.Length}, got {roots.Count} for {string.Join(",",p)}");
        for(int i=0;i<exp.Length;i++) {Check(roots[i].Lower<=exp[i] && roots[i].Upper>=exp[i], "not enclosed"); Check(roots[i].Lower>=min&&roots[i].Upper<=max,"out of interval");}
    }
    static void Main()
    {
        Run("quartic distinct",()=>Exact(Poly(-3,-1,2,4),-5,5,-3,-1,2,4));
        Run("repeated roots and endpoints",()=>Exact(Poly(-1,-1,2,2),-1,2,-1,2));
        Run("single-point interval",()=>Exact(Poly(1),1,1,1));
        Run("non-root point",()=>Exact(Poly(1),0,0));
        Run("no real roots",()=>Exact(new[]{1d,0,1},-5,5));
        Run("negative leading coefficient",()=>Exact(new[]{2d,1,-1},-4,4,-1,2));
        Run("trim degree",()=>Exact(new[]{-1d,1,0,0},-2,2,1));
        Run("subnormal coefficients",()=>Exact(new[]{-double.Epsilon,double.Epsilon},0,2,1));
        Run("non-dyadic sqrt2 enclosure",()=>{var b=new List<CertifiedPolynomialRoots.RootBracket>();CertifiedPolynomialRoots.Isolate(new[]{-2d,0,1},0,2,b);Check(b.Count==1,"count");Check(b[0].Lower<=Math.Sqrt(2)&&b[0].Upper>=Math.Sqrt(2),"sqrt2");Check(Math.BitIncrement(b[0].Lower)>=b[0].Upper,"not adjacent");});
        Run("zero polynomial leaves output",()=>{var b=new List<CertifiedPolynomialRoots.RootBracket>{new CertifiedPolynomialRoots.RootBracket(7,7)};try{CertifiedPolynomialRoots.Isolate(new[]{0d,0,0},-1,1,b);throw new Exception("accepted");}catch(RootIsolationException){Check(b.Count==1&&b[0].Lower==7,"partial mutation");}});
        Run("nonfinite data rejected",()=>{try{Exact(new[]{1d,double.NaN},0,1);throw new Exception("accepted");}catch(RootIsolationException){}});
        Run("random integer quartics",()=>{var rng=new Random(432); for(int i=0;i<150;i++){int a=rng.Next(-10,-4),b=rng.Next(-4,0),c=rng.Next(0,5),d=rng.Next(5,11);Exact(Poly(a,b,c,d),-12,12,a,b,c,d);}});
        Run("workspace reuse and sorted approximate output",()=>{var ws=new PolynomialRootWorkspace();var roots=new List<double>();var policy=new PolynomialRootPolicy(1e-15,1e-10,1e-9,90);for(int i=0;i<100;i++){PolynomialRootSolver.FindRoots(Poly(-3,-1,2,4),-5,5,roots,policy,ws);Check(roots.Count==4,"quartic count");Check(Math.Abs(roots[0]+3)<1e-7&&Math.Abs(roots[3]-4)<1e-7,"quartic roots");PolynomialRootSolver.FindRoots(Poly(1),-2,2,roots,policy,ws);Check(roots.Count==1&&roots[0]==1,"workspace stale data");}});
        Run("approximate repeated root",()=>{var b=new List<double>();PolynomialRootSolver.FindRoots(Poly(1,1),-2,2,b,new PolynomialRootPolicy(1e-15,1e-10,1e-8,90));Check(b.Count==1&&Math.Abs(b[0]-1)<1e-8,"repeated");});
        Console.WriteLine($"TOTAL {tests} PASS");
    }
}
