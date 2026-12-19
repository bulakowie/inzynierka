using System.ComponentModel;
using System.Data.SqlTypes;
using System.Drawing;
using System.Linq.Expressions;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Windows.Markup;
using System.Xml.Serialization;
using ElectricData;
using OpenTK.Graphics.ES20;
using OpenTK.Graphics.OpenGL;
using OpenTK.Input.Hid;
using OpenTK.Mathematics;
using static Program;

namespace Calculations
{
    public struct Step
    {
        public string stepType;
        public IRelation PierwszyWzor;
        public IRelation DrugiWzor;
        public List<Tuple<double, string>> wyjscie;
        public Step(string stepType, IRelation PierwszyWzor, IRelation DrugiWzor, List<Tuple<double, string>> Wyjscie)
        {
            this.stepType = stepType;
            this.PierwszyWzor = PierwszyWzor;
            this.DrugiWzor = DrugiWzor;
            this.wyjscie = Wyjscie;
        }
    }
    public interface IRelation
    {
        List<Tuple<double, string>> values { get; set; }
        HashSet<string> containedKeys { get; set; }
    }
    public struct Equation
    {
        public List<string> values;
    }
    public struct CurrentRelations : IRelation
    {
        public List<Tuple<double, string>> values { get; set; }
        public HashSet<string> containedKeys { get; set; }
    }

    public struct SolvingProblemElement : IRelation
    {
        public string mainValue { get; set; }
        public List<Tuple<double, string>> values { get; set; }
        public List<Step> wzory { get; set; }
        public HashSet<string> containedKeys { get; set; }
    }

    public class finalEquationSolver
    {
        public Dictionary<string, List<Equation>> Encyclopedia = new Dictionary<string, List<Equation>>();
        public List<SolvingProblemElement> globalSolvingList = new List<SolvingProblemElement>();
        public List<CurrentRelations> currentRelations1 = new List<CurrentRelations>();

        public Dictionary<string, List<SolvingProblemElement>> globalXEqualsDictionary = new Dictionary<string, List<SolvingProblemElement>>();
        int maxContainedKeys = 0;
        public Dictionary<string, double> ActualValues = new Dictionary<string, double>();

        public Dictionary<string, bool> isKnown = new Dictionary<string, bool>();
        public HashSet<int> illegalOhm = new HashSet<int>();
        int REVERSE(int a)
        {
            return -a - 1;
        }


        //FUNKCJA W PÓŁ UKRADZIONA, MUSZE JA DOKLADNIEJ JESZCZE PRZEANALIZOWAC ALE NA RAZIE DZIAŁA CUDOWNIE
        public void removeDependentRelations()
        {
            const double EPS = 1e-9;
            int n = currentRelations1.Count;

            var rows = new List<(Dictionary<string, double> coef, double c)>();
            foreach (CurrentRelations cr in currentRelations1)
            {
                var coef = new Dictionary<string, double>();
                double c = 0;
                foreach (var t in cr.values)
                {
                    if (t.Item2 == "1") c += t.Item1;
                    else coef[t.Item2] = t.Item1;
                }
                rows.Add((coef, c));
            }

            var order = Enumerable.Range(0, n).OrderBy(i => rows[i].coef.Count).ToList();

            var basis = new List<(string pivot, Dictionary<string, double> coef, double c)>();
            var keep = new bool[n];

            foreach (int i in order)
            {
                var coef = new Dictionary<string, double>(rows[i].coef);
                double c = rows[i].c;
                double scale = Math.Max(1.0, Math.Max(Math.Abs(c),
                               coef.Count == 0 ? 0 : coef.Values.Max(v => Math.Abs(v))));

                foreach (var b in basis)
                {
                    if (!coef.TryGetValue(b.pivot, out double f)) continue;
                    foreach (var kv in b.coef)
                        coef[kv.Key] = coef.GetValueOrDefault(kv.Key) - f * kv.Value;
                    c -= f * b.c;
                    coef[b.pivot] = 0;
                }

                foreach (string k in coef.Where(kv => Math.Abs(kv.Value) <= EPS * scale)
                                         .Select(kv => kv.Key).ToList())
                    coef.Remove(k);

                if (coef.Count == 0) continue;


                string pivot = coef.OrderByDescending(kv => Math.Abs(kv.Value)).First().Key;
                double p = coef[pivot];
                foreach (string k in coef.Keys.ToList()) coef[k] /= p;
                basis.Add((pivot, coef, c / p));
                keep[i] = true;
            }

            int before = currentRelations1.Count;
            currentRelations1 = currentRelations1.Where((_, i) => keep[i]).ToList();
            Console.WriteLine($"Niezależne równania: {currentRelations1.Count} z {before}");
        }
        public void removeRepeatsFromCurrentRelations()
        {
            List<IRelation> all = [.. currentRelations1, .. globalSolvingList];

            for (int i = 0; i < all.Count; i++)
            {
                for (int j = i + 1; j < all.Count;)
                {
                    if (HandleDuplicateRelations(i, j, all))
                        all.RemoveAt(j);      // zostaje wcześniejszy (i), usuwamy późniejszy (j)
                    else
                        j++;
                }
            }

            // zapis wyniku z powrotem do list
            currentRelations1 = all.OfType<CurrentRelations>().ToList();
            globalSolvingList = all.OfType<SolvingProblemElement>().ToList();
        }

