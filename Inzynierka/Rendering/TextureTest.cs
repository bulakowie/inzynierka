using System.Xml.Serialization;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Common.Input;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Input;
using System.Transactions;
using System.Runtime.InteropServices;
using ElectricData;
using System.Security.AccessControl;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Calculations;
namespace Render
{

    public class TextureTest
    {
        private StringBuilder _inputText = new StringBuilder();
        private string g =""; 
        public TextureTest(string windowTitle, int windowWidth, int windowHeight, ObjectList objects, ConnectionList connections, AnimationList animations, UIList uis)
        {
            this.windowTitle = windowTitle;
            this.windowWidth = windowWidth;
            this.windowHeight = windowHeight;
            this.objects = objects;
            this.connections = connections;
            this.animations = animations;
            this.uis = uis;
        }

        protected string windowTitle { get; set; }
        protected int windowWidth { get; set; }
        protected int windowHeight { get; set; }

        protected ObjectList objects;
        protected ConnectionList connections;

        protected AnimationList animations;
        protected MainRenderer mainRenderer = new MainRenderer();
        bool menuWasActive = false;
        protected TextManager textManager = new TextManager();
        protected UIList uis;


        private GameWindowSettings defaultUstawienia = GameWindowSettings.Default;
        private NativeWindowSettings natynweUstawienia = NativeWindowSettings.Default;


        private float[] _vertices;
        private float[] _vertices1;
        private float[] _vertices2;
        private float[] _vertices3;

        private float[] _vertices4;

        private float[] _vertices5;
        private uint[] _indices;

        private Texture2D _texture;
        private readonly IDictionary<string, int> _uniforms = new Dictionary<string, int>();

        private int _shaderHandle;
        private int _vertexBufferObject;

        private int _elementBufferObject;
        private bool left_or_right_start;
        private bool left_or_right_stop;
        private int _vertexArrayObject;


        public void calculateIndices(int objects_number)
        {

        }
        public void uruchom()
        {
            RenderDataCollector renderDataCollector = new RenderDataCollector();
             _vertices = new float[3];

            _indices = new uint[3];
            natynweUstawienia.Size = new Vector2i(windowWidth, windowHeight);
            natynweUstawienia.Title = windowTitle;
            GameTime gametime = new GameTime();
            using GameWindow gameWindow = new GameWindow(defaultUstawienia, natynweUstawienia);
            gameWindow.TextInput += OnTextInput;
            gameWindow.Resize += (ResizeEventArgs e) =>
        {
            GL.Viewport(0, 0, e.Width, e.Height);

            Program.changeScreenSize(e.Width, e.Height);
        };

            gameWindow.Load += load;
            gameWindow.UpdateFrame += (FrameEventArgs eventArgs) =>
            {
                double time = eventArgs.Time;
                gametime.ElapsedGameTime = TimeSpan.FromMilliseconds(time);
                gametime.TotalGameTime += TimeSpan.FromMilliseconds(time);
                update(gametime, gameWindow);
            };
            gameWindow.RenderFrame += (FrameEventArgs eventArgs) =>
            {
                render(gametime);
                gameWindow.SwapBuffers();
            };
            gameWindow.Run();
        }
        public void init()
        {

        }
        public void load()
        {
            string vertexShader = @"
            #version 330 core
            layout (location = 0) in vec3 aPosition;
            layout (location = 1) in vec2 aTexCoord;
            layout (location =2 ) in float vIndex;
            out vec2 texCoord;
            out float aIndex;
            void main() 
            {
             gl_Position = vec4(aPosition.xyz, 1.0);
                 texCoord = aTexCoord;
                 aIndex = vIndex;
            }";

            string fragmentShader = @"
            #version 330 core
            out vec4 color;
            in vec2 texCoord;
            in float aIndex;
            uniform sampler2D u_Texture[2];
            void main() 
            {
            int index = int(aIndex);
             color = texture(u_Texture[index], texCoord);
            }";


            int vertexShaderId = GL.CreateShader(ShaderType.VertexShaderArb);
            GL.ShaderSource(vertexShaderId, vertexShader);

            GL.CompileShader(vertexShaderId);


            GL.GetShader(vertexShaderId, ShaderParameter.CompileStatus, out var vertexShaderCompilation);

            if (vertexShaderCompilation != (int)All.True)
            {
                Console.WriteLine(GL.GetShaderInfoLog(vertexShaderId));
            }

            int fragmentShaderId = GL.CreateShader(ShaderType.FragmentShader);

            GL.ShaderSource(fragmentShaderId, fragmentShader);
            GL.CompileShader(fragmentShaderId);
            GL.GetShader(fragmentShaderId, ShaderParameter.CompileStatus, out var fragmentShaderCompilation);

            if (fragmentShaderCompilation != (int)All.True)
            {
                Console.WriteLine(GL.GetShaderInfoLog(fragmentShaderId));
            }


            _shaderHandle = GL.CreateProgram();
            GL.AttachShader(_shaderHandle, vertexShaderId);
            GL.AttachShader(_shaderHandle, fragmentShaderId);
            GL.LinkProgram(_shaderHandle);

            GL.DetachShader(_shaderHandle, vertexShaderId);
            GL.DetachShader(_shaderHandle, fragmentShaderId);

            GL.DeleteShader(vertexShaderId);
            GL.DeleteShader(fragmentShaderId);

            GL.GetProgram(_shaderHandle, GetProgramParameterName.ActiveUniforms, out var totalUniforms);
            for (int i = 0; i < totalUniforms; i++)
            {
                string key = GL.GetActiveUniform(_shaderHandle, i, out _, out _);
                int location = GL.GetUniformLocation(_shaderHandle, key);
                _uniforms.Add(key, location);
            }



            _vertexBufferObject = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBufferObject);
            GL.BufferData(BufferTarget.ArrayBuffer, _vertices.Length * sizeof(float), _vertices, BufferUsageHint.StaticDraw);


