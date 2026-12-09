using OpenTK.Graphics.ES20;
using OpenTK.Graphics.OpenGL;
using OpenTK.Input.Hid;
using OpenTK.Mathematics;
using static Program;
using ElectricData;

namespace Calculations
{
    struct solutionObject
    {
        public ElectricObject data;
        public int wireId;
        public Dictionary <objectValues, double> dictionary;
    }
    public struct solutionWire
    {
        public int wireId;
        public double currentValue;
        public bool direction;

    }
    class solution
    {
        public List<solutionObject> objectList;
        public List<solutionWire> wireList;

    }
    class finalValueSolver
    {
        solution alfa = new solution();
        public void Solve( ref finalEquationSolver a, ref Hierophant hierophant)
        {
            //musimy przejsc przez wsystkie jakby wireParts jakby galezie?
            //i sprobowac dla kazdego rezystora przypisac rozwiazania?
            //oczywiscie ie tylko rezystora ale kazdej rzeczy ktora jego jest ale rezystory to dobry poczatek
            alfa.objectList = new List<solutionObject>();
            alfa.wireList = new List<solutionWire>();
            for (int j=0; j<hierophant.wireParts.Count; j++)
            {
                WireParts h = hierophant.wireParts[j];
                string _v = "+V" + j.ToString();
                string _r = "+R" + j.ToString();
                string _i = "+I" + j.ToString();

                double v = a.ActualValues[_v];
                double r = a.ActualValues[_r];
                double i = a.ActualValues[_i];

                solutionWire wire;

                wire.currentValue = i;
                if (wire.currentValue < 0)
                {
                    wire.currentValue*=-1;
                    wire.direction = false;
                }
                else wire.direction = true;
                wire.wireId = j;

                for (int k=0; k<h.ElementsInWire.Count(); k++)
                {
                    int objectID = h.ElementsInWire[k];
                    ElectricObject data = hierophant.objectsDictionary[objectID];
                    solutionObject sous;
                    sous.data = data;
                    sous.wireId = j;
                    sous.dictionary = new Dictionary<objectValues, double>();
                    switch (data.objectName)
                    {
                        case "Resistor":
                        sous.dictionary[objectValues.Voltage] = hierophant.getValue(objectID, objectValues.Resistance) * i;
                        break;
                    } 
                    alfa.objectList.Add(sous);
           //         ElectricObject zeta = hierophant.objectsDictionary[j][k]; 

                }

                alfa.wireList.Add(wire);


                

            }


        }
    }
}