        // rodzaj relacji: CurrentRelations i elementy "0" to równania "... = 0",
        // pozostałe to wzory "x = ..." (rodzaj = nazwa x)
        private static string RelationKind(IRelation r) =>
            r is SolvingProblemElement s && s.mainValue != "0" ? s.mainValue : "0";

        private static Dictionary<string, double> Canon(IRelation r)
        {
            const double EPS = 1e-9;
            var d = new Dictionary<string, double>();
            foreach (var t in r.values)
                d[t.Item2] = d.GetValueOrDefault(t.Item2) + t.Item1;
            foreach (var k in d.Where(kv => Math.Abs(kv.Value) <= EPS).Select(kv => kv.Key).ToList())
                d.Remove(k);
            return d;
        }

        private bool HandleDuplicateRelations(int i1, int i2, List<IRelation> all)
        {
            double EPS = 1e-9;
            IRelation r1 = all[i1], r2 = all[i2];

            string kind = RelationKind(r1);
            if (kind != RelationKind(r2)) return false;

            var d1 = Canon(r1);
            var d2 = Canon(r2);
            if (!d1.Keys.ToHashSet().SetEquals(d2.Keys)) return false;   // te same zmienne (i ta sama obecność stałej "1")
            if (d1.Count == 0) return true;                              // oba puste

            string k0 = d1.Keys.First();
            double r = d1[k0] / d2[k0];

            // wzór x = ... musi być identyczny (r == 1), równanie "= 0" może być proporcjonalne
            if (kind != "0" && Math.Abs(r - 1) > EPS) return false;

            return d1.All(kv => Math.Abs(kv.Value - r * d2[kv.Key]) < EPS * Math.Max(1.0, Math.Abs(kv.Value)));
        }
        public void useOhmToEyes()
        {
            string g = "V";
            int constVcount = 0;
            while (true)
            {
                g = "V";
                g = "+" + "V" + constVcount.ToString();
                if (constVcount == 100) break;
                if (!Encyclopedia.ContainsKey(g))
                {
                    constVcount++;
                    continue;
                }
                else
                {
                    foreach (Equation z in Encyclopedia[g])
                    {
                        if (z.values[0][1] != 'V') continue;
                        //Znajdujemy w encyklopedii wzory na bazie V = V + V + V i przemieniamy je na wzory V = IR + IR + IR 
                        //jesli R jest znane od razu na je miejsce wstawimy liczbe i dostaniemy uklad
                        //Opcje są dwie albo znamy V te poczatkowe i przez to mamy cos w stylu 26 = 4I + 2I + 4I
                        //Mysle ze to dobry pierwszy krok do rozwiazywania kazdego rownania bo pozwala na stowrzenie jakiegos stosunku pomiedzy napięciami
                        //Ale najpierw musze upenić się że oczka działają prawidłowo
                        //potrzebne są wzory oczkowe DOBRA WZORY OCZKOWE ZROBIONE LECVIMY DALEJ
                        else
                        {
                            CurrentRelations currentRelations = new CurrentRelations();
                            currentRelations.values = new List<Tuple<double, string>>();
                            currentRelations.containedKeys = new HashSet<string>();
                            string v_string = getKeyFromEquation(g);
                            string nm = getNumberFromKey(v_string);
                            //mamy V, jakie mamy przypadki?
                            //mozemy znac V, wtedy podstawiamy po prostu liuczbe
                            //mozemy znac R, wtedy podstawiamy pod R liczbe i zostaje 12 I3 narzyklad
                            //mozemy znac I, to wtedy na tej samej zasadzie
                            //po prostu teraz zamiast +V4 = + *+4I 
                            //robimy pary : liczba + klucz
                            string r_string = "+R" + nm;
                            string i_string = "+I" + nm;
                            string e_string = "+E" + nm;
                            if (!isKnown[v_string] && illegalOhm.Contains(int.Parse(nm)))
                            {
                                currentRelations.values.Add(new Tuple<double, string>(-1, v_string));
                                currentRelations.containedKeys.Add(v_string);
                            }
                            else if (isKnown[v_string])
                            {
                                double value = ActualValues[v_string];

                                Tuple<double, string> v = new Tuple<double, string>(-value, "1");
                                currentRelations.values.Add(v);
                            }
                            else if (isKnown.ContainsKey(e_string) && isKnown[e_string])
                            {
                                double value = ActualValues[e_string];
                                Tuple<double, string> v = new Tuple<double, string>(-value, "1");
                                currentRelations.values.Add(v);
                                string s;
                                if (isKnown[r_string])
                                {
                                    value = ActualValues[r_string];
                                    s = "+I" + getNumberFromKey(r_string);
                                }
                                else
                                {
                                    value = ActualValues[i_string];
                                    s = "+R" + getNumberFromKey(i_string);
                                }
                                v = new Tuple<double, string>(value, s);
                                currentRelations.values.Add(v);
                                currentRelations.containedKeys.Add(s);
                            }
                            else if (isKnown[r_string] || isKnown[i_string])
                            {
                                double value;
                                string s;
                                if (isKnown[r_string])
                                {
                                    value = ActualValues[r_string];
                                    s = "+I" + getNumberFromKey(r_string);
                                }
                                else
                                {
                                    value = ActualValues[i_string];
                                    s = "+R" + getNumberFromKey(i_string);
                                }
                                Tuple<double, string> v = new Tuple<double, string>(-value, s);
                                currentRelations.values.Add(v);
                                currentRelations.containedKeys.Add(s);
                            }


                            for (int i = 0; i < z.values.Count; i++)
                            {
                                v_string = getKeyFromEquation(z.values[i]);
                                nm = getNumberFromKey(v_string);
                                bool isReverse = false;
                                if (z.values[i][0] == '-') isReverse = true;
                                else isReverse = false;
                                r_string = "+R" + nm;
                                i_string = "+I" + nm;
                                e_string = "+E" + nm;

                                // *** WARTOSCI KOLEJNE ***
                                if (!isKnown[v_string] && illegalOhm.Contains(int.Parse(nm)))
                                {
                                    currentRelations.values.Add(new Tuple<double, string>(isReverse ? -1 : 1, v_string));
                                    currentRelations.containedKeys.Add(v_string);
                                }
                                else if (isKnown[v_string])
                                {
                                    double value = ActualValues[v_string];
                                    if (isReverse) value *= -1;
                                    Tuple<double, string> v = new Tuple<double, string>(value, "1");

                                    currentRelations.values.Add(v);
                                }
                                else if (isKnown.ContainsKey(e_string))
                                {
                                    double value = ActualValues[e_string];
                                    if (isReverse) value *= -1;

                                    int check = 0;
                                    for (int j = 0; j < currentRelations.values.Count; j++)
                                    {
                                        if (currentRelations.values[j].Item2 == "1")
                                        {
                                            currentRelations.values[j] = new Tuple<double, string>(
                                                currentRelations.values[j].Item1 + value, "1");
                                            check = 1;
                                            break;
                                        }
                                    }
                                    if (check == 0)
                                        currentRelations.values.Add(new Tuple<double, string>(value, "1"));
                                    string s;
                                    if (isKnown[r_string])
                                    {
                                        value = ActualValues[r_string];
                                        s = "+I" + getNumberFromKey(r_string);
                                    }
                                    else
                                    {
                                        value = ActualValues[i_string];
                                        s = "+R" + getNumberFromKey(i_string);
                                    }
                                    if (isReverse) value *= -1;
                                    Tuple<double, string> v = new Tuple<double, string>(-value, s);
                                    currentRelations.values.Add(v);
                                    currentRelations.containedKeys.Add(s);
                                }
                                else if (isKnown[r_string] || isKnown[i_string])
                                {
                                    double value;
                                    string s;
                                    if (isKnown[r_string])
                                    {
                                        value = ActualValues[r_string];
                                        if (isReverse)
                                            value *= -1;
                                        s = "+I" + getNumberFromKey(r_string);
                                    }
                                    else
                                    {
                                        value = ActualValues[i_string];
                                        if (isReverse)
                                            value *= -1;
                                        s = "+R" + getNumberFromKey(i_string);
                                    }
                                    Tuple<double, string> v = new Tuple<double, string>(value, s);
                                    currentRelations.values.Add(v);
                                    currentRelations.containedKeys.Add(s);
                                }
                            }
                            currentRelations1.Add(currentRelations);
                        }

                    }
                }
                constVcount++;
            }
        }

