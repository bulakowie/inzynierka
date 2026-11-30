using Render;
using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using ElectricData;
using System.Data;
using System.Runtime.ExceptionServices;
using System.Globalization;
using System.Text;
using Microsoft.Win32;
using System.IO;
namespace ElectricData
{


        
        public static class writingSolutionToFile
    {

        static string folder()
        {
            string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ElectricSolutions");
            Directory.CreateDirectory(dir);
            return dir;
        }
        static string PathFor(string nazwa)
        {
            return Path.Combine(folder(), nazwa + ".txt");
        }
        static void getFile()
        {
            
        }

        static string Var(string k) => k == "1" ? "1" : k.TrimStart('+');

static string Term(double c, string k, bool first)
{
    double abs = Math.Abs(c);
    string num = abs.ToString("0.####");
    string body = k == "1" ? num : (Math.Abs(abs - 1) < 1e-9 ? Var(k) : num + "·" + Var(k));
    string sign = c < 0 ? (first ? "-" : " - ") : (first ? "" : " + ");
    return sign + body;
}

static string Fmt(IEnumerable<Tuple<double, string>> values)
{
    var sb = new System.Text.StringBuilder();
    bool first = true;
    foreach (var t in values)
    {
        if (Math.Abs(t.Item1) < 1e-9) continue;
        sb.Append(Term(t.Item1, t.Item2, first));
        first = false;
    }
    return first ? "0" : sb.ToString();
}

static string Eq(IEnumerable<Tuple<double, string>> values) => Fmt(values) + " = 0";

public static void writeCurrentSolution(Calculations.SolvingProblemElement s)
{
    string nazwa = PathFor("wynik");
    var lines = new List<string>();
    var seen = new HashSet<string>();      // kroki mogą się powtarzać w wzory
    int nr = 1;

    for (int i = 0; i < s.wzory.Count; i++)
    {
        var element = s.wzory[i];
        string opis = null, wynik = null;

        if (element.stepType == "Wyciagniecie X")
        {
            var outKeys = element.wyjscie.Select(t => t.Item2).ToHashSet();
            string x = element.PierwszyWzor.values.Select(t => t.Item2)
                              .FirstOrDefault(k => k != "1" && !outKeys.Contains(k));
            if (x == null) continue;
            opis = $"Z równania {Eq(element.PierwszyWzor.values)} wyznacz {Var(x)}:";
            wynik = $"{Var(x)} = {Fmt(element.wyjscie)}";
        }
        else if (element.stepType == "Podstawianie wartosci")
        {
            string main = element.DrugiWzor is Calculations.SolvingProblemElement b ? b.mainValue : "?";
            var bValues = element.DrugiWzor?.values ?? new List<Tuple<double, string>>();
            opis = $"W równaniu {Eq(element.PierwszyWzor.values)} podstaw {Var(main)} = {Fmt(bValues)}:";
            wynik = Eq(element.wyjscie);
        }
        else if (element.stepType == "Dodanie stronami")
        {
            var outKeys = element.wyjscie.Select(t => t.Item2).ToHashSet();
            var a = element.PierwszyWzor.values;
            var b = element.DrugiWzor.values;
            string v = a.Select(t => t.Item2)
                        .FirstOrDefault(k => k != "1" && !outKeys.Contains(k) && b.Any(t => t.Item2 == k));
            string mnoznik = "";
            if (v != null)
            {
                double ca = a.Where(t => t.Item2 == v).Sum(t => t.Item1);
                double cb = b.Where(t => t.Item2 == v).Sum(t => t.Item1);
                mnoznik = $" (drugie równanie razy {(-ca / cb).ToString("0.####")})";
            }
            opis = $"Dodaj stronami: {Eq(a)} oraz {Eq(b)}{mnoznik}" +
                   (v != null ? $", skraca się {Var(v)}:" : ":");
            wynik = Eq(element.wyjscie);
        }

        if (opis == null || !seen.Add(opis + wynik)) continue;
        lines.Add($"Krok {nr++}. {opis}");
        lines.Add("    " + wynik);
        lines.Add("");
    }

    // ostatnie równanie z jedną niewiadomą
    string key = s.values.Select(t => t.Item2).FirstOrDefault(k => k != "1");
    if (key != null)
    {
        double k1 = s.values.Where(t => t.Item2 == key).Sum(t => t.Item1);
        double c = s.values.Where(t => t.Item2 == "1").Sum(t => t.Item1);
        lines.Add($"Wynik: {Eq(s.values)}  =>  {Var(key)} = {(-c / k1).ToString("0.####")}");
    }

    File.WriteAllLines(nazwa, lines, System.Text.Encoding.UTF8);
}
    }
}
