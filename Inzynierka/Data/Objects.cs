using System.Diagnostics;
using System.Drawing;
using System.Formats.Tar;
using System.Security.Authentication;
using OpenTK.Mathematics;

namespace ElectricData
{

   public enum objectValues
   {
            Resistance,
            Voltage,
            Current,
            Inductance,
            Capacity,
            diodeValue,
            isOpen

    } 
    public abstract class UIElement
    {
        public int elementID {get; set;}
        public List<int> frames {get; set;}
        public int imageLink {get;set;}
        public int iterator {get;set;}
        public bool isTop{get;set;}

    }
    public class ButtonCreateElement : UIElement
    {
        public int whatElement {get;set;}
        public int startingImage {get; set;}
        public ButtonCreateElement (int a, List<int> l)
        {
           
            elementID = 0;
            whatElement = a;
            frames = l;
            imageLink = frames[0];
            iterator = 0;
        }
        public ButtonCreateElement (int a, List<int> l, bool isTop)
        {
           
            elementID = 0;
            whatElement = a;
            frames = l;
            imageLink = frames[0];
            iterator = 0;
            this.isTop = isTop;
        }
    }
    

    public abstract class Animation
    {
        public int animationId;
        public List<int> animationFrames {get;set;}
        public int currentFrame {get;set;}
        public bool isRepeat {get;set;}
    }

    public class InsertAnimation : Animation
    {
        public bool isLeft {get;set;}
        public int objectId {get;set;}
        public InsertAnimation (bool isLeft, int objectId)
        {
            animationId = 0;
            animationFrames =  new List<int>{66,67,68,69,50,51};
            isRepeat = false;
            currentFrame = 0;
            this.isLeft = isLeft;
            this.objectId = objectId;
        }
    }
    public class ProperFaceElement : Animation
    {
        public List<int> animationFrames2;

        public ProperFaceElement ()
        {
            animationId = 1;
            animationFrames2 = new List<int>{52,53,54};
            animationFrames = new List<int>{55,56,57,58,59,40,41,42};
        }
    }
    public class ButtonAnimation : Animation
    {
        public int buttonId {get;set;}
        public ButtonAnimation (bool isLeft, int buttonId, List<int> l)
        {
            animationId = 1;
            animationFrames =  new List<int>{4,5,6,7,8,9};
            isRepeat = true;
            currentFrame = 0;
            this.buttonId = buttonId;
        }
    }
    

    public class Wire
    {
        public int firstObject {get;set;}
        public bool isFirstObjectLeft {get;set;}
        public int secondObject {get;set;}

        public bool isSecondObjectLeft {get;set;}

        public Wire (int x, int y, bool a, bool b)
        {
            this.firstObject = x; this.secondObject = y;
            this.isFirstObjectLeft = a; this.isSecondObjectLeft = b;
        }
    }

    public abstract class ElectricObject
    {

        public string objectName {get;set;}
        public List<Tuple<objectValues,double>> objectValues_list;
        public int objectID {get;set;}
        public float X { get; set; }
        public float Y { get; set; }
        public bool isNull {get; set;}
        public float imageLink{ get; set; }
    }