        public void addCurrentRelations()
        {
            string g = "I";
            int constIcount = 0;
            while (true)
            {
                g = "I";
                g = "+" + "I" + constIcount.ToString();
                if (constIcount == 100) break;
                if (!Encyclopedia.ContainsKey(g))
                {
                    constIcount++;
                    continue;
                }
                else
                {
                    foreach (Equation z in Encyclopedia[g])
                    {
                        if (z.values.Count == 0) continue;
                        if (z.values[0][1] != 'I') continue;
                        else
                        {
                            CurrentRelations currentRelations = new CurrentRelations();
                            currentRelations.values = new List<Tuple<double, string>>();
                            currentRelations.containedKeys = new HashSet<string>();
                            string i_string = getKeyFromEquation(g);
                            string nm = getNumberFromKey(i_string);
                            //mamy V, jakie mamy przypadki?
                            //mozemy znac V, wtedy podstawiamy po prostu liuczbe
                            //OKEJ NIE SLUCHAJ STARYCH KOMENTARZY ONE KŁAMIĄ
                            //JEST NOWA REALIZACJA
                            //TERAZ JEST JESZCZE E, TRZEBA UWAZAC NA NIE
                            //mozemy znac R, wtedy podstawiamy pod R liczbe i zostaje 12 I3 narzyklad
                            //mozemy znac I, to wtedy na tej samej zasadzie
                            //po prostu teraz zamiast +V4 = +R4*+4I 
                            //robimy pary : liczba + klucz
                            Tuple<double, string> v = new Tuple<double, string>(-1, i_string);
                            currentRelations.values.Add(v);
                            currentRelations.containedKeys.Add(i_string);

                            for (int i = 0; i < z.values.Count; i++)
                            {
                                i_string = getKeyFromEquation(z.values[i]);
                                nm = getNumberFromKey(i_string);
                                bool isReverse = false;
                                if (z.values[i][0] == '-') isReverse = true;
                                else isReverse = false;
                                double value = 1;
                                if (isReverse) value *= -1;
                                v = new Tuple<double, string>(value, i_string);

                                currentRelations.values.Add(v);
                                currentRelations.containedKeys.Add(i_string);
                            }
                            currentRelations1.Add(currentRelations);
                        }
                    }
                }
                constIcount++;
            }
        }
        public void getEquations(Hierophant h)
        {
            PrepareEquations a = new PrepareEquations();
            a.getEquations(h, ref Encyclopedia, ref ActualValues, ref isKnown);
        }

