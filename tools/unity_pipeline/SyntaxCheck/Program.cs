using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
static class Program {
    static int Main(string[] args){
        var root=Path.Combine(args[0],"unity/Assets/BrawlArcano");
        var files=Directory.GetFiles(root,"*.cs",SearchOption.AllDirectories).Where(p=>!p.StartsWith(Path.Combine(root,"Generated")+Path.DirectorySeparatorChar,StringComparison.Ordinal)&&!p.StartsWith(Path.Combine(root,"Baked")+Path.DirectorySeparatorChar,StringComparison.Ordinal)).ToArray();
        int errors=0;
        var opts=new CSharpParseOptions(LanguageVersion.CSharp9,preprocessorSymbols:new[]{"UNITY_EDITOR","UNITY_6000_3_OR_NEWER","ENABLE_INPUT_SYSTEM"});
        foreach(var file in files){
            var tree=CSharpSyntaxTree.ParseText(File.ReadAllText(file),opts,file);
            foreach(var d in tree.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error)){Console.WriteLine(d);errors++;}
        }
        Console.WriteLine($"ROSLYN SYNTAX ONLY: {files.Length} files, {errors} errors. Does not resolve Unity assemblies.");
        return errors==0?0:1;
    }
}