    public class Resistor : ElectricObject
    {
        public Resistor (float x, float y)
        {
            objectName = "Resistor";
            X = x;
            Y = y;
            imageLink = 97;
            objectValues_list = new List<Tuple<objectValues, double>>();
            objectValues_list.Add(new Tuple<objectValues, double>(objectValues.Resistance,10));
        }
        public Resistor (float x, float y, List<Tuple<objectValues, double>> g)
        {
            objectName = "Resistor";
            X = x;
            Y = y;
            imageLink = 97;
            objectValues_list = g;
        }
    }
    public class Cell : ElectricObject
    {
        public Cell (float x, float y)
        {
            objectName = "Cell";
            X = x;
            Y = y;
            imageLink = 92;
            objectValues_list = new List<Tuple<objectValues, double>>();
            objectValues_list.Add(new Tuple<objectValues, double>(objectValues.Voltage,0));
        }
        public Cell (float x, float y, List<Tuple<objectValues, double>> g)
        {
            objectName = "Cell";
            X = x;
            Y = y;
            imageLink = 92;
            objectValues_list = g;
        }
    }
     public class CurrentSourceDC : ElectricObject
    {
        public double current { get; set; }
        public CurrentSourceDC (float x, float y)
        {
            objectName = "CurrentSourceDC";
            X = x;
            Y = y;
            imageLink = 94;
            objectValues_list = new List<Tuple<objectValues, double>>();
            objectValues_list.Add(new Tuple<objectValues, double>(objectValues.Current,0));
        }
        public CurrentSourceDC (float x, float y, List<Tuple<objectValues, double>> g)
        {
            objectName = "CurrentSourceDC";
            X = x;
            Y = y;
            imageLink = 94;
            objectValues_list = g;
        }
    }
     public class CurrentSourceAC : ElectricObject
    {
        public double current { get; set; }
        public CurrentSourceAC (float x, float y)
        {
            objectName = "CurrentSourceAC";
            X = x;
            Y = y;
            imageLink = 94;
            objectValues_list = new List<Tuple<objectValues, double>>();
            objectValues_list.Add(new Tuple<objectValues, double>(objectValues.Current,0));
        }
        public CurrentSourceAC (float x, float y, List<Tuple<objectValues, double>> g)
        {
            objectName = "CurrentSourceAC";
            X = x;
            Y = y;
            imageLink = 94;
            objectValues_list = g;
        }
    }
     public class Coil : ElectricObject
    {
        public double inductance { get; set; }
        public Coil (float x, float y)
        {
            objectName = "Coil";
            X = x;
            Y = y;
            imageLink = 93;
            objectValues_list = new List<Tuple<objectValues, double>>();
            objectValues_list.Add(new Tuple<objectValues, double>(objectValues.Inductance,0));
        }
        public Coil (float x, float y, List<Tuple<objectValues, double>> g)
        {
            objectName = "Coil";
            X = x;
            Y = y;
            imageLink = 93;
            objectValues_list = g;
        }
    }
     public class Capacitor : ElectricObject
    {
        public double Capacity { get; set; }
        public Capacitor (float x, float y)
        {
            objectName = "Capacitor";
            X = x;
            Y = y;
            imageLink = 91;
            objectValues_list = new List<Tuple<objectValues, double>>();
            objectValues_list.Add(new Tuple<objectValues, double>(objectValues.Capacity,0));
        }
        public Capacitor (float x, float y, List<Tuple<objectValues, double>> g)
        {
            objectName = "Capacitor";
            X = x;
            Y = y;
            imageLink = 91;
            objectValues_list = g;
        }
    }
     public class ACSource : ElectricObject
    {
        public double Capacity { get; set; }
        public ACSource (float x, float y)
        {
            objectName = "ACSource";
            X = x;
            Y = y;
            imageLink = 80;
            objectValues_list = new List<Tuple<objectValues, double>>();
            objectValues_list.Add(new Tuple<objectValues, double>(objectValues.Voltage,0));
        }
        public ACSource (float x, float y, List<Tuple<objectValues, double>> g)
        {
            objectName = "ACSource";
            X = x;
            Y = y;
            imageLink = 80;
            objectValues_list = g;
        }
    }
     public class Diode : ElectricObject
    {
        public double diodeValue { get; set; }
        public Diode (float x, float y)
        {
            objectName = "Diode";
            X = x;
            Y = y;
            imageLink = 95;
            objectValues_list = new List<Tuple<objectValues, double>>();
            objectValues_list.Add(new Tuple<objectValues, double>(objectValues.diodeValue,0));
        }
        public Diode (float x, float y, List<Tuple<objectValues, double>> g)
        {
            objectName = "Diode";
            X = x;
            Y = y;
            imageLink = 95;
            objectValues_list = g;
        }
    }
    
    public class Switch : ElectricObject
    {
        public double isOpen { get; set; }
        public Switch (float x, float y)
        {
            objectName = "Switch";
            X = x;
            Y = y;
            imageLink = 95;
            objectValues_list = new List<Tuple<objectValues, double>>();
            objectValues_list.Add(new Tuple<objectValues, double>(objectValues.isOpen,1));
        }
        public Switch (float x, float y, List<Tuple<objectValues, double>> g)
        {
            objectName = "Switch";
            X = x;
            Y = y;
            imageLink = 95;
            objectValues_list = g;
        }
    }

    public class Node : ElectricObject
    {
        public Node (float x, float y)
        {
            X = x;
            Y = y;
            imageLink = 96;
        }
    }
    

    public class Header : ElectricObject
    {
        public Header (float x, float y)
        {
            X = x;
            Y = y;
        }
    }
}