        public void Loop(Hierophant h)
        {
                        detectIllegalOhm();
            useOhmToEyes();
            addCurrentRelations();
            Console.WriteLine(" ");
            removeRepeatsFromCurrentRelations();


            removeDependentRelations();
            getMaxContainedKeys();
            getKnownThrown();
            if (currentRelations1.Count > 0) attemtToSolve();
            else solveRightAway();
        }
        public void detectIllegalOhm()
        {
            for (int j = 0; j < 100; j++)
            {
                string r = "+R" + j;
                string i = "+I" + j;
                string v = "+V" + j;
                if (!isKnown.ContainsKey(r)) continue;
                if (isKnown[r] && ActualValues[r] == 0) illegalOhm.Add(j);
                if (isKnown[r] && isKnown[i]) illegalOhm.Add(j);
            }
        }
        public void getKnownThrown()
        {

            foreach (var item in isKnown)
            {
                if ((item.Key[1] == 'I' || item.Key[1] == 'V') && item.Value == true)
                {
                    SolvingProblemElement newElement = new SolvingProblemElement();
                    newElement.wzory = new List<Step>();
                    newElement.containedKeys = new HashSet<string>();
                    newElement.containedKeys.Add(item.Key);
                    newElement.mainValue = item.Key;
                    newElement.values = new List<Tuple<double, string>>();
                    newElement.values.Add(new Tuple<double, string>(ActualValues[item.Key], "1"));
                    Step step = new Step("Podstawienie znanej wartosci", null, null, newElement.values);
                    newElement.wzory.Add(step);
                    if (!globalXEqualsDictionary.ContainsKey(newElement.mainValue))
                        globalXEqualsDictionary[newElement.mainValue] = new List<SolvingProblemElement>();

                    globalXEqualsDictionary[newElement.mainValue].Add(newElement);

                }
            }
        }
        public bool solveRightAway()
        {
            Propagate();
            return howManyStillNotKnown() <= 1;
        }
        public bool Propagate()
        {
            bool anything = false;
            bool progress = true;
            while (progress)
            {
                progress = false;

                foreach (var rel in globalSolvingList)
                    if (canCaluclate2(new(rel.mainValue, rel.values))) progress = true;

                foreach (var rel in currentRelations1)
                    if (canCaluclate2(new("0", rel.values))) progress = true;

                if (OhmRightCalculations()) progress = true;

                anything |= progress;
            }
            return anything;
        }
        public bool attemtToSolve()
        {
            removeRepeatsFromCurrentRelations();
            int ret = 0;
            int prev = -1;
            while (true)
            {
                CreateXEqualsSomethingFormulasWrapper();
                removeRepeatsFromCurrentRelations();
                if (CheckIfSolvable() != -1) break;
                //Przekształcenie: odnajdujemy równanie x + y + z = 0 gdzie mamy już przekształcone z innego źródła x = y + z, co daje nam y + z = 0, zmienjszajac liczbe zmiennych

                CreateShorteningFormulasWrapper();
                removeRepeatsFromCurrentRelations();
                if (CheckIfSolvable() != -1) break;

                //Dodanie stronami: odnajdujemy równanie x + y = 0 oraz inne rownanie x + y =0, które jesteśmy w stanie dodać by otrzymać x = coś
                CreateAddTwoFormulasWrapper();
                removeRepeatsFromCurrentRelations();
                if (CheckIfSolvable() != -1) break;

                PrintRelations(globalSolvingList);
                if (CheckIfSolvable() != -1) break;
                maxContainedKeys++;
            }

            return false;
        }

