using System.ComponentModel;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text.Encodings.Web;
using ElectricData;
using OpenTK.Graphics.GL;
using OpenTK.Graphics.OpenGL;
using OpenTK.Input.Hid;
using OpenTK.Mathematics;
using static Program;

namespace Calculations
{
    
    public class SimpleCalculationsPreparations
    {
        int problemNumber;

        public bool checkIfThereWillBeProblem (Hierophant h2)
        {
            int problemCount = 0;
            for (int i=0; i<h2.wireParts.Count; i++)
            {
                var n = h2.wireParts[i];
                if (n.collectiveCurrent > 0) problemCount++;
            }
            if (problemCount > 1) return true;
            return false;
        }
        public List<Tuple<int,bool>> getAllHierophants (Hierophant h)
        {
            List<Tuple<int,bool>> z = new List<Tuple<int,bool>>();
            List<int> problematicWires = new List<int>();
            for (int i=0; i<h.wireParts.Count; i++)
            {
                var n = h.wireParts[i];
                if (n.collectiveCurrent > 0)
                {
                    foreach (int x in n.ElementsInWire)
                    {
                        if (h.objectsDictionary[x].objectName == "CurrentSourceDC") //wystarczy jeden dać, i tak sprzątnie całą gałąź
                        {
                            Tuple<int,bool> a; 
                            a = new Tuple<int,bool>(x,true);
                            z.Add(a);
                        }
                    }
                    
                }
                if (n.collectiveVoltage > 0)
                {
                    
                    foreach (int x in n.ElementsInWire)
                    {
                        if (h.objectsDictionary[x].objectName == "Cell") //EJ! ODKONCZYC TA FUNKCJE!!!! A POTEM UZUPELNIC JA W CALCULATE CURRENT A POTEM PODSUMOWANIE ZROBIĆ
                        {
                            Tuple<int,bool> a; 
                            a = new Tuple<int,bool>(x,false);
                            z.Add(a);
                        }
                    }
                }
                
            }
            return z;
        }
    }
}