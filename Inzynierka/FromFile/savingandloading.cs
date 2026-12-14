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
    public static class SavingAndLoading
{
    public static SaveMenu menu = new SaveMenu();

    public static int sorter(int l)
        {
            switch (l)
            {
                            case 9:
                            menu.Open(true);  
                            break;
                            case 10:
                            menu.Open(false);
                            break;
                            case 11:
                            return 5;

            };
            return -1;
        }
    static string folder()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ElectricSaves");
        Directory.CreateDirectory(dir);
        return dir;
    }

    // pelna sciezka do pliku o danej nazwie
    static string PathFor(string nazwa)
    {
        return Path.Combine(folder(), nazwa + ".txt");
    }

    // lista nazw plikow (bez folderu i bez .txt)
    public static List<string> ListSaves()
    {
        List<string> wynik = new List<string>();
        string[] pliki = Directory.GetFiles(folder(), "*.txt");
        for (int i = 0; i < pliki.Length; i++)
            wynik.Add(Path.GetFileNameWithoutExtension(pliki[i]));
        wynik.Sort();
        return wynik;
    }
    public static void Save(string nazwa)
    {
        ObjectList obj = ObjectList.getInstance();
        ConnectionList con = ConnectionList.getInstance();
        string h = "";
        h+= "OBJECTS START\n";
        for (int i =0; i< obj.getLenght(); i++)
            {
                h+= "OBJECT " + i + "\n";
                var g = obj.returnLista()[i];
                h += g.objectName + "-" + g.X + "-" + g.Y + "-";
                for (int j =0; j<g.objectValues_list.Count; j++)
                {
                    var m = g.objectValues_list[j];
                    h+= m.Item1 + "-" + m.Item2 + "-";
                }
                 h+="\n";
            }
        h+= "OBJECTS STOP\n";
        h+= "CONNECTIONS START\n";
        for (int i =0; i<con.getLenght(); i++)
            {
                h+= "CONNECTION " + i + "\n";
                var g = con.GetWires()[i];
                h += g.firstObject + "-" + g.secondObject + "-" + g.isFirstObjectLeft + "-" + g.isSecondObjectLeft + "\n";
            }
        h+= "CONNECTIONS STOP\n";

        File.WriteAllText(PathFor(nazwa), h);
    }
    public static ElectricObject CreateObject(
    string nazwa,
    float x,
    float y,
    List<Tuple<objectValues, double>> wartosci)
    {
    switch (nazwa)
    {
        case "Resistor":
            return new Resistor(x, y, wartosci);

        case "Cell":
            return new Cell(x, y, wartosci);
        case "CurrentSourceDC":
            return new CurrentSourceDC(x,y,wartosci);
        case "CurrentSourceAC":
            return new CurrentSourceAC(x,y,wartosci);
        case "Coil":
            return new Coil(x,y,wartosci);
        case "Capacitor":
        return new Capacitor(x,y,wartosci);
        case "Diode":
        return new Diode(x,y,wartosci);
        case "Switch":
        return new Switch(x,y,wartosci);
        default:
        return null;
    }
    }
    public static void Load(string nazwa)
    {
         ObjectList obj = ObjectList.getInstance();
        ConnectionList con = ConnectionList.getInstance();
        string tryb = "";
        string sciezka = PathFor(nazwa);
        if (!File.Exists(sciezka)) return;   // nowe: zabezpieczenie gdy pliku nie ma
        string[] linie = File.ReadAllLines(sciezka);
        ElectricObject a;
        Wire b;
         obj.clear();
         con.clear();
    foreach (string linia in linie)
    {
    if (linia == "OBJECTS START") tryb = "OBJECT";
    else if (linia == "CONNECTIONS START") tryb = "CONNECTIONS";
    string[] dane = linia.Split('-');
    switch (tryb)
    {
     case "OBJECT":
                    if (dane.Count() > 2)
                        {
                            List<Tuple<objectValues, double>> wartosci = new List<Tuple<objectValues, double>>();
                            for (int i=3;i<dane.Count()-1; i+=2)
                            wartosci.Add(new Tuple<objectValues, double>(Enum.Parse<objectValues>(dane[i]), double.Parse(dane[i+1])));
                            a = CreateObject(dane[0],float.Parse(dane[1]), float.Parse(dane[2]), wartosci);
                            obj.professionalAddObject(a);
                        }
                  break;


                  case "CONNECTIONS":
                        {
                            if (dane.Count() > 2)
                            {
                                b = new Wire(int.Parse(dane[0]), int.Parse(dane[1]), bool.Parse(dane[2]), bool.Parse(dane[3]));
                            con.professionalAddObject(b);
                            }

                        }
                  break;
    };

    }

    }
}

public class SaveMenu
{
    public bool Active = false;     // czy menu jest teraz otwarte
    bool saving = false;            // true = zapisujemy, false = wczytujemy
    int index = 0;                  // ktora pozycja jest zaznaczona (od 0)
    List<string> items = new List<string>();

    public void Open(bool forSaving)
    {
        saving = forSaving;
        items = SavingAndLoading.ListSaves();
        if (saving) items.Insert(0, "<NOWY ZAPIS>");
        index = 0;
        Active = items.Count > 0;
    }
    public void Close()
    {
        Active = false;
    }

    public void Move(int delta)
    {
        if (!Active) return;
        index += delta;
        if (index < 0) index = 0;
        if (index > items.Count - 1) index = items.Count - 1;
    }

    public void Confirm()
    {
        if (!Active) return;
        if (saving)
        {
            string nazwa;
            if (index == 0) nazwa = "zapis_0";
            else nazwa = items[index];
            SavingAndLoading.Save(nazwa);
        }
        else SavingAndLoading.Load(items[index]);
        Active = false;
    }

    public string GetText()
    {
        string h = "WYBIERZ PLIK\n";
        for (int i = 0; i < items.Count; i++)
            h += items[i] + "\n";
        return h;
    }

    public int Selected() { return index; }
    public int Count() { return items.Count; }
}
}