        int stalaWArtoscNiepoprawnychRozwiazan = 999999;
        public int CheckIfSolvable()
        {
            if (Propagate())
            {
                if (howManyStillNotKnown() <= 1)
                {
                    var done = new SolvingProblemElement
                    {
                        mainValue = "0",
                        values = new(),
                        wzory = new(),
                        containedKeys = new()
                    };
                    writingSolutionToFile.writeCurrentSolution(done);
                    return 0;
                }
                getKnownThrown();
            }

            for (int i = 0; i < globalSolvingList.Count; i++)
            {
                if (globalSolvingList[i].containedKeys.Count == 1 && !isKnown[globalSolvingList[i].containedKeys.First()])
                {
                    SolvingProblemElement element = globalSolvingList[i];
                    Console.WriteLine($"Main value: {element.mainValue}");

                    Console.WriteLine("Values:");

                    if (element.values != null)
                    {
                        foreach (var value in element.values)
                        {
                            Console.WriteLine($"{value.Item1} : {value.Item2}");
                        }
                    }

                    ALGEBRAsolveEquation(element);
                    int progress = 1;
                    Propagate();
                    if (howManyStillNotKnown() < stalaWArtoscNiepoprawnychRozwiazan && howManyStillNotKnown() > 1)
                    {
                        getKnownThrown();
                        stalaWArtoscNiepoprawnychRozwiazan = howManyStillNotKnown();
                        return -1;
                    }
                    else
                    {
                        writingSolutionToFile.writeCurrentSolution(element);
                        return i;
                    }

                }
            }
            return -1;
        }
        public int howManyStillNotKnown()
        {
            int ant = 0;
            foreach (var element in isKnown) if (!element.Value) ant++;
            return ant;
        }
        public bool OhmRightCalculations()
        {

            string v = "V";
            string i = "I";
            string r = "R";
            bool isV, isI, isR;
            int constVcount = 0;
            while (true)
            {
                int problem = 0;
                double _v = -777.77, _i = -777.77, _r = -777.77;
                v = "V";
                v = "+" + "V" + constVcount.ToString();
                i = "+" + "I" + constVcount.ToString();
                r = "+" + "R" + constVcount.ToString();
                constVcount++;
                if (constVcount == 100) break;
                if (!Encyclopedia.ContainsKey(v))
                {
                    continue;
                }
                else
                {
                    if (illegalOhm.Contains(constVcount - 1)) continue;
                    if (isKnown[v]) _v = ActualValues[v];
                    else problem++;
                    if (isKnown[i]) _i = ActualValues[i];
                    else problem++;
                    if (isKnown[r] && ActualValues[r] != 0) _r = ActualValues[r];
                    else problem++;
                    if (problem != 1) continue;

                    if (_v == -777.77)
                    {
                        isKnown[v] = true;
                        ActualValues[v] = _i * _r;
                        if (Math.Abs(ActualValues[v]) < 1e-9) ActualValues[v] = 0;
                    }
                    else if (_r == -777.77)
                    {
                        isKnown[r] = true;
                        ActualValues[r] = _v / _i;
                        if (Math.Abs(ActualValues[r]) < 1e-9) ActualValues[r] = 0;
                    }
                    else if (_i == -777.77)
                    {
                        isKnown[i] = true;
                        ActualValues[i] = _v / _r;
                        if (Math.Abs(ActualValues[i]) < 1e-9) ActualValues[i] = 0;
                    }
                    return true;

                }

            }
            return false;
        }
        public bool canCaluclate2(KeyValuePair<string, List<Tuple<double, string>>> item)
        {
            int problemCount = 0;
            double mainValue = 0;
            bool isSolvingOnRight = false;
            double additionValues = 0;
            string solution = "";
            double divideSolutyion = 1;
            if (item.Key == "0") problemCount = 0;
            else if (!isKnown[item.Key])
            {
                isSolvingOnRight = true;
                problemCount++;
            }
            else additionValues += ActualValues[item.Key];


            for (int i = 0; i < item.Value.Count; i++)
                if (getKeyFromEquation(item.Value[i].Item2) == "1")
                {
                    additionValues += item.Value[i].Item1;
                }
                else if (!isKnown[getKeyFromEquation(item.Value[i].Item2)])
                {
                    problemCount++;
                    solution = item.Value[i].Item2;
                    divideSolutyion = item.Value[i].Item1;
                }
                else
                {
                    string g = getKeyFromEquation(item.Value[i].Item2);
                    additionValues += ActualValues[g] * item.Value[i].Item1;

                }

            if (problemCount > 1 || problemCount == 0) return false;
            else
            {
                if (isSolvingOnRight)
                {
                    isKnown[item.Key] = true;
                    ActualValues[item.Key] = additionValues;
                    if (Math.Abs(ActualValues[item.Key]) < 1e-9) ActualValues[item.Key] = 0;
                }
                else
                {
                    isKnown[solution] = true;
                    ActualValues[solution] = -additionValues / divideSolutyion;
                    if (Math.Abs(ActualValues[solution]) < 1e-9) ActualValues[solution] = 0;
                }
                return true;
            }
        }