            _vertexArrayObject = GL.GenVertexArray();
            GL.BindVertexArray(_vertexArrayObject);

            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, sizeof(float) * 6, 0);
            GL.EnableVertexAttribArray(0);

            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 6 * sizeof(float), 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);

            GL.VertexAttribPointer(2, 1, VertexAttribPointerType.Float, false, 6 * sizeof(float), 5 * sizeof(float));
            GL.EnableVertexAttribArray(2);

            _elementBufferObject = GL.GenBuffer();

            GL.BindBuffer(BufferTarget.ElementArrayBuffer, _elementBufferObject);
            GL.BufferData(BufferTarget.ElementArrayBuffer, _indices.Length * sizeof(uint), _indices, BufferUsageHint.StaticDraw);

            int[] samplers = new int[2] { 1, 0 };
            var textureSampleUniformLocation = GetUniformLocation("u_Texture[0]");
            GL.UseProgram(_shaderHandle);
            GL.Uniform1(textureSampleUniformLocation, 2, samplers);

            ResourceManager.Instance.LoadTexture("C:/Users/Koza/Documents/inzynierka/Inzynierka/sprites/font-sample.png");
            ResourceManager.Instance.LoadTexture("C:/Users/Koza/Documents/inzynierka/Inzynierka/sprites/spritesheet1.png");


            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);


        }
        int ret = -1;
            int ret2 = -1;

        int mode; //0 is dragging object, 1 is dragging wire

        public void update(GameTime gametime, GameWindow gameWindow)
        {
            int actionHappened = 1;
            string solution;
            var mouse = gameWindow.MouseState;
            var keyboard = gameWindow.KeyboardState;
           
            RenderDataCollector renderDataCollector = new RenderDataCollector();
            
            var menu = SavingAndLoading.menu;

if (menu.Active)
{
    // IsKeyPressed = tylko w klatce wciśnięcia, więc jedno wciśnięcie = jeden ruch
    if (keyboard.IsKeyPressed(Keys.Down)) menu.Move(1);
    if (keyboard.IsKeyPressed(Keys.Up)) menu.Move(-1);
    if (keyboard.IsKeyPressed(Keys.Escape)) menu.Close();
    else if (keyboard.IsKeyPressed(Keys.Enter)) menu.Confirm();
}

if (menu.Active)
{
    // menu otwarte: TextManager pokazuje listę plików
    textManager.showMenu(menu.GetText(), menu.Selected(), menu.Count());
}
else
{
    if (menuWasActive) textManager.showMenu("", 0, 0);   // menu właśnie się zamknęło: wyczyść tekst
    textManager.writingObjectData(ret2);
    if (1 == textManager.react(readSymbolKeyboard(keyboard), ret2)) ret2 = -1;
    if (_inputText.Length > 0) textManager.receiveInputText(_inputText);
}
_inputText.Clear();
menuWasActive = menu.Active;
                       
            objects.renderVertices(renderDataCollector);
            connections.renderVertices(renderDataCollector);
            animations.renderVertices(renderDataCollector);
            uis.renderVertices(renderDataCollector);
             textManager.renderVertices(renderDataCollector);

            _vertices = mainRenderer.renderVertices(renderDataCollector);

            _indices = mainRenderer.renderIndices(renderDataCollector);
            
            if (keyboard.IsKeyPressed(Keys.Delete))
            {
                ret = objects.gotObjectPressed(mouse.X, mouse.Y);
                connections.KillTheObject(ret);
                objects.KillTheObject(ret);
            }
            if (uis.isAbove(mouse.X, mouse.Y) >= 0)
            {
                if (mouse.IsButtonPressed(MouseButton.Left))
                {
                    int ret_add;
                    int lol =uis.isAbove(mouse.X, mouse.Y);
                    ret_add =objects.addObject(lol, 500, 500) ;
                    if (ret_add < 0)
                    {
                        if (5 ==SavingAndLoading.sorter(lol))
                        {
                            string s = CalculateMain.CalculateMainHub(0);
                            textManager.writeSolution(s);
                            
                            actionHappened = 0;
                        }
                    }
                    connections.isCircuitClosed(objects);
                }
            }
            //Jesli trzyma coś cały czas to:
            if (mouse.IsButtonDown(MouseButton.Left) && ret >= 0)
            {
                objects.mouseDragObject(ret, mouse.X, mouse.Y);
                mode = 0;
            }
            else if (mouse.IsButtonDown(MouseButton.Right) && ret >= 0)
            {
                connections.mouseDragWire(ret, mouse.X, mouse.Y, left_or_right_start, left_or_right_stop);
                mode = 1;
            }
            //pierwsze nacisniecie:
            else if (mouse.IsButtonPressed(MouseButton.Left) && actionHappened == 1)
            {
                 textManager.writeSolution("");
                ret = objects.gotObjectPressed(mouse.X, mouse.Y);
            }
            else if (mouse.IsButtonDown(MouseButton.Right) && actionHappened == 1)
            {
                textManager.writeSolution("");
                ret = objects.gotObjectPressed(mouse.X, mouse.Y);
                if (ret >= 0)
                {
                    left_or_right_start = objects.isLeft(mouse.X, mouse.Y, ret);
                    animations.addInsertAnimation(ret, left_or_right_start);
                }

            }
            else if (mouse.IsButtonDown(MouseButton.Middle) && actionHappened == 1)
            {
                textManager.writeSolution("");
                ret2 = objects.gotObjectPressed(mouse.X, mouse.Y);
            }
            //jesli nie trzyma nic to:
            else
            {
                animations.killInsertAnimation(ret);
                ret = -1;
                if (mode == 1)
                {
                    left_or_right_stop = objects.isLeft(mouse.X, mouse.Y, objects.gotObjectPressed(mouse.X, mouse.Y));
                    connections.mouseDragWire(objects.gotObjectPressed(mouse.X, mouse.Y), mouse.X, mouse.Y, left_or_right_start, left_or_right_stop);
                    connections.isCircuitClosed(objects);

                }
                mode = 0;

                return;
            }

            
        }
        public void render(GameTime gametime)
        {
            GL.ClearColor(Color4.MintCream);
            GL.Clear(ClearBufferMask.ColorBufferBit);
            GL.UseProgram(_shaderHandle);
            GL.BindVertexArray(_vertexArrayObject);
            // GL.DrawArrays(PrimitiveType.Triangles, 0, 3);
            GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBufferObject);

            GL.BufferData(BufferTarget.ArrayBuffer, _vertices.Length * sizeof(float), _vertices, BufferUsageHint.DynamicDraw);
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, _elementBufferObject);

            GL.BufferData(BufferTarget.ElementArrayBuffer, _indices.Length * sizeof(uint), _indices, BufferUsageHint.DynamicDraw);
            GL.DrawElements(PrimitiveType.Triangles, _indices.Length, DrawElementsType.UnsignedInt, 0);
        }

        public int GetUniformLocation(string uniformName) => _uniforms[uniformName];

        void OnTextInput(TextInputEventArgs e)
        {
            _inputText.Append(e.AsString);
        }
        int readSymbolKeyboard (KeyboardState keyboard)
        {
           if (keyboard.IsAnyKeyDown)
            {
                if (keyboard.IsKeyDown(Keys.Backspace)) return 0;
                if (keyboard.IsKeyDown(Keys.Enter)) return 1;
                if (keyboard.IsKeyDown(Keys.Down)) return 2;
                if (keyboard.IsKeyDown(Keys.Up)) return 3;
            }
    return -1;
        }
    }

}