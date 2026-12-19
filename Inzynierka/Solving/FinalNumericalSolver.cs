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
        public int objectId;
        public int wireId;
        public Dictionary<objectValues, double> dictionary;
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
        public void Solve(ref finalEquationSolver a, ref Hierophant hierophant)
        {
            //musimy przejsc przez wsystkie jakby wireParts jakby galezie?
            //i sprobowac dla kazdego rezystora przypisac rozwiazania?
            //oczywiscie ie tylko rezystora ale kazdej rzeczy ktora jego jest ale rezystory to dobry poczatek
            alfa.objectList = new List<solutionObject>();
            alfa.wireList = new List<solutionWire>();
            for (int j = 0; j < hierophant.wireParts.Count; j++)
            {

                WireParts h = hierophant.wireParts[j];
                if (h.CapacitorBlocking) continue;
                string _v = "+V" + j.ToString();
                string _r = "+R" + j.ToString();
                string _i = "+I" + j.ToString();

                double i = a.ActualValues[_i];

                solutionWire wire;

                wire.currentValue = i;
                if (wire.currentValue < 0)
                {
                    wire.currentValue *= -1;
                    wire.direction = false;
                }
                else wire.direction = true;
                wire.wireId = j;

                for (int k = 0; k < h.ElementsInWire.Count(); k++)
                {
                    int objectID = h.ElementsInWire[k];
                    ElectricObject data = hierophant.objectsDictionary[objectID];
                    solutionObject sous;
                    sous.data = data;
                    sous.wireId = j;
                    sous.dictionary = new Dictionary<objectValues, double>();
                    sous.objectId = objectID;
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

        public void SuperPositionSolve(List<finalValueSolver> a)
        {
            solution sum = new solution();
            sum.objectList = new List<solutionObject>();
            sum.wireList = new List<solutionWire>();

            for (int i = 0; i < a.Count; i++)
            {
                // *** SUMOWANIE PRĄDÓW ***
                foreach (solutionWire w in a[i].alfa.wireList)
                {
                    double value = w.currentValue;
                    if (!w.direction) value *= -1;

                    int index = -1;
                    for (int j = 0; j < sum.wireList.Count; j++)
                    {
                        if (sum.wireList[j].wireId == w.wireId)
                        {
                            index = j;
                            break;
                        }
                    }

                    if (index != -1)
                    {
                        double old = sum.wireList[index].currentValue;
                        if (!sum.wireList[index].direction) old *= -1;
                        value += old;
                    }

                    solutionWire wire;
                    wire.wireId = w.wireId;
                    wire.direction = value >= 0;
                    wire.currentValue = Math.Abs(value);

                    if (index == -1) sum.wireList.Add(wire);
                    else sum.wireList[index] = wire;
                }

                // *** SUMOWANIE WARTOŚCI NA ELEMENTACH ***
                foreach (solutionObject o in a[i].alfa.objectList)
                {
                    int index = -1;
                    for (int j = 0; j < sum.objectList.Count; j++)
                    {
                        if (sum.objectList[j].objectId == o.objectId)
                        {
                            index = j;
                            break;
                        }
                    }

                    if (index == -1)
                    {
                        solutionObject copy = o;
                        // kopia słownika, żeby nie zmieniać oryginalnego rozwiązania
                        copy.dictionary = new Dictionary<objectValues, double>(o.dictionary);
                        sum.objectList.Add(copy);
                    }
                    else
                    {
                        foreach (var pair in o.dictionary)
                        {
                            sum.objectList[index].dictionary[pair.Key] =
                                sum.objectList[index].dictionary.GetValueOrDefault(pair.Key) + pair.Value;
                        }
                    }
                }
            }

            alfa = sum;
        }
    }
}