        public void ALGEBRAsolveEquation(SolvingProblemElement element)
        {
            string key = "";
            double value = 0;
            double otherValue = 0;
            for (int i = 0; i < element.values.Count; i++)
            {
                if (element.values[i].Item2 != "1")
                {
                    key = element.values[i].Item2;
                    value = element.values[i].Item1;
                }
                else if (element.values[i].Item2 == "1")
                {
                    otherValue = element.values[i].Item1;
                }
            }
            isKnown[key] = true;
            ActualValues[key] = -otherValue / value;
        }
        public void CreateAddTwoFormulasWrapper()
        {
            List<IRelation> allRelations =
    [
        .. currentRelations1,
    .. globalSolvingList.Where(x => x.mainValue == "0")
    ];
            for (int i = 0; i < allRelations.Count; i++)
            {
                IRelation a = allRelations[i];
                if (a is SolvingProblemElement test) if (test.mainValue != "0") continue;

                for (int j = 0; j < allRelations.Count; j++)
                {
                    if (i == j) continue;
                    IRelation b = allRelations[j];
                    if (b is SolvingProblemElement test2) if (test2.mainValue != "0") continue;

                    if (compareHashKeys(a.containedKeys, b.containedKeys) == 9 || compareHashKeys(a.containedKeys, b.containedKeys) < 2)
                    {
                        CreateAddTwoFormulas(a, b);
                    }

                }
            }

        }
        public void CreateAddTwoFormulas(IRelation a, IRelation b)
        {
            SolvingProblemElement newElement = new SolvingProblemElement();
            newElement.wzory = new List<Step>();
            if (a is SolvingProblemElement test2) newElement.wzory.AddRange(test2.wzory);
            if (b is SolvingProblemElement test3) newElement.wzory.AddRange(test3.wzory);


            newElement.containedKeys = new HashSet<string>(); ;
            newElement.values = new List<Tuple<double, string>>();
            newElement.mainValue = "0";
            string variable = null;
            double vava = 0, wawa = 0;
            foreach (var t in a.values)
            {
                if (t.Item2 == "1") continue;
                var m = b.values.FirstOrDefault(x => x.Item2 == t.Item2);
                if (m != null)
                {
                    variable = t.Item2;
                    vava = t.Item1;
                    wawa = m.Item1;
                    break;
                }
            }
            if (variable == null || Math.Abs(wawa) < 1e-12) return;

            double solution = -vava / wawa;


            Dictionary<string, double> szybkaPodpowiedz = new Dictionary<string, double>();
            for (int i = 0; i < b.values.Count(); i++)
            {
                szybkaPodpowiedz[b.values[i].Item2] = b.values[i].Item1 * solution;
            }
            HashSet<string> processed = new HashSet<string>();
            for (int i = 0; i < a.values.Count; i++)
            {
                if (!szybkaPodpowiedz.ContainsKey(a.values[i].Item2)) newElement.values.Add(new Tuple<double, string>(a.values[i].Item1, a.values[i].Item2));
                else if (Math.Abs(szybkaPodpowiedz[a.values[i].Item2] + a.values[i].Item1) < 1e-9)
                {
                    processed.Add(a.values[i].Item2);
                    continue;
                }
                else newElement.values.Add(new Tuple<double, string>(szybkaPodpowiedz[a.values[i].Item2] + a.values[i].Item1, a.values[i].Item2));
                processed.Add(a.values[i].Item2);
            }
            for (int i = 0; i < b.values.Count; i++)
            {
                string key = b.values[i].Item2;

                if (processed.Contains(key))
                    continue;

                double result = b.values[i].Item1 * solution;

                if (Math.Abs(result) >= 1e-9)
                    newElement.values.Add(new Tuple<double, string>(result, key));
            }
            newElement.containedKeys = new HashSet<string>(newElement.values.Where(v => v.Item2 != "1").Select(v => v.Item2));
            if (newElement.containedKeys.Count == 0) return;
            if (newElement.containedKeys.Count > maxContainedKeys) return;
            Step step = new Step("Dodanie stronami", a, b, newElement.values);
            newElement.wzory.Add(step);
            if (newElement.values.Count() > 0) globalSolvingList.Add(newElement);


        }
        public void CreateXEqualsSomethingFormulasWrapper()
        {
            List<IRelation> allRelations = [.. currentRelations1, .. globalSolvingList.Where(x => x.mainValue == "0")];
            for (int i = 0; i < allRelations.Count; i++)
            {
                IRelation a = allRelations[i];
                foreach (string g in a.containedKeys)
                {
                    CreateXFormula(a, g);
                }
            }
        }
        public void CreateXFormula(IRelation a, string g)
        {
            SolvingProblemElement newElement = new SolvingProblemElement();
            newElement.wzory = new List<Step>();
            if (a is SolvingProblemElement test2) newElement.wzory.AddRange(test2.wzory);

            newElement.containedKeys = a.containedKeys;
            newElement.values = new List<Tuple<double, string>>();
            double dzielnik = 0;
            for (int i = 0; i < a.values.Count; i++)
            {
                if (a.values[i].Item2 != g) continue;
                else
                {
                    dzielnik = a.values[i].Item1;
                    dzielnik *= -1;
                    newElement.mainValue = g;
                    break;
                }
            }
            for (int i = 0; i < a.values.Count; i++)
            {
                if (a.values[i].Item2 != g)
                {
                    newElement.values.Add(new Tuple<double, string>(a.values[i].Item1 / dzielnik, a.values[i].Item2));
                }
            }
            if (newElement.containedKeys.Count == 0) return;
            if (newElement.containedKeys.Count > maxContainedKeys) return;

            Step step = new Step("Wyciagniecie X", a, null, newElement.values);
            newElement.wzory.Add(step);

            if (XFormulaExists(newElement)) return;   // <- nowa linia

            if (!globalXEqualsDictionary.ContainsKey(newElement.mainValue))
                globalXEqualsDictionary[newElement.mainValue] = new List<SolvingProblemElement>();
            globalXEqualsDictionary[newElement.mainValue].Add(newElement);

        }

        public void CreateShorteningFormulasWrapper()
        {
            for (int i = 0; i < currentRelations1.Count(); i++)
            {
                CurrentRelations a = currentRelations1[i];
                foreach (string g in a.containedKeys)
                {
                    List<SolvingProblemElement> solvinglist = globalXEqualsDictionary[g];
                    for (int j = 0; j < solvinglist.Count(); j++)
                    {
                        int n = compareHashKeys(a.containedKeys, solvinglist[j].containedKeys);
                        if (n < 2 || n == 9)
                        {
                            CreateShorteningFormulas(currentRelations1[i], solvinglist[j], g);
                        }

                    }
                }
            }
        }


