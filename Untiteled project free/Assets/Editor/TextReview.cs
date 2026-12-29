#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// A review sheet, not a runtime translation table. Retain the source location and
// original escapes so a reviewer can check dynamic fragments in context.
public static class TextReview
{
    static readonly Regex Literal=new Regex(@"\$?""(?:\\.|[^""\\])*""");
    static readonly Regex Letters=new Regex("[a-zA-Z]");

    [MenuItem("Tools/Untitled/Export English text review")]
    public static void Export()
    {
        const string output="Builds/Review/english.tsv";
        var rows=new List<string>{"Source\tLine\tLiteral"};
        foreach(string root in new[]{"Assets/Scripts","Assets/InteractionSystem"})
        {
            var files=Directory.GetFiles(root,"*.cs",SearchOption.AllDirectories);
            System.Array.Sort(files,System.StringComparer.Ordinal);
            foreach(string file in files)
            {
                int lineNumber=0;
                foreach(string line in File.ReadLines(file))
                {
                    lineNumber++;
                    string code=line.TrimStart();
                    if(code.StartsWith("//")) continue;
                    foreach(Match token in Literal.Matches(code))
                    {
                        if(!Letters.IsMatch(token.Value)) continue;
                        rows.Add(file.Replace('\\','/')+"\t"+lineNumber+"\t"+token.Value.Replace("\t","\\t"));
                    }
                }
            }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllLines(output,rows,new UTF8Encoding(true));
        Debug.Log($"{rows.Count-1} English text candidates in {output}. Review fragments, identifiers, dynamic labels and art separately.");
    }
}
#endif