        public void CreateShorteningFormulas(IRelation a, IRelation b, string v)
        {
            SolvingProblemElement newElement = new SolvingProblemElement();

            newElement.wzory = new List<Step>();

            if (a is SolvingProblemElement test2)
                newElement.wzory.AddRange(test2.wzory);

            if (b is SolvingProblemElement test3)
                newElement.wzory.AddRange(test3.wzory);



            newElement.mainValue = "0";
            newElement.values = new List<Tuple<double, string>>();

            // Znajdź współczynnik zmiennej eliminowanej w A.
            double mnoznik = 0;
            bool znalezionoV = false;

            foreach (var item in a.values)
            {
                if (item.Item2 == v)
                {
                    mnoznik = item.Item1;
                    znalezionoV = true;
                    break;
                }
            }

            if (!znalezionoV)
                return;

            // Zbierz współczynniki obu wzorów.
            Dictionary<string, double> wspolczynniki = new Dictionary<string, double>();

            foreach (var item in a.values)
            {
                wspolczynniki[item.Item2] = wspolczynniki.GetValueOrDefault(item.Item2) + item.Item1;
            }

            foreach (var item in b.values)
            {
                wspolczynniki[item.Item2] = wspolczynniki.GetValueOrDefault(item.Item2)
                                            + item.Item1 * mnoznik;
            }

            // Usuń eliminowaną zmienną i pomijalne współczynniki.
            foreach (var item in wspolczynniki)
            {
                if (item.Key == v)
                    continue;

                if (Math.Abs(item.Value) < 1e-9)
                    continue;

                newElement.values.Add(
                    new Tuple<double, string>(item.Value, item.Key)
                );
            }

            // containedKeys nie zawiera stałej "1".
            newElement.containedKeys = new HashSet<string>(
                newElement.values
                    .Where(x => x.Item2 != "1")
                    .Select(x => x.Item2)
            );

            if (newElement.values.Count == 0)
                return;
            Step step = new Step("Podstawianie wartosci", a, b, newElement.values);
            newElement.wzory.Add(step);
            globalSolvingList.Add(newElement);
        }
        public int compareHashKeys(HashSet<string> a, HashSet<string> b)
        {
            if (a.Except(b).Count() == b.Except(a).Count() && a.Except(b).Count() == 0) return 9;
            return b.Except(a).Count();
        }
        public List<CurrentRelations> GetCurrentRelationsForVar(string s)
        {
            List<CurrentRelations> a = new List<CurrentRelations>();
            for (int i = 0; i < currentRelations1.Count(); i++)
            {
                if (currentRelations1[i].containedKeys.Contains(s)) a.Add(currentRelations1[i]);
            }
            return a;
        }

        public (HashSet<string> Common, HashSet<string> First, HashSet<string> Second) CompareHashSets(HashSet<string> first, HashSet<string> second)
        {
            var common = new HashSet<string>(first);
            common.IntersectWith(second);
            var onlyFirst = new HashSet<string>(first);
            onlyFirst.ExceptWith(second);

            var onlySecond = new HashSet<string>(second);
            onlySecond.ExceptWith(first);

            return (common, onlyFirst, onlySecond);
        }
        public int getSmallestCurrentRelations()
        {
            int a = 99999999;
            for (int i = 0; i < currentRelations1.Count(); i++)
            {
                if (currentRelations1[i].containedKeys.Count < a) a = currentRelations1[i].containedKeys.Count;
            }
            return a;
        }
        public bool ALGEBRAcanBeCalculated(string s)
        {
            if (isKnown[s]) return false; //nie ma co liczyc jak juz znamy wartosc
            List<Equation> z = Encyclopedia[s]; //wszystkie wzory danego elementu
            for (int j = 0; j < z.Count(); j++)
            {
                foreach (Equation e in z)
                {
                    if (ALGEBRAcheckEquationSolvable(e))
                    {
                        isKnown[s] = true;
                        ActualValues[s] = ALGEBRAEquationRealNumbersSolver(e, s);
                        return true;
                    }
                }
            }

            return false;
        }
        public bool ALGEBRAcheckEquationSolvable(Equation e)
        {
            for (int i = 0; i < e.values.Count(); i++)
            {
                if (getKeyFromEquation(e, i) == "ignore") continue;
                if (!isKnown[getKeyFromEquation(e, i)]) return false;
            }

            return true;
        }
        public bool ALGEBRAreplacement(string s) //dostajemy klucz do ktorego bedziemy probowac przypisac nowe wartosci? wzory! ty chamie!
        {
            List<Equation> z = Encyclopedia[s]; //wszystkie wzory danego elementu
            for (int j = 0; j < z.Count(); j++) //idziemy po wszystkich wzorach danego elementu
            {
                foreach (Equation e in z) //szukamy takich ktore zmnjiejsza lub zostawia liczbe nieznanych zmiennych taka sama
                {
                    HashSet<string> AddedEquationSymbols = new HashSet<string>();

                    for (int i = 0; i < e.values.Count(); i++) //lecimy zliczamy wartosc
                    {
                        AddedEquationSymbols.Add(getKeyFromEquation(e, i));
                    }
                    for (int i = 0; i < e.values.Count(); i++) //jak juz zobaczylismny jakie wartosci sa w naszym tym wszystkim trzeba teraz przyrownac inne wzory
                    {
                        string changingStuff = getKeyFromEquation(e, i); //oto wartosc ktora podmieniamy
                        if (changingStuff == "ignore") continue;
                        foreach (Equation piep in Encyclopedia[changingStuff])
                        {
                            int liczbaNowychZmiennych = 0;
                            for (int h = 0; h < piep.values.Count(); h++) //lecimy zliczamy wartosc
                            {
                                if (!AddedEquationSymbols.Contains(getKeyFromEquation(piep, h)))
                                {
                                    if (getKeyFromEquation(piep, h) == "ignore") continue;
                                    if (!isKnown[getKeyFromEquation(piep, h)])
                                        liczbaNowychZmiennych++;
                                    if (liczbaNowychZmiennych == 2) break;
                                }
                                if (getKeyFromEquation(piep, h) == s)
                                {
                                    liczbaNowychZmiennych = 10;
                                }
                            }
                            if (liczbaNowychZmiennych < 2)
                            {
                                Equation piotr = ALGEBRAreplaceInEquation(s, changingStuff, e, piep);
                                piotr = ALGEBRAsimplifyEquation(piotr);
                                if (ALGEBRAcheckForRepeats(s, piotr))
                                {
                                    Encyclopedia[s].Add(piotr);
                                    return true;
                                }
                            }
                        }
                    }


                }
            }
            return false;
        }
        public bool ALGEBRAcheckForRepeats(string s, Equation piotr)
        {
            HashSet<string> symbols = new HashSet<string>();
            for (int i = 0; i < piotr.values.Count; i++)
            {
                if (piotr.values[i] != "(" && piotr.values[i] != ")")
                    symbols.Add(piotr.values[i]);
            }
            foreach (Equation e in Encyclopedia[s])
            {
                int guard = 0;
                for (int i = 0; i < e.values.Count(); i++)
                {
                    if (!symbols.Contains(e.values[i]) && e.values[i] != "(" && e.values[i] != ")")
                    {
                        guard = 1;
                    }
                }
                if (guard == 0) return false;
            }
            return true;
        }
        public Equation ALGEBRAsimplifyEquation(Equation piotr)
        {
            Equation piep = new Equation();
            //usuwanie nawiasow te sprawy. Na razie nie dotykam. Pozniej sie tym zajme
            return piotr;
        }
        public Equation ALGEBRAreplaceInEquation(string original, string replacedVariable, Equation originalEq, Equation replacedEquation)
        {
            Equation Frank = new Equation();
            Frank.values = new List<string>();
            for (int i = 0; i < originalEq.values.Count(); i++)
            {
                if (getKeyFromEquation(originalEq, i) == replacedVariable)
                {

                    string add = "";
                    Frank.values.Add(originalEq.values[i][0] + "(");
                    for (int j = 0; j < replacedEquation.values.Count; j++)
                    {
                        Frank.values.Add(replacedEquation.values[j]);
                    }
                    Frank.values.Add(")");
                }
                else
                {
                    Frank.values.Add(originalEq.values[i]);
                }
            }
            return Frank;
        }
        public string getKeyFromEquation(Equation e, int i)
        {
            string g = e.values[i];
            if (g[0] == ')') return "ignore";
            if (g[1] == '(') return "ignore";
            if (g[0] != '+')
            {
                string h = "+";
                for (int j = 0; j < g.Count(); j++)
                    if (g[j] >= 'A' && g[j] <= 'Z')
                    {
                        h += g[j];
                        h += g[j + 1];
                    }
                g = h;
            }

            return g;
        }
        public string getNumberFromKey(string s)
        {
            string a = s;
            string ret = "";
            for (int i = 0; i < a.Count(); i++)
            {
                if (a[i] >= '0' && a[i] <= '9') ret += a[i];
            }
            return ret;
        }
        public string getKeyFromEquation(string s)
        {
            string g = s;
            if (g[0] == '1') return "1";
            if (g[0] == ')') return "ignore";
            if (g[1] == '(') return "ignore";
            if (g[0] != '+')
            {
                string h = "+";
                for (int j = 0; j < g.Count(); j++)
                    if (g[j] >= 'A' && g[j] <= 'Z')
                    {
                        h += g[j];
                        h += g[j + 1];
                    }
                g = h;
            }

            return g;
        }
        public double ALGEBRAEquationRealNumbersSolver(Equation e, string s)
        {
            double a = 0;
            int weryfikacjaOhma = 0;
            for (int i = 0; i < e.values.Count(); i++)
            {
                string g = e.values[i];
                string key = getKeyFromEquation(e, i);
                switch (g[0])
                {
                    case '+':
                        a += ActualValues[key];
                        break;

                    case '-':
                        a -= ActualValues[key];
                        break;

                    case '/':
                        if (g[1] == '+') a /= ActualValues[key];
                        else a /= -ActualValues[key];
                        break;

                    case '*':
                        if (g[1] == '+') a *= ActualValues[key];
                        else a *= -ActualValues[key];
                        break;
                }
                if ((g[1] == 'V' || g[2] == 'V') && ActualValues[key] < 0)
                {
                    weryfikacjaOhma = 1;
                }
            }
            if (weryfikacjaOhma >= 1)
            {
                if (a < 0) a *= -1;
            }
            return a;

        }
        public void getMaxContainedKeys()
        {
            for (int i = 0; i < currentRelations1.Count; i++)
            {
                int a = currentRelations1[i].containedKeys.Count();
                if (a > maxContainedKeys) maxContainedKeys = a;

            }
            // maxContainedKeys += 1;
            return;
        }
        private bool XFormulaExists(SolvingProblemElement candidate)
        {
            if (!globalXEqualsDictionary.TryGetValue(candidate.mainValue, out var list))
                return false;

            const double EPS = 1e-9;
            var d1 = Canon(candidate);

            foreach (var existing in list)
            {
                var d2 = Canon(existing);
                if (d1.Count != d2.Count) continue;

                bool same = true;
                foreach (var kv in d1)
                {
                    if (!d2.TryGetValue(kv.Key, out double v2) ||
                        Math.Abs(kv.Value - v2) > EPS * Math.Max(1.0, Math.Abs(kv.Value)))
                    {
                        same = false;
                        break;
                    }
                }
                if (same) return true;
            }
            return false;
        }
        public static void PrintRelations(List<SolvingProblemElement> relations)
        {
            foreach (var relation in relations)
            {
                Console.WriteLine("================================");

                // Jeśli jest typu SolvingProblemElement
                if (relation is SolvingProblemElement problem)
                {
                    Console.WriteLine($"mainValue: {problem.mainValue}");
                }

                // Wypisz values dla każdego elementu
                if (relation.values != null)
                {
                    foreach (var value in relation.values)
                    {
                        Console.WriteLine($"{value.Item1} : {value.Item2}");
                    }
                }


            }
        }

    }
}
