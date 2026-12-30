using System.IO;
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Bomberman_POO
{
    public enum EstadoJuego { Menu, Controles, Jugando, Fin, Pausa, SeleccionPersonajes }
    public enum TipoPowerUp { Escudo, Velocidad, ColocacionRapida, BombaPotenciada, VidaExtra }
    public enum PersonalidadIA { Cazador, Trampero, Estratega }

    public class Game1 : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;

        // ==========================================
        // DIMENSIONES Y REGLAS CLÁSICAS
        // ==========================================
        public const int TamanoCelda = 64;
        public const int AltoHud = 32;
        public const int AnchoPanel = 176;

        public const int ColumnasMapa = 22;
        public const int FilasMapa = 12;
        public const int AnchoMapa = ColumnasMapa * TamanoCelda; // 384 (Al ser modificado el actual es de 768)
        public const int AltoMapa = FilasMapa * TamanoCelda;    // 384 (Al ser modificado el actual es de 768)

        // ESCALA DE RESOLUCIÓN DE PANTALLA
        public const int ResolucionAncho = 800;
        public const int ResolucionAlto = 600;
        public const int AnchoVirtual = AnchoMapa + AnchoPanel; // 1584
        public const int AltoVirtual = AltoHud + AltoMapa;      // 800

        public const int PuntosPorDanio = 10;
        private const int PuntosBonus = 20;
        private const float TiempoBonus = 30f;

        // ==========================================
        // MAPA Y MATRIZ DE PELIGRO COMPARTIDA (0 GC)
        // ==========================================
        private int[,] _mapa;
        public static readonly byte[,] MapaPeligro = new byte[FilasMapa, ColumnasMapa];
        private static readonly List<Point> _bufferCeldas = new List<Point>(32);

        private Texture2D _TexturaPared;
        private Texture2D _TexturaBloque;
        private Texture2D _TexturaSuelo;
        private Texture2D _TexturaSueloQuemado;
        private Texture2D _TexturaBomba;
        public static Texture2D PixelBlanco;
        private Texture2D _texturaSteve;
        private Texture2D _texturaCreeper;
        private Texture2D _texturaZombie;
        private Texture2D _texturaSkeleton;

        private readonly List<Bomba> _bombasActivas = new List<Bomba>(16);
        private readonly List<Explosion> _explosionesActivas = new List<Explosion>(32);
        private readonly List<PowerUp> _powerUpsActivos = new List<PowerUp>(16);
        private readonly bool[,] _celdasQuemadas = new bool[FilasMapa, ColumnasMapa];
        private readonly List<Participante> _participantes = new List<Participante>(4);
        private readonly List<EventoPuntaje> _historial = new List<EventoPuntaje>(32);

        private Jugador _jugadorPrincipal;
        private Jugador _jugadorSecundario;
        private bool _modoDosJugadores = false;
        public static bool ModoDosJugadoresActivo { get; set; } = false;
        public static bool O_ConsumidaPorPowerUpEsteFrame { get; set; } = false;

        // SELECCIÓN DE PERSONAJES
        private int _personajeP1 = -1;
        private int _personajeP2 = -1;
        private int _cursorP1 = 0;
        private int _cursorP2 = 1;
        private int _faseSeleccion = 1; // 1 = Turno P1, 2 = Turno P2, 3 = Listos
        private float _tiempoEsperaInicio = 0f;

        // TEXTURAS DE POWER-UPS
        private Texture2D _texturaPowerUpEscudo;
        private Texture2D _texturaPowerUpVelocidad;
        private Texture2D _texturaPowerUpColocacionRapida;
        private Texture2D _texturaPowerUpBombaPotenciada;
        private Texture2D _texturaPowerUpVidaExtra;

        private SpriteFont _fuentePuntaje;
        private readonly Random _rng = new Random();
        private List<int[,]> _plantillasMapas;
        private int _mapaActualIndice = 0;

        // ==========================================
        // ESTADO DE LA PARTIDA
        // ==========================================
        private EstadoJuego _estado = EstadoJuego.Menu;
        private string _mensajeResultado = "";
        private bool _victoria = false;
        private bool _bonusObtenido = false;
        private float _tiempoTranscurrido = 0f;
        private int _bloquesRotosEnPartida = 0;

        // ==========================================
        // MENÚS Y CONTROLES
        // ==========================================
        private KeyboardState _tecladoAnterior;
        private MouseState _mouseAnterior;
        private int _botonSeleccionado = 0;
        private List<Boton> _botonesMenu;
        private List<Boton> _botonesControles;
        private List<Boton> _botonesFin;
        private List<Boton> _botonesPausa;

        private RenderTarget2D _renderTargetJuego;
        private Texture2D _texturaFondoControles;
        private Texture2D _texturaFondoMenu;

        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;

            _graphics.PreferredBackBufferWidth = ResolucionAncho;
            _graphics.PreferredBackBufferHeight = ResolucionAlto;
        }

        protected override void Initialize()
        {
            _plantillasMapas = CrearMapas();
            CrearBotones();
            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);

            PixelBlanco = new Texture2D(GraphicsDevice, 1, 1);
            PixelBlanco.SetData(new[] { Color.White });

            try { _TexturaBloque = Content.Load<Texture2D>("pared-rompible-pixel-art"); } catch { _TexturaBloque = null; }
            try { _TexturaPared = Content.Load<Texture2D>("pared-irrompible-pixel-art"); } catch { _TexturaPared = null; }
            try { _TexturaSuelo = Content.Load<Texture2D>("suelo-pixel-art"); } catch { _TexturaSuelo = null; }
            try { _TexturaSueloQuemado = Content.Load<Texture2D>("suelo-quemado-pixel-art"); } catch { _TexturaSueloQuemado = null; }
            try { _TexturaBomba = Content.Load<Texture2D>("bomba"); } catch { _TexturaBomba = null; }

            try
            {
                _fuentePuntaje = Content.Load<SpriteFont>("FuentePixel");
                _fuentePuntaje.DefaultCharacter = '?';
            }
            catch
            {
                _fuentePuntaje = null;
            }

            _texturaSteve = CargarTexturaPng("Content/steve_sheet.png");
            _texturaCreeper = CargarTexturaPng("Content/creeper_sheet.png");
            _texturaZombie = CargarTexturaPng("Content/zombie_sheet.png");
            _texturaSkeleton = CargarTexturaPng("Content/skeleton_sheet.png");

            _renderTargetJuego = new RenderTarget2D(GraphicsDevice, AnchoVirtual, AltoVirtual);
            _texturaFondoControles = CargarTexturaPng("Content/fondo_controles.jpg");
            _texturaFondoMenu = CargarTexturaPng("Content/fondo_menu.jpg");

            GenerarTexturasPowerUps(GraphicsDevice);
        }

        private void GenerarTexturasPowerUps(GraphicsDevice gd)
        {
            _texturaPowerUpEscudo = CargarTexturaPng("Content/powerup_escudo.png") ?? CrearTexturaEscudo(gd);
            _texturaPowerUpColocacionRapida = CargarTexturaPng("Content/powerup_colocacion_rapida.png") ?? CrearTexturaColocacionRapida(gd);
            _texturaPowerUpVidaExtra = CargarTexturaPng("Content/powerup_vida_extra.png") ?? CrearTexturaVidaExtra(gd);
            _texturaPowerUpVelocidad = CargarTexturaPng("Content/powerup_velocidad.png") ?? CrearTexturaVelocidad(gd);
            _texturaPowerUpBombaPotenciada = CargarTexturaPng("Content/powerup_bomba_potenciada.png") ?? CrearTexturaBombaPotenciada(gd);
        }

        private Texture2D CrearTexturaEscudo(GraphicsDevice gd)
        {
            int w = 32, h = 32;
            Color[] datos = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Math.Abs(x - 16);
                    int maxDx;
                    if (y < 6) maxDx = -1;
                    else if (y <= 16) maxDx = 11;
                    else maxDx = 11 - (int)((y - 16) * 11.0f / 12.0f);

                    if (dx <= maxDx && y >= 6 && y <= 28)
                    {
                        if (dx == maxDx || y == 6 || y == 28 || (y > 16 && dx >= maxDx - 1))
                            datos[y * w + x] = new Color(0, 210, 255);
                        else if (dx == maxDx - 1 || y == 7)
                            datos[y * w + x] = new Color(20, 80, 160);
                        else
                        {
                            if (dx <= 1 || (y >= 13 && y <= 16))
                                datos[y * w + x] = Color.White;
                            else if (x < 16)
                                datos[y * w + x] = new Color(70, 140, 220);
                            else
                                datos[y * w + x] = new Color(40, 100, 180);
                        }
                    }
                    else
                    {
                        datos[y * w + x] = Color.Transparent;
                    }
                }
            }
            Texture2D tex = new Texture2D(gd, w, h);
            tex.SetData(datos);
            return tex;
        }

        private Texture2D CrearTexturaVelocidad(GraphicsDevice gd)
        {
            int w = 32, h = 32;
            Color[] datos = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float distCentro = (float)Math.Sqrt((x - 16) * (x - 16) + (y - 16) * (y - 16));
                    if (distCentro <= 13)
                    {
                        if (distCentro >= 11)
                            datos[y * w + x] = new Color(0, 220, 255);
                        else
                            datos[y * w + x] = new Color(15, 35, 55);
                    }
                    else
                    {
                        datos[y * w + x] = Color.Transparent;
                    }
                }
            }
            for (int y = 6; y <= 16; y++)
            {
                int cx = 20 - (int)((y - 6) * 9.0f / 10.0f);
                for (int x = cx - 2; x <= cx + 2; x++)
                    if (x >= 0 && x < w) datos[y * w + x] = Color.Gold;
            }
            for (int y = 14; y <= 26; y++)
            {
                int cx = 19 - (int)((y - 14) * 9.0f / 12.0f);
                for (int x = cx - 2; x <= cx + 2; x++)
                    if (x >= 0 && x < w) datos[y * w + x] = Color.Gold;
            }
            for (int y = 8; y <= 14; y++)
            {
                int cx = 20 - (int)((y - 6) * 9.0f / 10.0f);
                if (cx >= 0 && cx < w) datos[y * w + cx] = Color.White;
            }
            for (int y = 16; y <= 22; y++)
            {
                int cx = 19 - (int)((y - 14) * 9.0f / 12.0f);
                if (cx >= 0 && cx < w) datos[y * w + cx] = Color.White;
            }
            Texture2D tex = new Texture2D(gd, w, h);
            tex.SetData(datos);
            return tex;
        }

        private Texture2D CrearTexturaColocacionRapida(GraphicsDevice gd)
        {
            int w = 32, h = 32;
            Color[] datos = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x >= 14 && x <= 18 && y >= 3 && y <= 6)
                    {
                        datos[y * w + x] = Color.Orange;
                        continue;
                    }
                    float distCentro = (float)Math.Sqrt((x - 16) * (x - 16) + (y - 18) * (y - 18));
                    if (distCentro <= 11)
                    {
                        if (distCentro >= 9)
                            datos[y * w + x] = new Color(50, 230, 100);
                        else
                            datos[y * w + x] = new Color(20, 45, 30);
                    }
                    else
                    {
                        datos[y * w + x] = Color.Transparent;
                    }
                }
            }
            for (int i = 0; i <= 6; i++)
            {
                datos[(18 - i) * w + 16] = Color.White;
                if (i <= 5) datos[18 * w + (16 + i)] = Color.Yellow;
            }
            datos[18 * w + 16] = Color.OrangeRed;
            for (int y = 14; y <= 22; y += 4)
            {
                for (int x = 2; x <= 6; x++)
                    datos[y * w + x] = new Color(50, 230, 100) * 0.8f;
            }
            Texture2D tex = new Texture2D(gd, w, h);
            tex.SetData(datos);
            return tex;
        }

        private Texture2D CrearTexturaBombaPotenciada(GraphicsDevice gd)
        {
            int w = 32, h = 32;
            Color[] datos = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if ((x == 20 && y == 4) || (x == 21 && y == 5) || (x == 19 && y == 5))
                    {
                        datos[y * w + x] = Color.Gold;
                        continue;
                    }
                    if ((x == 18 && y == 6) || (x == 17 && y == 7) || (x == 16 && y == 8))
                    {
                        datos[y * w + x] = Color.SandyBrown;
                        continue;
                    }
                    if (x >= 14 && x <= 18 && y >= 9 && y <= 10)
                    {
                        datos[y * w + x] = new Color(130, 20, 190);
                        continue;
                    }

                    float dist = (float)Math.Sqrt((x - 16) * (x - 16) + (y - 19) * (y - 19));
                    if (dist <= 10)
                    {
                        if (dist >= 8.5f)
                            datos[y * w + x] = new Color(220, 70, 255);
                        else
                        {
                            float distBrillo = (float)Math.Sqrt((x - 13) * (x - 13) + (y - 16) * (y - 16));
                            if (distBrillo <= 3)
                                datos[y * w + x] = new Color(250, 200, 255);
                            else
                                datos[y * w + x] = new Color(140, 25, 200);
                        }
                    }
                    else
                    {
                        if ((x == 6 && y == 12) || (x == 26 && y == 14) || (x == 25 && y == 24) || (x == 7 && y == 23))
                            datos[y * w + x] = new Color(200, 50, 255);
                        else
                            datos[y * w + x] = Color.Transparent;
                    }
                }
            }
            Texture2D tex = new Texture2D(gd, w, h);
            tex.SetData(datos);
            return tex;
        }

        private Texture2D CrearTexturaVidaExtra(GraphicsDevice gd)
        {
            int w = 32, h = 32;
            Color[] datos = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int nx = x - 16;
                    int ny = y - 14;

                    float px = nx / 9.5f;
                    float py = -ny / 9.5f;

                    float a = px * px + py * py - 1f;
                    if (a * a * a - px * px * py * py * py <= 0.0f)
                    {
                        float aBorde = px * px + py * py - 0.75f;
                        bool esBorde = (aBorde * aBorde * aBorde - px * px * py * py * py > 0.0f);

                        if (esBorde)
                            datos[y * w + x] = new Color(150, 10, 30);
                        else if (nx >= -6 && nx <= -2 && ny >= -6 && ny <= -2)
                            datos[y * w + x] = Color.White;
                        else
                            datos[y * w + x] = new Color(240, 30, 60);
                    }
                    else
                    {
                        datos[y * w + x] = Color.Transparent;
                    }
                }
            }
            Texture2D tex = new Texture2D(gd, w, h);
            tex.SetData(datos);
            return tex;
        }

        private Texture2D CargarTexturaPng(string ruta)
        {
            string[] candidatos = new string[]
            {
                ruta,
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ruta),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", Path.GetFileName(ruta)),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", ruta),
                Path.Combine(Directory.GetCurrentDirectory(), ruta),
                Path.Combine(Directory.GetCurrentDirectory(), "Content", Path.GetFileName(ruta))
            };

            for (int i = 0; i < candidatos.Length; i++)
            {
                try
                {
                    if (File.Exists(candidatos[i]))
                    {
                        using var stream = File.OpenRead(candidatos[i]);
                        return Texture2D.FromStream(GraphicsDevice, stream);
                    }
                }
                catch { }
            }
            return null;
        }

        // ==========================================
        // MAPAS (base + 5 adicionales, elegidos al azar)
        // ==========================================
        private List<int[,]> CrearMapas()
        {
            return new List<int[,]>
            {
                // Mapa base
                new int[,] {
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,},
                    { 1, 0, 0, 2, 0, 2, 0, 2, 0, 0, 0, 2, 2, 0, 1, 0, 1, 0, 2, 1, 0, 1 },
                    { 1, 0, 1, 0, 1, 0, 1, 1, 2, 1, 0, 1, 1, 2, 1, 0, 0, 0, 2, 0, 0, 1 },
                    { 1, 0, 2, 0, 1, 0, 1, 0, 0, 1, 0, 0, 2, 0, 0, 2, 1, 1, 0, 1, 0, 1 },
                    { 1, 1, 1, 2, 0, 2, 0, 0, 1, 1, 2, 1, 2, 0, 1, 0, 1, 0, 2, 1, 0, 1 },
                    { 1, 0, 2, 0, 1, 0, 1, 0, 2, 1, 0, 0, 1, 2, 0, 2, 0, 0, 1, 1, 2, 1 },
                    { 1, 2, 1, 0, 2, 0, 0, 2, 0, 0, 2, 1, 1, 2, 0, 1, 2, 1, 1, 1, 2, 1 },
                    { 1, 0, 1, 1, 1, 0, 1, 0, 2, 1, 0, 1, 1, 2, 0, 2, 0, 0, 1, 1, 2, 1 },
                    { 1, 0, 2, 0, 0, 2, 1, 1, 0, 1, 0, 2, 2, 0, 1, 0, 1, 0, 0, 1, 0, 1 },
                    { 1, 0, 1, 2, 1, 0, 0, 0, 2, 0, 0, 1, 1, 0, 1, 0, 1, 1, 2, 1, 0, 1 },
                    { 1, 0, 2, 0, 1, 0, 1, 0, 2, 1, 0, 2, 0, 2, 0, 2, 0, 2, 0, 0, 0, 1 },
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }
                },
                // Mapa 2
                new int[,] {
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 },
                    { 1, 0, 0, 0, 2, 1, 2, 0, 0, 2, 2, 0, 0, 0, 2, 1, 2, 0, 0, 0, 0, 1 },
                    { 1, 0, 1, 1, 0, 1, 0, 1, 1, 1, 2, 1, 0, 2, 1, 1, 0, 1, 0, 1, 1, 1 },
                    { 1, 2, 0, 0, 0, 0, 0, 0, 0, 2, 0, 2, 2, 0, 0, 0, 0, 0, 0, 2, 0, 1 },
                    { 1, 1, 0, 1, 1, 1, 1, 1, 0, 1, 1, 2, 1, 0, 1, 1, 1, 1, 1, 0, 1, 1 },
                    { 1, 0, 0, 2, 0, 0, 0, 2, 0, 0, 0, 1, 0, 2, 0, 0, 0, 2, 0, 0, 0, 1 },
                    { 1, 0, 0, 2, 0, 0, 0, 2, 0, 0, 0, 2, 0, 2, 0, 0, 0, 2, 0, 0, 0, 1 },
                    { 1, 1, 0, 1, 1, 1, 1, 1, 0, 1, 1, 2, 1, 1, 1, 1, 1, 1, 0, 1, 1, 1 },
                    { 1, 2, 0, 0, 0, 0, 0, 0, 0, 2, 0, 1, 2, 0, 0, 0, 0, 0, 0, 2, 0, 1 },
                    { 1, 0, 1, 1, 0, 1, 0, 1, 1, 1, 1, 0, 1, 1, 0, 1, 0, 1, 1, 1, 0, 1 },
                    { 1, 0, 0, 0, 2, 1, 2, 0, 0, 0, 0, 1, 0, 0, 2, 1, 2, 0, 0, 0, 0, 1 },
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }
                },
                // Mapa 3
                new int[,] {
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 },
                    { 1, 0, 0, 1, 2, 0, 0, 2, 1, 0, 0, 1, 0, 1, 2, 0, 0, 2, 1, 0, 0, 1 },
                    { 1, 0, 1, 1, 2, 1, 1, 2, 1, 1, 2, 1, 2, 0, 0, 2, 2, 0, 0, 2, 2, 1 },
                    { 1, 2, 2, 0, 0, 2, 2, 0, 0, 2, 0, 0, 2, 0, 0, 2, 2, 0, 0, 2, 2, 1 },
                    { 1, 1, 2, 1, 1, 0, 0, 1, 1, 2, 1, 1, 2, 1, 1, 0, 0, 1, 1, 2, 1, 1 },
                    { 1, 0, 2, 0, 1, 2, 2, 1, 0, 2, 0, 1, 2, 0, 1, 2, 2, 1, 0, 2, 0, 1 },
                    { 1, 0, 2, 0, 1, 2, 2, 1, 0, 2, 0, 0, 2, 0, 1, 2, 2, 1, 0, 2, 0, 1 },
                    { 1, 1, 2, 1, 1, 0, 0, 1, 1, 2, 1, 1, 2, 1, 1, 0, 0, 1, 1, 2, 1, 1 },
                    { 1, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 1 },
                    { 1, 0, 1, 1, 2, 1, 1, 2, 1, 1, 0, 1, 1, 1, 2, 1, 1, 2, 1, 1, 0, 1 },
                    { 1, 0, 0, 1, 2, 0, 0, 2, 1, 0, 0, 2, 0, 1, 2, 0, 0, 2, 1, 0, 0, 1 },
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }
                },
                // Mapa 4
                new int[,] {
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 },
                    { 1, 0, 0, 1, 2, 0, 0, 2, 1, 0, 0, 2, 0, 1, 2, 0, 0, 2, 1, 0, 0, 1 },
                    { 1, 0, 1, 1, 2, 1, 1, 2, 1, 1, 0, 1, 1, 1, 2, 1, 1, 2, 1, 1, 0, 1 },
                    { 1, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 1 },
                    { 1, 1, 2, 1, 1, 0, 0, 1, 1, 2, 1, 1, 0, 1, 1, 0, 0, 1, 1, 2, 1, 1 },
                    { 1, 0, 2, 0, 1, 2, 2, 1, 0, 2, 0, 1, 0, 0, 1, 2, 2, 1, 0, 2, 0, 1 },
                    { 1, 0, 2, 0, 1, 2, 2, 1, 0, 2, 0, 0, 2, 0, 1, 2, 2, 1, 0, 2, 0, 1 },
                    { 1, 1, 2, 1, 1, 0, 0, 1, 1, 2, 1, 1, 2, 1, 1, 0, 0, 1, 1, 2, 1, 1 },
                    { 1, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 1, 1, 1, 2, 1, 1, 2, 1, 1, 0, 1 },
                    { 1, 0, 1, 1, 2, 1, 1, 2, 1, 1, 0, 1, 1, 1, 2, 1, 1, 2, 1, 1, 0, 1 },
                    { 1, 0, 0, 1, 2, 0, 0, 2, 1, 0, 0, 2, 0, 1, 2, 0, 0, 2, 1, 0, 0, 1 },
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }
                },
                // Mapa 5
                new int[,] {
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 },
                    { 1, 0, 0, 2, 2, 2, 2, 2, 2, 0, 0, 1, 0, 2, 2, 2, 2, 2, 2, 0, 0, 1 },
                    { 1, 0, 1, 1, 1, 0, 0, 1, 1, 1, 0, 1, 1, 1, 1, 0, 0, 1, 1, 1, 0, 1 },
                    { 1, 2, 1, 0, 0, 0, 0, 0, 0, 1, 2, 1, 1, 0, 0, 0, 0, 0, 0, 1, 2, 1 },
                    { 1, 2, 1, 0, 1, 1, 1, 1, 0, 1, 2, 0, 2, 0, 1, 1, 1, 1, 0, 1, 2, 1 },
                    { 1, 2, 0, 0, 1, 0, 0, 1, 0, 0, 2, 1, 0, 0, 1, 0, 0, 1, 0, 0, 2, 1 },
                    { 1, 2, 0, 0, 1, 0, 0, 1, 0, 0, 0, 2, 0, 0, 1, 0, 0, 1, 0, 0, 2, 1 },
                    { 1, 2, 1, 0, 1, 1, 1, 1, 0, 1, 2, 1, 1, 0, 1, 1, 1, 1, 0, 1, 2, 1 },
                    { 1, 2, 1, 0, 0, 0, 0, 0, 0, 1, 2, 1, 1, 0, 0, 0, 0, 0, 0, 1, 2, 1 },
                    { 1, 0, 1, 1, 1, 0, 0, 1, 1, 1, 0, 2, 1, 1, 1, 0, 0, 1, 1, 1, 0, 1 },
                    { 1, 0, 0, 2, 2, 2, 2, 2, 2, 0, 2, 0, 0, 2, 2, 2, 2, 2, 2, 0, 0, 1 },
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }
                },
                // Mapa 6
                new int[,] {
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 },
                    { 1, 0, 0, 2, 1, 2, 2, 1, 2, 0, 0, 1, 0, 2, 1, 2, 2, 1, 2, 0, 0, 1 },
                    { 1, 0, 2, 0, 1, 0, 0, 1, 0, 2, 0, 1, 2, 0, 1, 0, 0, 1, 0, 2, 0, 1 },
                    { 1, 2, 0, 2, 0, 2, 2, 0, 2, 0, 2, 0, 0, 2, 0, 2, 2, 0, 2, 0, 2, 1 },
                    { 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1 },
                    { 1, 2, 0, 2, 1, 0, 0, 1, 2, 0, 2, 1, 0, 2, 1, 0, 0, 1, 2, 0, 2, 1 },
                    { 1, 2, 0, 2, 1, 0, 0, 1, 2, 0, 2, 2, 0, 2, 1, 0, 0, 1, 2, 0, 2, 1 },
                    { 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1 },
                    { 1, 2, 0, 2, 0, 2, 2, 0, 2, 0, 2, 1, 0, 2, 0, 2, 2, 0, 2, 0, 2, 1 },
                    { 1, 0, 2, 0, 1, 0, 0, 1, 0, 2, 0, 1, 2, 0, 1, 0, 0, 1, 0, 2, 0, 1 },
                    { 1, 0, 0, 2, 1, 2, 2, 1, 2, 0, 0, 2, 0, 2, 1, 2, 2, 1, 2, 0, 0, 1 },
                    { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }
                }
            };
        }

        private int[,] ObtenerMapaAleatorio()
        {
            if (_plantillasMapas == null || _plantillasMapas.Count == 0)
                _plantillasMapas = CrearMapas();

            _mapaActualIndice = _rng.Next(_plantillasMapas.Count);
            int[,] plantilla = _plantillasMapas[_mapaActualIndice];
            int[,] copia = new int[FilasMapa, ColumnasMapa];
            Array.Copy(plantilla, copia, plantilla.Length);
            return copia;
        }

        private void CrearBotones()
        {
            // BOTONES DEL MENÚ PRINCIPAL (800x600 con margen amplio)
            int anchoBotonMenu = 240, altoBotonMenu = 40;
            int xCentroMenu = (ResolucionAncho - anchoBotonMenu) / 2;

            _botonesMenu = new List<Boton>
            {
                new Boton("1 JUGADOR", new Rectangle(xCentroMenu, 240, anchoBotonMenu, altoBotonMenu), () => { _modoDosJugadores = false; ModoDosJugadoresActivo = false; ReiniciarPartida(); }),
                new Boton("2 JUGADORES", new Rectangle(xCentroMenu, 290, anchoBotonMenu, altoBotonMenu), IniciarSeleccionPersonajes),
                new Boton("CONTROLES", new Rectangle(xCentroMenu, 340, anchoBotonMenu, altoBotonMenu), () => CambiarEstado(EstadoJuego.Controles)),
                new Boton("SALIR", new Rectangle(xCentroMenu, 390, anchoBotonMenu, altoBotonMenu), Exit)
            };

            // BOTÓN DE PANTALLA CONTROLES
            int anchoBotonControles = 200, altoBotonControles = 36;
            int xCentroControles = (ResolucionAncho - anchoBotonControles) / 2;

            _botonesControles = new List<Boton>
            {
                new Boton("VOLVER", new Rectangle(xCentroControles, 535, anchoBotonControles, altoBotonControles), () => CambiarEstado(EstadoJuego.Menu))
            };

            // BOTONES DE FIN DE PARTIDA
            int anchoBotonAccion = 320, altoBotonAccion = 36;
            int xCentroAccion = (ResolucionAncho - anchoBotonAccion) / 2;

            _botonesFin = new List<Boton>
            {
                new Boton("Nuevo juego? Nuevo mapa", new Rectangle(xCentroAccion, 280, anchoBotonAccion, altoBotonAccion), ReiniciarPartida),
                new Boton("Menu", new Rectangle(xCentroAccion, 325, anchoBotonAccion, altoBotonAccion), () => CambiarEstado(EstadoJuego.Menu)),
                new Boton("SALIR", new Rectangle(xCentroAccion, 370, anchoBotonAccion, altoBotonAccion), Exit)
            };

            // BOTONES DE MENÚ PAUSA (Al pulsar tecla 'O')
            _botonesPausa = new List<Boton>
            {
                new Boton("REANUDAR", new Rectangle(xCentroAccion, 270, anchoBotonAccion, altoBotonAccion), ReanudarPartida),
                new Boton("Nuevo juego? Nuevo mapa", new Rectangle(xCentroAccion, 315, anchoBotonAccion, altoBotonAccion), ReiniciarPartida),
                new Boton("Menu", new Rectangle(xCentroAccion, 360, anchoBotonAccion, altoBotonAccion), () => CambiarEstado(EstadoJuego.Menu)),
                new Boton("SALIR", new Rectangle(xCentroAccion, 405, anchoBotonAccion, altoBotonAccion), Exit)
            };
        }

        private void CambiarEstado(EstadoJuego nuevo)
        {
            _estado = nuevo;
            _botonSeleccionado = 0;
        }

        private void PausarPartida()
        {
            CambiarEstado(EstadoJuego.Pausa);
        }

        private void ReanudarPartida()
        {
            CambiarEstado(EstadoJuego.Jugando);
        }

        private void IniciarSeleccionPersonajes()
        {
            _faseSeleccion = 1;
            _personajeP1 = -1;
            _personajeP2 = -1;
            _cursorP1 = 0;
            _cursorP2 = 1;
            _tiempoEsperaInicio = 0f;
            CambiarEstado(EstadoJuego.SeleccionPersonajes);
        }

        private void ReiniciarPartida()
        {
            if (_modoDosJugadores && _personajeP1 >= 0 && _personajeP2 >= 0)
            {
                IniciarPartidaDosJugadores(_personajeP1, _personajeP2);
                return;
            }

            _modoDosJugadores = false;
            ModoDosJugadoresActivo = false;
            _jugadorSecundario = null;

            _mapa = ObtenerMapaAleatorio();
            Array.Clear(_celdasQuemadas, 0, _celdasQuemadas.Length);
            Array.Clear(MapaPeligro, 0, MapaPeligro.Length);

            _bombasActivas.Clear();
            _explosionesActivas.Clear();
            _powerUpsActivos.Clear();
            _participantes.Clear();
            _historial.Clear();

            _tiempoTranscurrido = 0f;
            _bloquesRotosEnPartida = 0;
            _bonusObtenido = false;
            _victoria = false;
            _mensajeResultado = "";

            _jugadorPrincipal = new Jugador(new Vector2(TamanoCelda * 1, TamanoCelda * 1), Color.DodgerBlue, TamanoCelda, "PLAYER 1")
            {
                NumeroJugador = 1,
                TexturaSprite = _texturaSteve
            };
            _participantes.Add(_jugadorPrincipal);

            _participantes.Add(new EnemigoIA(
                new Vector2(TamanoCelda * (ColumnasMapa - 2), TamanoCelda * 1),
                Color.Crimson, TamanoCelda, "CREEPER", _rng, PersonalidadIA.Cazador)
            {
                TexturaSprite = _texturaCreeper
            });

            _participantes.Add(new EnemigoIA(
                new Vector2(TamanoCelda * 1, TamanoCelda * (FilasMapa - 2)),
                Color.DarkOrange, TamanoCelda, "ZOMBI", _rng, PersonalidadIA.Trampero)
            {
                TexturaSprite = _texturaZombie
            });

            _participantes.Add(new EnemigoIA(
                new Vector2(TamanoCelda * (ColumnasMapa - 2), TamanoCelda * (FilasMapa - 2)),
                Color.MediumPurple, TamanoCelda, "ESQUELETO", _rng, PersonalidadIA.Estratega)
            {
                TexturaSprite = _texturaSkeleton
            });

            CambiarEstado(EstadoJuego.Jugando);
        }

        private void IniciarPartidaDosJugadores(int p1Idx, int p2Idx)
        {
            _modoDosJugadores = true;
            ModoDosJugadoresActivo = true;

            // Determinar los dos personajes no elegidos para las IAs (sin repetir ninguno)
            List<int> disponibles = new List<int> { 0, 1, 2, 3 };
            disponibles.Remove(p1Idx);
            disponibles.Remove(p2Idx);

            int ia1Idx = disponibles[0];
            int ia2Idx = disponibles[1];

            _mapa = ObtenerMapaAleatorio();
            Array.Clear(_celdasQuemadas, 0, _celdasQuemadas.Length);
            Array.Clear(MapaPeligro, 0, MapaPeligro.Length);

            _bombasActivas.Clear();
            _explosionesActivas.Clear();
            _powerUpsActivos.Clear();
            _participantes.Clear();
            _historial.Clear();

            _tiempoTranscurrido = 0f;
            _bloquesRotosEnPartida = 0;
            _bonusObtenido = false;
            _victoria = false;
            _mensajeResultado = "";

            // Jugador 1 (Player 1) en esquina superior izquierda (1, 1)
            _jugadorPrincipal = new Jugador(new Vector2(TamanoCelda * 1, TamanoCelda * 1), Color.DodgerBlue, TamanoCelda, "PLAYER 1")
            {
                NumeroJugador = 1,
                TexturaSprite = ObtenerTexturaPersonaje(p1Idx)
            };
            _participantes.Add(_jugadorPrincipal);

            // Jugador 2 (Player 2) en esquina contraria a Player 1 -> Inferior Derecha (ColumnasMapa - 2, FilasMapa - 2)
            _jugadorSecundario = new Jugador(new Vector2(TamanoCelda * (ColumnasMapa - 2), TamanoCelda * (FilasMapa - 2)), Color.OrangeRed, TamanoCelda, "PLAYER 2")
            {
                NumeroJugador = 2,
                TexturaSprite = ObtenerTexturaPersonaje(p2Idx)
            };
            _participantes.Add(_jugadorSecundario);

            // IA 1 en esquina superior derecha (ColumnasMapa - 2, 1)
            _participantes.Add(new EnemigoIA(
                new Vector2(TamanoCelda * (ColumnasMapa - 2), TamanoCelda * 1),
                Color.Crimson, TamanoCelda, ObtenerNombrePersonaje(ia1Idx), _rng, ObtenerPersonalidadPersonaje(ia1Idx))
            {
                TexturaSprite = ObtenerTexturaPersonaje(ia1Idx)
            });

            // IA 2 en esquina inferior izquierda (1, FilasMapa - 2)
            _participantes.Add(new EnemigoIA(
                new Vector2(TamanoCelda * 1, TamanoCelda * (FilasMapa - 2)),
                Color.DarkOrange, TamanoCelda, ObtenerNombrePersonaje(ia2Idx), _rng, ObtenerPersonalidadPersonaje(ia2Idx))
            {
                TexturaSprite = ObtenerTexturaPersonaje(ia2Idx)
            });

            CambiarEstado(EstadoJuego.Jugando);
        }

        private string ObtenerNombrePersonaje(int indice) => indice switch
        {
            0 => "STEVE",
            1 => "CREEPER",
            2 => "ZOMBI",
            3 => "ESQUELETO",
            _ => "DESCONOCIDO"
        };

        private Texture2D ObtenerTexturaPersonaje(int indice) => indice switch
        {
            0 => _texturaSteve,
            1 => _texturaCreeper,
            2 => _texturaZombie,
            3 => _texturaSkeleton,
            _ => null
        };

        private Color ObtenerColorPersonaje(int indice) => indice switch
        {
            0 => Color.DodgerBlue,
            1 => Color.ForestGreen,
            2 => Color.DarkOrange,
            3 => Color.MediumPurple,
            _ => Color.White
        };

        private PersonalidadIA ObtenerPersonalidadPersonaje(int indice) => indice switch
        {
            0 => PersonalidadIA.Cazador,
            1 => PersonalidadIA.Trampero,
            2 => PersonalidadIA.Cazador,
            3 => PersonalidadIA.Estratega,
            _ => PersonalidadIA.Cazador
        };

        protected override void Update(GameTime gameTime)
        {
            KeyboardState teclado = Keyboard.GetState();
            MouseState mouse = Mouse.GetState();
            O_ConsumidaPorPowerUpEsteFrame = false;

            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || (_estado != EstadoJuego.SeleccionPersonajes && teclado.IsKeyDown(Keys.Escape)))
            {
                Exit();
                return;
            }

            switch (_estado)
            {
                case EstadoJuego.Menu:
                    ActualizarBotones(_botonesMenu, teclado, mouse);
                    break;
                case EstadoJuego.Controles:
                    if (TeclaPresionada(teclado, Keys.Back) || TeclaPresionada(teclado, Keys.E) || TeclaPresionada(teclado, Keys.O) || TeclaPresionada(teclado, Keys.Escape)) CambiarEstado(EstadoJuego.Menu);
                    else ActualizarBotones(_botonesControles, teclado, mouse);
                    break;
                case EstadoJuego.Jugando:
                    bool pausaP1 = TeclaPresionada(teclado, Keys.E) || (TeclaPresionada(teclado, Keys.O) && !O_ConsumidaPorPowerUpEsteFrame);
                    bool pausaP2 = TeclaPresionada(teclado, Keys.Enter);

                    if (pausaP1 || pausaP2)
                    {
                        PausarPartida();
                    }
                    else
                    {
                        ActualizarPartida(gameTime);
                    }
                    break;
                case EstadoJuego.Pausa:
                    bool reanudarP1 = TeclaPresionada(teclado, Keys.E) || TeclaPresionada(teclado, Keys.O);
                    bool reanudarP2 = TeclaPresionada(teclado, Keys.Enter);

                    if (reanudarP1 || reanudarP2)
                    {
                        ReanudarPartida();
                    }
                    else
                    {
                        ActualizarBotones(_botonesPausa, teclado, mouse);
                    }
                    break;
                case EstadoJuego.Fin:
                    ActualizarExplosionesVisuales((float)gameTime.ElapsedGameTime.TotalSeconds);
                    ActualizarBotones(_botonesFin, teclado, mouse);
                    break;
                case EstadoJuego.SeleccionPersonajes:
                    ActualizarSeleccionPersonajes(teclado, mouse);
                    break;
            }

            _tecladoAnterior = teclado;
            _mouseAnterior = mouse;
            base.Update(gameTime);
        }

        private void ActualizarSeleccionPersonajes(KeyboardState teclado, MouseState mouse)
        {
            if (TeclaPresionada(teclado, Keys.Escape) || TeclaPresionada(teclado, Keys.Back))
            {
                if (_faseSeleccion == 2)
                {
                    _faseSeleccion = 1;
                    _personajeP1 = -1;
                    return;
                }
                else
                {
                    CambiarEstado(EstadoJuego.Menu);
                    return;
                }
            }

            if (_faseSeleccion == 3)
            {
                _tiempoEsperaInicio -= 0.016f;
                if (_tiempoEsperaInicio <= 0f)
                {
                    IniciarPartidaDosJugadores(_personajeP1, _personajeP2);
                }
                return;
            }

            bool click = mouse.LeftButton == ButtonState.Pressed && _mouseAnterior.LeftButton == ButtonState.Released;

            int anchoTarjeta = 155, altoTarjeta = 250;
            int espaciado = 25;
            int xBase = (ResolucionAncho - (4 * anchoTarjeta + 3 * espaciado)) / 2;
            int yBase = 140;

            for (int i = 0; i < 4; i++)
            {
                Rectangle rectTarjeta = new Rectangle(xBase + i * (anchoTarjeta + espaciado), yBase, anchoTarjeta, altoTarjeta);
                if (rectTarjeta.Contains(mouse.Position))
                {
                    if (_faseSeleccion == 1) _cursorP1 = i;
                    else if (_faseSeleccion == 2 && i != _personajeP1) _cursorP2 = i;

                    if (click)
                    {
                        if (_faseSeleccion == 1)
                        {
                            ConfirmarSeleccionP1();
                            return;
                        }
                        else if (_faseSeleccion == 2 && i != _personajeP1)
                        {
                            ConfirmarSeleccionP2();
                            return;
                        }
                    }
                }
            }

            // Botón Volver al menú
            Rectangle rectVolver = new Rectangle((ResolucionAncho - 200) / 2, 490, 200, 36);
            if (rectVolver.Contains(mouse.Position) && click)
            {
                CambiarEstado(EstadoJuego.Menu);
                return;
            }

            if (_faseSeleccion == 1)
            {
                // Turno P1: Solo con Flechas (sin letras)
                if (TeclaPresionada(teclado, Keys.Left))
                    _cursorP1 = (_cursorP1 - 1 + 4) % 4;
                if (TeclaPresionada(teclado, Keys.Right))
                    _cursorP1 = (_cursorP1 + 1) % 4;

                // Confirmar P1: J, H (PC), F, G (Arcade), Espacio, Enter
                if (TeclaPresionada(teclado, Keys.J) || TeclaPresionada(teclado, Keys.H) ||
                    TeclaPresionada(teclado, Keys.F) || TeclaPresionada(teclado, Keys.G) ||
                    TeclaPresionada(teclado, Keys.Space) || TeclaPresionada(teclado, Keys.Enter))
                {
                    ConfirmarSeleccionP1();
                }
            }
            else if (_faseSeleccion == 2)
            {
                // Turno P2: A / D o Flechas (saltando el personaje ya elegido por P1)
                if (TeclaPresionada(teclado, Keys.A) || TeclaPresionada(teclado, Keys.Left))
                {
                    do { _cursorP2 = (_cursorP2 - 1 + 4) % 4; } while (_cursorP2 == _personajeP1);
                }
                if (TeclaPresionada(teclado, Keys.D) || TeclaPresionada(teclado, Keys.Right))
                {
                    do { _cursorP2 = (_cursorP2 + 1) % 4; } while (_cursorP2 == _personajeP1);
                }

                // Confirmar P2: Q, Espacio (PC), J, H (Arcade), Enter
                if (TeclaPresionada(teclado, Keys.Q) || TeclaPresionada(teclado, Keys.Space) ||
                    TeclaPresionada(teclado, Keys.J) || TeclaPresionada(teclado, Keys.H) ||
                    TeclaPresionada(teclado, Keys.Enter))
                {
                    ConfirmarSeleccionP2();
                }
            }
        }

        private void ConfirmarSeleccionP1()
        {
            _personajeP1 = _cursorP1;
            _faseSeleccion = 2;
            _cursorP2 = (_personajeP1 + 1) % 4;
        }

        private void ConfirmarSeleccionP2()
        {
            if (_cursorP2 == _personajeP1) return;
            _personajeP2 = _cursorP2;
            _faseSeleccion = 3;
            _tiempoEsperaInicio = 0.8f;
        }

        private bool TeclaPresionada(KeyboardState teclado, Keys tecla) =>
            teclado.IsKeyDown(tecla) && _tecladoAnterior.IsKeyUp(tecla);

        private void ActualizarBotones(List<Boton> botones, KeyboardState teclado, MouseState mouse)
        {
            int n = botones.Count;
            if (TeclaPresionada(teclado, Keys.Up) || TeclaPresionada(teclado, Keys.W))
                _botonSeleccionado = (_botonSeleccionado - 1 + n) % n;
            if (TeclaPresionada(teclado, Keys.Down) || TeclaPresionada(teclado, Keys.S))
                _botonSeleccionado = (_botonSeleccionado + 1) % n;

            bool click = mouse.LeftButton == ButtonState.Pressed && _mouseAnterior.LeftButton == ButtonState.Released;

            for (int i = 0; i < n; i++)
            {
                if (botones[i].Area.Contains(mouse.Position))
                {
                    _botonSeleccionado = i;
                    if (click) { botones[i].Accion(); return; }
                }
            }

            if (TeclaPresionada(teclado, Keys.Enter) || TeclaPresionada(teclado, Keys.Space) || TeclaPresionada(teclado, Keys.F) || TeclaPresionada(teclado, Keys.G))
                botones[_botonSeleccionado].Accion();
        }

        private void ActualizarPartida(GameTime gameTime)
        {
            float delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _tiempoTranscurrido += delta;

            // 1. Actualizar mapa de peligro global (1 sola vez para todas las IAs, 0 GC)
            ActualizarMapaPeligroGlobal();

            // 2. Actualizar participantes
            for (int i = 0; i < _participantes.Count; i++)
            {
                Participante p = _participantes[i];
                if (p.EstaVivo)
                {
                    p.ActualizarTemporizadores(delta);
                    p.Update(gameTime, _mapa, _bombasActivas, _participantes, _powerUpsActivos);
                }
            }

            // 3. Recoger Power-Ups (bucle reverso sin LINQ)
            for (int i = _powerUpsActivos.Count - 1; i >= 0; i--)
            {
                PowerUp pw = _powerUpsActivos[i];
                for (int j = 0; j < _participantes.Count; j++)
                {
                    Participante p = _participantes[j];
                    if (p.EstaVivo && p.Celda.X == pw.Celda.X && p.Celda.Y == pw.Celda.Y)
                    {
                        p.AplicarPowerUp(pw.Tipo);
                        RegistrarPuntos(p, 5, $"+{pw.Tipo}");
                        _powerUpsActivos.RemoveAt(i);
                        break;
                    }
                }
            }

            // 4. Actualizar bombas
            for (int i = 0; i < _bombasActivas.Count; i++)
                _bombasActivas[i].Actualizar(delta, TamanoCelda);

            ProcesarExplosiones();
            ActualizarExplosionesVisuales(delta);
            VerificarFinDePartida();
        }

        private void ActualizarMapaPeligroGlobal()
        {
            Array.Clear(MapaPeligro, 0, MapaPeligro.Length);
            for (int i = 0; i < _bombasActivas.Count; i++)
            {
                _bombasActivas[i].MarcarPeligro(_mapa, MapaPeligro);
            }
        }

        private void ProcesarExplosiones()
        {
            bool huboExplosion = true;

            while (huboExplosion)
            {
                huboExplosion = false;

                for (int i = _bombasActivas.Count - 1; i >= 0; i--)
                {
                    if (i >= _bombasActivas.Count) continue;
                    Bomba bomba = _bombasActivas[i];
                    if (!bomba.Explotada) continue;

                    huboExplosion = true;
                    _bombasActivas.RemoveAt(i);

                    bomba.ObtenerCeldasAfectadas(_mapa, _bufferCeldas);

                    for (int cIdx = 0; cIdx < _bufferCeldas.Count; cIdx++)
                    {
                        Point celda = _bufferCeldas[cIdx];

                        // Añadir o refrescar explosión visual
                        bool encontrada = false;
                        for (int eIdx = 0; eIdx < _explosionesActivas.Count; eIdx++)
                        {
                            if (_explosionesActivas[eIdx].Celda.X == celda.X && _explosionesActivas[eIdx].Celda.Y == celda.Y)
                            {
                                _explosionesActivas[eIdx].TiempoRestante = Explosion.Duracion;
                                encontrada = true;
                                break;
                            }
                        }
                        if (!encontrada)
                            _explosionesActivas.Add(new Explosion { Celda = celda });

                        _celdasQuemadas[celda.Y, celda.X] = true;

                        // Destruir power-ups ya expuestos al fuego antes de generar uno nuevo del bloque roto
                        for (int puIdx = _powerUpsActivos.Count - 1; puIdx >= 0; puIdx--)
                        {
                            if (_powerUpsActivos[puIdx].Celda.X == celda.X && _powerUpsActivos[puIdx].Celda.Y == celda.Y)
                                _powerUpsActivos.RemoveAt(puIdx);
                        }

                        // Destruir bloque rompible (25% inicial, sube a 50% luego de romper 2 bloques)
                        if (_mapa[celda.Y, celda.X] == 2)
                        {
                            _mapa[celda.Y, celda.X] = 0;
                            double probabilidadPowerUp = (_bloquesRotosEnPartida >= 2) ? 0.50 : 0.25;
                            _bloquesRotosEnPartida++;

                            if (_rng.NextDouble() < probabilidadPowerUp)
                            {
                                TipoPowerUp tipo = (TipoPowerUp)_rng.Next(0, 5);
                                _powerUpsActivos.Add(new PowerUp { Celda = celda, Tipo = tipo });
                            }
                        }

                        // Reacción en cadena de bombas
                        for (int bIdx = 0; bIdx < _bombasActivas.Count; bIdx++)
                        {
                            if (_bombasActivas[bIdx].Celda.X == celda.X && _bombasActivas[bIdx].Celda.Y == celda.Y)
                                _bombasActivas[bIdx].Detonar();
                        }

                        // Daño a participantes
                        for (int pIdx = 0; pIdx < _participantes.Count; pIdx++)
                        {
                            Participante p = _participantes[pIdx];
                            if (p.EstaVivo && p.Celda.X == celda.X && p.Celda.Y == celda.Y)
                            {
                                AplicarDanio(p, bomba.Propietario, bomba.Danio);
                            }
                        }
                    }
                }
            }
        }

        private void AplicarDanio(Participante victima, Participante atacante, int danio = 1)
        {
            if (!victima.RecibirDanio(danio)) return;

            int deltaPuntos = PuntosPorDanio * danio;

            if (atacante == null || atacante == victima)
            {
                victima.SumarPuntos(-deltaPuntos);
                RegistrarPuntos(victima, -deltaPuntos, "AUTODAÑO");
            }
            else
            {
                atacante.SumarPuntos(deltaPuntos);
                RegistrarPuntos(atacante, deltaPuntos, "A " + victima.Nombre);
                victima.SumarPuntos(-deltaPuntos);
                RegistrarPuntos(victima, -deltaPuntos, "DE " + atacante.Nombre);
            }
        }

        private void RegistrarPuntos(Participante p, int puntos, string detalle)
        {
            _historial.Add(new EventoPuntaje
            {
                Tiempo = _tiempoTranscurrido,
                Nombre = p.Nombre,
                Puntos = puntos,
                Detalle = detalle
            });
        }

        private void ActualizarExplosionesVisuales(float delta)
        {
            for (int i = _explosionesActivas.Count - 1; i >= 0; i--)
            {
                _explosionesActivas[i].TiempoRestante -= delta;
                if (_explosionesActivas[i].TiempoRestante <= 0) _explosionesActivas.RemoveAt(i);
            }
        }

        private void VerificarFinDePartida()
        {
            if (_modoDosJugadores)
            {
                int humanosVivos = 0;
                if (_jugadorPrincipal != null && _jugadorPrincipal.EstaVivo) humanosVivos++;
                if (_jugadorSecundario != null && _jugadorSecundario.EstaVivo) humanosVivos++;

                int iaVivas = 0;
                for (int i = 0; i < _participantes.Count; i++)
                {
                    if (_participantes[i] is EnemigoIA && _participantes[i].EstaVivo)
                        iaVivas++;
                }

                if (humanosVivos == 0)
                {
                    TerminarPartida(false, "¡LOS JUGADORES HAN SIDO ELIMINADOS!");
                }
                else if (iaVivas == 0)
                {
                    if (humanosVivos == 1)
                    {
                        if (_jugadorPrincipal != null && _jugadorPrincipal.EstaVivo)
                            TerminarPartida(true, "¡VICTORIA DE PLAYER 1!");
                        else
                            TerminarPartida(true, "¡VICTORIA DE PLAYER 2!");
                    }
                    else
                    {
                        int totalVivos = 0;
                        Participante ganador = null;
                        for (int i = 0; i < _participantes.Count; i++)
                        {
                            if (_participantes[i].EstaVivo)
                            {
                                totalVivos++;
                                ganador = _participantes[i];
                            }
                        }
                        if (totalVivos <= 1)
                        {
                            if (ganador == _jugadorPrincipal)
                                TerminarPartida(true, "¡VICTORIA DE PLAYER 1!");
                            else if (ganador == _jugadorSecundario)
                                TerminarPartida(true, "¡VICTORIA DE PLAYER 2!");
                            else
                                TerminarPartida(false, "¡TODOS HAN SIDO ELIMINADOS!");
                        }
                    }
                }
            }
            else
            {
                int rivalesVivos = 0;
                for (int i = 0; i < _participantes.Count; i++)
                {
                    if (_participantes[i] != _jugadorPrincipal && _participantes[i].EstaVivo)
                        rivalesVivos++;
                }

                if (!_jugadorPrincipal.EstaVivo) TerminarPartida(false, "¡HAS SIDO ELIMINADO!");
                else if (rivalesVivos == 0) TerminarPartida(true, "¡VICTORIA!");
            }
        }

        private void TerminarPartida(bool victoria, string mensaje = "")
        {
            _victoria = victoria;
            if (victoria && _tiempoTranscurrido < TiempoBonus && _jugadorPrincipal != null && _jugadorPrincipal.EstaVivo)
            {
                _jugadorPrincipal.SumarPuntos(PuntosBonus);
                RegistrarPuntos(_jugadorPrincipal, PuntosBonus, "BONUS RAPIDO");
                _bonusObtenido = true;
            }
            _mensajeResultado = !string.IsNullOrEmpty(mensaje) ? mensaje : (victoria ? "¡VICTORIA!" : "¡HAS SIDO ELIMINADO!");
            CambiarEstado(EstadoJuego.Fin);
        }

        // ==========================================
        // DIBUJO ULTRA-EFICIENTE
        // ==========================================
        protected override void Draw(GameTime gameTime)
        {
            switch (_estado)
            {
                case EstadoJuego.Menu:
                    GraphicsDevice.Clear(new Color(18, 18, 28));
                    _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
                    DibujarMenu();
                    _spriteBatch.End();
                    break;

                case EstadoJuego.Controles:
                    GraphicsDevice.Clear(new Color(18, 18, 28));
                    _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
                    DibujarControles();
                    _spriteBatch.End();
                    break;

                case EstadoJuego.SeleccionPersonajes:
                    GraphicsDevice.Clear(new Color(18, 18, 28));
                    _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
                    DibujarSeleccionPersonajes();
                    _spriteBatch.End();
                    break;

                case EstadoJuego.Jugando:
                case EstadoJuego.Pausa:
                case EstadoJuego.Fin:
                    // 1. Renderizar la jugabilidad nativa (1584x800) en el RenderTarget
                    GraphicsDevice.SetRenderTarget(_renderTargetJuego);
                    GraphicsDevice.Clear(new Color(18, 18, 28));

                    DibujarPartida();

                    _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
                    DibujarHud();
                    DibujarPanel();
                    _spriteBatch.End();

                    // 2. Proyectar la jugabilidad escalada a la resolución 800x600
                    GraphicsDevice.SetRenderTarget(null);
                    GraphicsDevice.Clear(Color.Black);

                    _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
                    _spriteBatch.Draw(_renderTargetJuego, new Rectangle(0, 0, ResolucionAncho, ResolucionAlto), Color.White);

                    // 3. Menús superpuestos (Pausa y Fin) dibujados nítidamente en 800x600
                    if (_estado == EstadoJuego.Fin) DibujarPantallaFin();
                    else if (_estado == EstadoJuego.Pausa) DibujarPantallaPausa();

                    _spriteBatch.End();
                    break;
            }

            base.Draw(gameTime);
        }

        private void DibujarPartida()
        {
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                null, null, null, Matrix.CreateTranslation(0, AltoHud, 0));

            for (int f = 0; f < FilasMapa; f++)
            {
                for (int c = 0; c < ColumnasMapa; c++)
                {
                    Rectangle rect = new Rectangle(c * TamanoCelda, f * TamanoCelda, TamanoCelda, TamanoCelda);

                    if (_celdasQuemadas[f, c])
                        DibujarTexturaOUsuario(_TexturaSueloQuemado, rect, new Color(40, 40, 40));
                    else
                        DibujarTexturaOUsuario(_TexturaSuelo, rect, new Color(45, 115, 45));

                    if (_mapa[f, c] == 1)
                        DibujarTexturaOUsuario(_TexturaPared, rect, new Color(110, 110, 120));
                    else if (_mapa[f, c] == 2)
                        DibujarTexturaOUsuario(_TexturaBloque, rect, new Color(180, 100, 60));
                }
            }

            for (int i = 0; i < _powerUpsActivos.Count; i++)
            {
                PowerUp pw = _powerUpsActivos[i];
                int flotar = (int)(Math.Sin(_tiempoTranscurrido * 5f + i) * 3f);
                Rectangle r = new Rectangle(pw.Celda.X * TamanoCelda + 6, pw.Celda.Y * TamanoCelda + 4 + flotar, TamanoCelda - 12, TamanoCelda - 8);
                Texture2D texPw = pw.Tipo switch
                {
                    TipoPowerUp.Escudo => _texturaPowerUpEscudo,
                    TipoPowerUp.Velocidad => _texturaPowerUpVelocidad,
                    TipoPowerUp.ColocacionRapida => _texturaPowerUpColocacionRapida,
                    TipoPowerUp.BombaPotenciada => _texturaPowerUpBombaPotenciada,
                    TipoPowerUp.VidaExtra => _texturaPowerUpVidaExtra,
                    _ => null
                };

                if (texPw != null)
                {
                    _spriteBatch.Draw(texPw, r, Color.White);
                }
                else
                {
                    DibujarRect(r, Color.Yellow);
                    DibujarBorde(r, 1, Color.White);
                }
            }

            for (int i = 0; i < _bombasActivas.Count; i++)
            {
                Bomba b = _bombasActivas[i];
                float factorPulso = (float)Math.Sin((Bomba.TiempoMecha - b.TiempoRestante) * 12f) * 2f;
                int expand = (int)Math.Max(0, factorPulso);
                Rectangle rectBomba = new Rectangle(
                    b.Celda.X * TamanoCelda - expand,
                    b.Celda.Y * TamanoCelda - expand,
                    TamanoCelda + expand * 2,
                    TamanoCelda + expand * 2);

                Color tinteBase = b.EsPotenciada ? new Color(190, 50, 255) : Color.White;
                Color tinte = b.TiempoRestante < 0.6f && ((int)(b.TiempoRestante * 15)) % 2 == 0 ? Color.Red : tinteBase;
                if (_TexturaBomba != null)
                    _spriteBatch.Draw(_TexturaBomba, rectBomba, tinte);
                else
                {
                    DibujarRect(rectBomba, tinte == Color.Red ? Color.Red : (b.EsPotenciada ? new Color(160, 32, 240) : Color.Black));
                    DibujarBorde(rectBomba, 2, b.EsPotenciada ? Color.Magenta : Color.White);
                }
            }

            for (int i = 0; i < _explosionesActivas.Count; i++)
            {
                Explosion e = _explosionesActivas[i];
                float alfa = MathHelper.Clamp(e.TiempoRestante / Explosion.Duracion, 0f, 1f);
                Rectangle r = new Rectangle(e.Celda.X * TamanoCelda, e.Celda.Y * TamanoCelda, TamanoCelda, TamanoCelda);
                _spriteBatch.Draw(PixelBlanco, r, Color.Gold * (0.85f * alfa));
                Rectangle centroFuego = new Rectangle(r.X + 6, r.Y + 6, r.Width - 12, r.Height - 12);
                _spriteBatch.Draw(PixelBlanco, centroFuego, Color.Red * (0.9f * alfa));
            }

            for (int i = 0; i < _participantes.Count; i++)
            {
                Participante p = _participantes[i];
                if (!p.EstaVivo) continue;

                if (p.TexturaSprite == null)
                {
                    if (p.Nombre == "STEVE") p.TexturaSprite = _texturaSteve;
                    else if (p.Nombre == "CREEPER") p.TexturaSprite = _texturaCreeper;
                    else if (p.Nombre == "ZOMBI") p.TexturaSprite = _texturaZombie;
                    else if (p.Nombre == "ESQUELETO") p.TexturaSprite = _texturaSkeleton;
                }

                Rectangle rectPersonaje = new Rectangle((int)p.Posicion.X, (int)p.Posicion.Y, TamanoCelda, TamanoCelda);
                p.Draw(_spriteBatch, rectPersonaje);

                Vector2 tam = MedirTexto(p.Nombre, 1);
                DibujarTexto(p.Nombre, new Vector2(rectPersonaje.X + (TamanoCelda - tam.X) / 2, rectPersonaje.Y - 6), Color.White, 1);
            }

            _spriteBatch.End();
        }

        private void DibujarTexturaOUsuario(Texture2D tex, Rectangle rect, Color fallback)
        {
            if (tex != null) _spriteBatch.Draw(tex, rect, Color.White);
            else DibujarRect(rect, fallback);
        }

        private void DibujarHud()
        {
            int ancho = AnchoMapa + AnchoPanel;
            DibujarRect(new Rectangle(0, 0, ancho, AltoHud), new Color(15, 15, 25));

            if (_modoDosJugadores && _jugadorSecundario != null)
            {
                string hudP1 = $"P1 VIDAS:{_jugadorPrincipal.Vida} BOMBAS:{_jugadorPrincipal.MaxBombas} PWR:[E:{_jugadorPrincipal.CargasEscudo} V:{_jugadorPrincipal.CargasVelocidad} C:{_jugadorPrincipal.CargasColocacionRapida} B:{_jugadorPrincipal.CargasBombaPotenciada}]";
                DibujarTexto(hudP1, new Vector2(16, 9), Color.Black * 0.85f, 3);
                DibujarTexto(hudP1, new Vector2(14, 7), Color.LightSkyBlue, 3);

                string hudP2 = $"P2 VIDAS:{_jugadorSecundario.Vida} BOMBAS:{_jugadorSecundario.MaxBombas} PWR:[E:{_jugadorSecundario.CargasEscudo} V:{_jugadorSecundario.CargasVelocidad} C:{_jugadorSecundario.CargasColocacionRapida} B:{_jugadorSecundario.CargasBombaPotenciada}]";
                DibujarTexto(hudP2, new Vector2(552, 9), Color.Black * 0.85f, 3);
                DibujarTexto(hudP2, new Vector2(550, 7), Color.Orange, 3);
            }
            else
            {
                string hud = $"VIDAS:{_jugadorPrincipal.Vida}  BOMBAS:{_jugadorPrincipal.MaxBombas}  PWR:[E:{_jugadorPrincipal.CargasEscudo} V:{_jugadorPrincipal.CargasVelocidad} C:{_jugadorPrincipal.CargasColocacionRapida} B:{_jugadorPrincipal.CargasBombaPotenciada}]";
                DibujarTexto(hud, new Vector2(16, 9), Color.Black * 0.85f, 3);
                DibujarTexto(hud, new Vector2(14, 7), Color.Yellow, 3);
            }

            string textoTiempo = $"TIEMPO: {(int)_tiempoTranscurrido}s";
            Vector2 tam = MedirTexto(textoTiempo, 3);
            float xTiempo = AnchoMapa - tam.X - 16;
            DibujarTexto(textoTiempo, new Vector2(xTiempo + 2, 9), Color.Black * 0.85f, 3);
            DibujarTexto(textoTiempo, new Vector2(xTiempo, 7), Color.Cyan, 3);
        }

        private void DibujarPanel()
        {
            int x0 = AnchoMapa;
            DibujarRect(new Rectangle(x0, AltoHud, AnchoPanel, AltoMapa), new Color(25, 25, 38));
            DibujarRect(new Rectangle(x0, AltoHud, 2, AltoMapa), Color.Gray);

            int x = x0 + 8;
            int y = AltoHud + 8;

            DibujarTexto("ESTADISTICAS", new Vector2(x, y), Color.Yellow, 2);
            DibujarTexto($"M{_mapaActualIndice + 1}", new Vector2(x + 125, y), Color.Cyan, 2);
            y += 22;

            for (int i = 0; i < _participantes.Count; i++)
            {
                Participante p = _participantes[i];
                string estado = p.EstaVivo ? $"V:{p.Vida} B:{p.MaxBombas}" : "ELIM";
                Color color = p.EstaVivo ? Color.Lerp(p.ColorParticipante, Color.White, 0.3f) : Color.DarkGray;
                DibujarTexto($"{p.Nombre,-8} {estado}", new Vector2(x, y), color, 2);
                y += 18;
            }

            y += 10;
            DibujarTexto("HISTORIAL", new Vector2(x, y), Color.Yellow, 2);
            y += 20;

            int altoLinea = 14;
            int maxLineas = (AltoHud + AltoMapa - 8 - y) / altoLinea;
            int inicioHistorial = Math.Max(0, _historial.Count - maxLineas);

            for (int i = inicioHistorial; i < _historial.Count; i++)
            {
                EventoPuntaje ev = _historial[i];
                Color color = ev.Puntos >= 0 ? Color.LightGreen : Color.Salmon;
                string linea = $"{(int)ev.Tiempo,2}s {ev.Nombre} {ev.Puntos:+0;-0} {ev.Detalle}";
                DibujarTexto(linea, new Vector2(x, y), color, 1);
                y += altoLinea;
            }
        }

        private void DibujarPantallaFin()
        {
            DibujarRect(new Rectangle(0, 0, ResolucionAncho, ResolucionAlto), Color.Black * 0.82f);

            Color colorTitulo = _victoria ? Color.LimeGreen : Color.Red;
            Vector2 tamTitulo = MedirTexto(_mensajeResultado, 3);
            DibujarTexto(_mensajeResultado, new Vector2((ResolucionAncho - tamTitulo.X) / 2, 45), colorTitulo, 3);

            string textoTiempo = $"TIEMPO DE PARTIDA: {(int)_tiempoTranscurrido}s";
            Vector2 tamTiempo = MedirTexto(textoTiempo, 2);
            DibujarTexto(textoTiempo, new Vector2((ResolucionAncho - tamTiempo.X) / 2, 90), Color.Cyan, 2);

            if (_bonusObtenido)
            {
                string txtBonus = "¡BONUS TIEMPO RECORD (+20 PTS)!";
                Vector2 tamB = MedirTexto(txtBonus, 1);
                DibujarTexto(txtBonus, new Vector2((ResolucionAncho - tamB.X) / 2, 115), Color.Gold, 1);
            }

            int y = 140;
            for (int i = 0; i < _participantes.Count; i++)
            {
                Participante p = _participantes[i];
                string linea = $"{i + 1}. {p.Nombre,-3}  {p.Puntaje,4} PTS  (V:{p.Vida})";
                Vector2 tam = MedirTexto(linea, 2);
                Color color = p == _jugadorPrincipal ? Color.LightSkyBlue : Color.White;
                DibujarTexto(linea, new Vector2((ResolucionAncho - tam.X) / 2, y), color, 2);
                y += 24;
            }

            DibujarBotones(_botonesFin);
        }

        private void DibujarPantallaPausa()
        {
            DibujarRect(new Rectangle(0, 0, ResolucionAncho, ResolucionAlto), Color.Black * 0.82f);

            string titulo = "PAUSA";
            Vector2 tamTitulo = MedirTexto(titulo, 4);
            DibujarTexto(titulo, new Vector2((ResolucionAncho - tamTitulo.X) / 2, 40), Color.Gold, 4);

            string textoTiempo = $"TIEMPO DE PARTIDA: {(int)_tiempoTranscurrido}s";
            Vector2 tamTiempo = MedirTexto(textoTiempo, 2);
            DibujarTexto(textoTiempo, new Vector2((ResolucionAncho - tamTiempo.X) / 2, 85), Color.Cyan, 2);

            int y = 130;
            for (int i = 0; i < _participantes.Count; i++)
            {
                Participante p = _participantes[i];
                string linea = $"{i + 1}. {p.Nombre,-3}  {p.Puntaje,4} PTS  (V:{p.Vida})";
                Vector2 tam = MedirTexto(linea, 2);
                Color color = p == _jugadorPrincipal ? Color.LightSkyBlue : Color.White;
                DibujarTexto(linea, new Vector2((ResolucionAncho - tam.X) / 2, y), color, 2);
                y += 24;
            }

            DibujarBotones(_botonesPausa);
        }

        private void DibujarMenu()
        {
            if (_texturaFondoMenu != null)
            {
                _spriteBatch.Draw(_texturaFondoMenu, new Rectangle(0, 0, ResolucionAncho, ResolucionAlto), Color.White);
            }

            // Título actualizado a BomberCraft
            string titulo = "BOMBERCRAFT";
            Vector2 tam = MedirTexto(titulo, 5);
            float xTitulo = (ResolucionAncho - tam.X) / 2f;
            DibujarTexto(titulo, new Vector2(xTitulo + 3, 73), Color.Black * 0.9f, 5);
            DibujarTexto(titulo, new Vector2(xTitulo, 70), Color.Gold, 5);

            // Sector verde actualizado a "Ultimo Trabajo POO"
            string sub = "Ultimo Trabajo POO";
            Vector2 tamSub = MedirTexto(sub, 2);
            float xSub = (ResolucionAncho - tamSub.X) / 2f;
            DibujarTexto(sub, new Vector2(xSub + 2, 137), Color.Black * 0.9f, 2);
            DibujarTexto(sub, new Vector2(xSub, 135), Color.LimeGreen, 2);

            DibujarBotones(_botonesMenu);
        }

        private void DibujarSeleccionPersonajes()
        {
            if (_texturaFondoMenu != null)
            {
                _spriteBatch.Draw(_texturaFondoMenu, new Rectangle(0, 0, ResolucionAncho, ResolucionAlto), Color.White);
            }
            DibujarRect(new Rectangle(0, 0, ResolucionAncho, ResolucionAlto), Color.Black * 0.72f);

            string titulo = "SELECCION DE PERSONAJES";
            Vector2 tamTitulo = MedirTexto(titulo, 3);
            DibujarTexto(titulo, new Vector2((ResolucionAncho - tamTitulo.X) / 2, 35), Color.Gold, 3);

            string instruccion = _faseSeleccion switch
            {
                1 => "JUGADOR 1: Elige con FLECHAS y confirma con [J], [H] o [ESPACIO]",
                2 => "JUGADOR 2: Elige con [A]/[D] y confirma con [Q], [ESPACIO] o [ENTER]",
                3 => "¡PERSONAJES SELECCIONADOS! ENTRANDO A LA ARENA...",
                _ => ""
            };
            Color colInst = _faseSeleccion switch
            {
                1 => Color.Cyan,
                2 => Color.Orange,
                3 => Color.LimeGreen,
                _ => Color.White
            };
            Vector2 tamInst = MedirTexto(instruccion, 2);
            DibujarTexto(instruccion, new Vector2((ResolucionAncho - tamInst.X) / 2, 85), colInst, 2);

            int anchoTarjeta = 155, altoTarjeta = 250;
            int espaciado = 25;
            int xBase = (ResolucionAncho - (4 * anchoTarjeta + 3 * espaciado)) / 2;
            int yBase = 140;

            for (int i = 0; i < 4; i++)
            {
                Rectangle rect = new Rectangle(xBase + i * (anchoTarjeta + espaciado), yBase, anchoTarjeta, altoTarjeta);

                bool esP1 = (_personajeP1 == i);
                bool esP2 = (_personajeP2 == i);
                bool focoP1 = (_faseSeleccion == 1 && _cursorP1 == i);
                bool focoP2 = (_faseSeleccion == 2 && _cursorP2 == i);

                Color fondo = (focoP1 || focoP2) ? new Color(40, 50, 75) : new Color(25, 25, 38);
                if (esP1) fondo = new Color(20, 40, 70);
                if (esP2) fondo = new Color(60, 35, 20);
                DibujarRect(rect, fondo);

                Color colorBorde = Color.Gray;
                int grosor = 2;
                if (focoP1) { colorBorde = Color.Cyan; grosor = 4; }
                else if (focoP2) { colorBorde = Color.Gold; grosor = 4; }
                else if (esP1) { colorBorde = Color.DodgerBlue; grosor = 3; }
                else if (esP2) { colorBorde = Color.OrangeRed; grosor = 3; }
                DibujarBorde(rect, grosor, colorBorde);

                string nombre = ObtenerNombrePersonaje(i);
                Vector2 tamNom = MedirTexto(nombre, 2);
                DibujarTexto(nombre, new Vector2(rect.X + (anchoTarjeta - tamNom.X) / 2, rect.Y + 15), ObtenerColorPersonaje(i), 2);

                Texture2D tex = ObtenerTexturaPersonaje(i);
                if (tex != null)
                {
                    int frameW = tex.Width / 4;
                    int frameH = tex.Height / 4;
                    Rectangle src = new Rectangle(0, 0, frameW, frameH);
                    Rectangle dest = new Rectangle(rect.X + (anchoTarjeta - 72) / 2, rect.Y + 50, 72, 72);
                    _spriteBatch.Draw(tex, dest, src, Color.White);
                }

                string rol = i switch
                {
                    0 => "EQUILIBRADO",
                    1 => "EXPLOSIVO",
                    2 => "CAZADOR",
                    3 => "ESTRATEGA",
                    _ => ""
                };
                Vector2 tamRol = MedirTexto(rol, 1);
                DibujarTexto(rol, new Vector2(rect.X + (anchoTarjeta - tamRol.X) / 2, rect.Y + 135), Color.LightGray, 1);

                string badge = "";
                Color colBadge = Color.White;
                if (esP1) { badge = "[PLAYER 1]"; colBadge = Color.DodgerBlue; }
                else if (esP2) { badge = "[PLAYER 2]"; colBadge = Color.Orange; }
                else if (_faseSeleccion == 1 && focoP1) { badge = "ELEGIR"; colBadge = Color.Cyan; }
                else if (_faseSeleccion == 2 && focoP2) { badge = "ELEGIR"; colBadge = Color.Gold; }
                else if (_faseSeleccion == 2 && esP1) { badge = "ELEGIDO P1"; colBadge = Color.DarkGray; }
                else if (_faseSeleccion == 3) { badge = "[IA RIVAL]"; colBadge = Color.MediumPurple; }

                if (!string.IsNullOrEmpty(badge))
                {
                    Vector2 tamB = MedirTexto(badge, 2);
                    Rectangle rectBadge = new Rectangle(rect.X + (anchoTarjeta - (int)tamB.X - 16) / 2, rect.Y + 185, (int)tamB.X + 16, 26);
                    DibujarRect(rectBadge, Color.Black * 0.7f);
                    DibujarBorde(rectBadge, 1, colBadge);
                    DibujarTexto(badge, new Vector2(rectBadge.X + 8, rectBadge.Y + 5), colBadge, 2);
                }
            }

            Rectangle btnVolver = new Rectangle((ResolucionAncho - 200) / 2, 490, 200, 36);
            DibujarRect(btnVolver, new Color(40, 40, 60));
            DibujarBorde(btnVolver, 2, Color.White);
            Vector2 tamV = MedirTexto("VOLVER AL MENU", 2);
            DibujarTexto("VOLVER AL MENU", new Vector2(btnVolver.X + (btnVolver.Width - tamV.X) / 2, btnVolver.Y + (btnVolver.Height - tamV.Y) / 2), Color.White, 2);
        }

        private void DibujarControles()
        {
            if (_texturaFondoControles != null)
            {
                _spriteBatch.Draw(_texturaFondoControles, new Rectangle(0, 0, ResolucionAncho, ResolucionAlto), Color.White);
            }

            DibujarRect(new Rectangle(25, 18, 750, 505), Color.Black * 0.78f);
            DibujarBorde(new Rectangle(25, 18, 750, 505), 2, Color.Gold * 0.7f);

            string[] lineas =
            {
                "=== GUIA DE CONTROLES ===",
                "",
                "--- CONTROLES EN PC (TECLADO) ---",
                "P1: SOLO FLECHAS | BOMBAS: [J] y [H] | PAUSA/MENU: [E]",
                "POWER-UPS P1: [U] ESCUDO  [I] VELOCIDAD  [O] C.RAPIDA  [P] POTENCIADA",
                "",
                "P2: TECLAS WASD | BOMBAS: [Q] y [ESPACIO] | PAUSA: [ENTER]",
                "POWER-UPS P2: [1] ESCUDO  [2] VELOCIDAD  [3] C.RAPIDA  [4] POTENCIADA",
                "",
                "--- CONTROLES EN MUEBLE ARCADE ---",
                "P1: PALANCA FLECHAS | BOMBAS: [F] y [G] | PAUSA: BOTON AZUL [O]",
                "POWER-UPS P1: [Y] ESCUDO  [X] VELOCIDAD  [C] C.RAPIDA  [V] POTENCIADA",
                "P2: PALANCA WASD | BOMBAS: [J] y [H] | PAUSA: BOTON AZUL [ENTER]",
                "POWER-UPS P2: [B] ESCUDO  [N] VELOCIDAD  [M] C.RAPIDA  [ESPACIO] POTENCIADA",
                "",
                "--- EFECTOS DE LOS POWER-UPS ---",
                "ESCUDO: Inmunidad 8s | VELOCIDAD: x2 Rapido | POTENCIADA: 2 Dano",
                "COLOC. RAPIDA: 2 bombas seguidas | VIDA EXTRA: Auto (+1 Corazon)"
            };

            int y = 28;
            for (int i = 0; i < lineas.Length; i++)
            {
                string linea = lineas[i];
                if (!string.IsNullOrEmpty(linea))
                {
                    Color col = Color.White;
                    if (linea.StartsWith("===")) col = Color.Gold;
                    else if (linea.StartsWith("---")) col = Color.Yellow;
                    else if (linea.StartsWith("P1: SOLO FLECHAS") || linea.StartsWith("P1: PALANCA")) col = Color.Cyan;
                    else if (linea.StartsWith("POWER-UPS P1:")) col = Color.LightSkyBlue;
                    else if (linea.StartsWith("P2: TECLAS WASD") || linea.StartsWith("P2: PALANCA")) col = Color.Orange;
                    else if (linea.StartsWith("POWER-UPS P2:")) col = Color.PeachPuff;
                    else if (linea.StartsWith("ESCUDO:") || linea.StartsWith("COLOC.")) col = Color.LightGreen;

                    Vector2 tamLinea = MedirTexto(linea, 2);
                    float x = (ResolucionAncho - tamLinea.X) / 2f;
                    DibujarTexto(linea, new Vector2(x + 2, y + 2), Color.Black * 0.9f, 2);
                    DibujarTexto(linea, new Vector2(x, y), col, 2);
                }
                y += 26;
            }

            DibujarBotones(_botonesControles);
        }

        private void DibujarBotones(List<Boton> botones)
        {
            for (int i = 0; i < botones.Count; i++)
            {
                Boton b = botones[i];
                bool sel = i == _botonSeleccionado;
                DibujarRect(b.Area, sel ? new Color(60, 90, 190) : new Color(35, 35, 55));
                DibujarBorde(b.Area, 2, sel ? Color.White : Color.Gray);

                Vector2 tam = MedirTexto(b.Texto, 2);
                DibujarTexto(b.Texto, new Vector2(b.Area.X + (b.Area.Width - tam.X) / 2, b.Area.Y + (b.Area.Height - tam.Y) / 2), Color.White, 2);
            }
        }

        private void DibujarRect(Rectangle r, Color c) => _spriteBatch.Draw(PixelBlanco, r, c);

        private void DibujarBorde(Rectangle r, int g, Color c)
        {
            DibujarRect(new Rectangle(r.X, r.Y, r.Width, g), c);
            DibujarRect(new Rectangle(r.X, r.Bottom - g, r.Width, g), c);
            DibujarRect(new Rectangle(r.X, r.Y, g, r.Height), c);
            DibujarRect(new Rectangle(r.Right - g, r.Y, g, r.Height), c);
        }

        private void DibujarTexto(string texto, Vector2 pos, Color color, int escala)
        {
            if (_fuentePuntaje != null)
            {
                float s = (escala * 7f) / _fuentePuntaje.LineSpacing;
                _spriteBatch.DrawString(_fuentePuntaje, texto, pos, color, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
            }
            else TextoPixel.Dibujar(_spriteBatch, texto, pos, color, escala);
        }

        private Vector2 MedirTexto(string texto, int escala)
        {
            if (_fuentePuntaje != null)
            {
                float s = (escala * 7f) / _fuentePuntaje.LineSpacing;
                return _fuentePuntaje.MeasureString(texto) * s;
            }
            return TextoPixel.Medir(texto, escala);
        }
    }

    // ==========================================
    // CLASES AUXILIARES Y POWER-UPS
    // ==========================================
    public class PowerUp
    {
        public Point Celda;
        public TipoPowerUp Tipo;
    }

    public class Boton
    {
        public Rectangle Area;
        public string Texto;
        public Action Accion;

        public Boton(string texto, Rectangle area, Action accion)
        {
            Texto = texto;
            Area = area;
            Accion = accion;
        }
    }

    public class EventoPuntaje
    {
        public float Tiempo;
        public string Nombre;
        public int Puntos;
        public string Detalle;
    }

    public class Explosion
    {
        public const float Duracion = 0.38f;
        public Point Celda;
        public float TiempoRestante = Duracion;
    }

    // ==========================================
    // BOMBA CLÁSICA
    // ==========================================
    public class Bomba
    {
        public const float TiempoMecha = 1.2f;

        public Point Celda;
        public int Rango = 1;
        public bool Explotada { get; private set; } = false;
        public Participante Propietario;
        public bool EsPotenciada = false;
        public int Danio = 1;

        public bool PuedeTraspasarPropietario { get; private set; } = true;
        public float TiempoRestante => _tiempoRestante;
        public float TiempoRestantePersonalizado { set => _tiempoRestante = value; }

        private float _tiempoRestante = TiempoMecha;

        public void Actualizar(float delta, int tamanoCelda)
        {
            _tiempoRestante -= delta;
            if (_tiempoRestante <= 0) Explotada = true;

            if (PuedeTraspasarPropietario)
            {
                if (Propietario == null || !Propietario.EstaVivo)
                {
                    PuedeTraspasarPropietario = false;
                    return;
                }

                if (!Propietario.ObtenerRectColision().Intersects(ObtenerRect(tamanoCelda)))
                {
                    PuedeTraspasarPropietario = false;
                }
            }
        }

        public bool EsTraspasablePara(Participante p) => p != null && p == Propietario && PuedeTraspasarPropietario;
        public void Detonar() => Explotada = true;

        public Rectangle ObtenerRect(int tamanoCelda) =>
            new Rectangle(Celda.X * tamanoCelda, Celda.Y * tamanoCelda, tamanoCelda, tamanoCelda);

        public void ObtenerCeldasAfectadas(int[,] mapa, List<Point> salida)
        {
            salida.Clear();
            salida.Add(Celda);

            int filas = Game1.FilasMapa;
            int columnas = Game1.ColumnasMapa;

            MarcarLinea(salida, mapa, 0, 1, columnas, filas);
            MarcarLinea(salida, mapa, 0, -1, columnas, filas);
            MarcarLinea(salida, mapa, 0, 2, columnas, filas);
            MarcarLinea(salida, mapa, 0, -2, columnas, filas);
            MarcarLinea(salida, mapa, 1, 0, columnas, filas);
            MarcarLinea(salida, mapa, -1, 0, columnas, filas);
            MarcarLinea(salida, mapa, 2, 0, columnas, filas);
            MarcarLinea(salida, mapa, -2, 0, columnas, filas);
        }

        private void MarcarLinea(List<Point> salida, int[,] mapa, int dx, int dy, int cols, int filas)
        {
            for (int i = 1; i <= Rango; i++)
            {
                int nx = Celda.X + dx * i;
                int ny = Celda.Y + dy * i;
                if (nx < 0 || nx >= cols || ny < 0 || ny >= filas) break;
                if (mapa[ny, nx] == 1) break;

                salida.Add(new Point(nx, ny));
                if (mapa[ny, nx] == 2) break;
            }
        }

        public void MarcarPeligro(int[,] mapa, byte[,] peligro)
        {
            peligro[Celda.Y, Celda.X] = 1;
            int filas = Game1.FilasMapa;
            int columnas = Game1.ColumnasMapa;

            MarcarPeligroDir(mapa, peligro, 0, 1, columnas, filas);
            MarcarPeligroDir(mapa, peligro, 0, -1, columnas, filas);
            MarcarPeligroDir(mapa, peligro, 1, 0, columnas, filas);
            MarcarPeligroDir(mapa, peligro, -1, 0, columnas, filas);
        }

        private void MarcarPeligroDir(int[,] mapa, byte[,] peligro, int dx, int dy, int cols, int filas)
        {
            for (int i = 1; i <= Rango; i++)
            {
                int nx = Celda.X + dx * i;
                int ny = Celda.Y + dy * i;
                if (nx < 0 || nx >= cols || ny < 0 || ny >= filas) break;
                if (mapa[ny, nx] == 1) break;

                peligro[ny, nx] = 1;
                if (mapa[ny, nx] == 2) break;
            }
        }
    }

    // ==========================================
    // PARTICIPANTE BASE
    // ==========================================
    public enum DireccionPersonaje { Abajo = 0, Arriba = 1, Derecha = 2, Izquierda = 3 }

    public class Participante
    {
        public const float DuracionInvulnerable = 1.2f;
        public Texture2D TexturaSprite { get; set; }
        public DireccionPersonaje DireccionActual { get; set; } = DireccionPersonaje.Abajo;
        public float TemporizadorAnimacion { get; set; } = 0f;
        public int CuadroAnimacion { get; set; } = 0;
        public bool SeEstaMoviendo { get; set; } = false;

        public void ActualizarAnimacion(float delta)
        {
            if (SeEstaMoviendo)
            {
                TemporizadorAnimacion += delta * 8.2f;
                CuadroAnimacion = ((int)TemporizadorAnimacion) % 4;
            }
            else
            {
                TemporizadorAnimacion = 0f;
                CuadroAnimacion = 0;
            }
        }
        protected const int MargenColision = 3;

        public string Nombre { get; }
        public Vector2 Posicion { get; set; }
        public bool EstaVivo { get; set; } = true;
        public int Vida { get; protected set; } = 2;
        public int Puntaje { get; private set; } = 0;
        public int MaxBombas { get; protected set; } = 1;
        public int RangoExplosion { get; protected set; } = 1;
        public Color ColorParticipante => _colorParticipante;

        protected Color _colorParticipante;
        protected int _tamanoCelda;
        protected float _speed = 660f;
        private float _tiempoInvulnerable = 0f;

        public Participante(Vector2 posicion, Color color, int tamanoCelda, string nombre)
        {
            Posicion = posicion;
            _colorParticipante = color;
            _tamanoCelda = tamanoCelda;
            Nombre = nombre;
            Vida = 2;
        }

        public Point Celda => new Point(
            (int)((Posicion.X + _tamanoCelda / 2) / _tamanoCelda),
            (int)((Posicion.Y + _tamanoCelda / 2) / _tamanoCelda));

        public bool EsInvulnerable => _tiempoInvulnerable > 0;

        // Cargas de Power-Ups activables
        public int CargasEscudo { get; set; } = 0;
        public int CargasVelocidad { get; set; } = 0;
        public int CargasColocacionRapida { get; set; } = 0;
        public int CargasBombaPotenciada { get; set; } = 0;

        // Temporizadores de efectos activos
        public float TiempoEscudoActivo { get; set; } = 0f;
        public float TiempoVelocidadActiva { get; set; } = 0f;
        public float TiempoColocacionRapidaActiva { get; set; } = 0f;
        public float TiempoBombaPotenciadaActiva { get; set; } = 0f;

        public float VelocidadActual => (TiempoVelocidadActiva > 0) ? (_speed * 2f) : _speed;

        public bool ActivarEscudo()
        {
            if (CargasEscudo > 0)
            {
                CargasEscudo--;
                TiempoEscudoActivo = 8.0f;
                return true;
            }
            return false;
        }

        public bool ActivarVelocidad()
        {
            if (CargasVelocidad > 0)
            {
                CargasVelocidad--;
                TiempoVelocidadActiva = 10.0f;
                return true;
            }
            return false;
        }

        public bool ActivarColocacionRapida()
        {
            if (CargasColocacionRapida > 0)
            {
                CargasColocacionRapida--;
                TiempoColocacionRapidaActiva = 12.0f;
                return true;
            }
            return false;
        }

        public bool ActivarBombaPotenciada()
        {
            if (CargasBombaPotenciada > 0)
            {
                CargasBombaPotenciada--;
                TiempoBombaPotenciadaActiva = 12.0f;
                return true;
            }
            return false;
        }

        public void SumarPuntos(int puntos) => Puntaje += puntos;

        public void AplicarPowerUp(TipoPowerUp tipo)
        {
            switch (tipo)
            {
                case TipoPowerUp.Escudo: CargasEscudo++; break;
                case TipoPowerUp.Velocidad: CargasVelocidad++; break;
                case TipoPowerUp.ColocacionRapida: CargasColocacionRapida++; break;
                case TipoPowerUp.BombaPotenciada: CargasBombaPotenciada++; break;
                case TipoPowerUp.VidaExtra: Vida++; break; // Activándose automáticamente
            }
        }

        public void ActualizarTemporizadores(float delta)
        {
            if (_tiempoInvulnerable > 0) _tiempoInvulnerable -= delta;
            if (TiempoEscudoActivo > 0) TiempoEscudoActivo -= delta;
            if (TiempoVelocidadActiva > 0) TiempoVelocidadActiva -= delta;
            if (TiempoColocacionRapidaActiva > 0) TiempoColocacionRapidaActiva -= delta;
            if (TiempoBombaPotenciadaActiva > 0) TiempoBombaPotenciadaActiva -= delta;
        }

        public virtual bool RecibirDanio(int danio = 1)
        {
            if (!EstaVivo || EsInvulnerable || TiempoEscudoActivo > 0) return false;
            Vida -= danio;
            _tiempoInvulnerable = DuracionInvulnerable;
            if (Vida <= 0) EstaVivo = false;
            return true;
        }

        public virtual void Update(GameTime gameTime, int[,] mapa, List<Bomba> bombas, List<Participante> participantes, List<PowerUp> powerUps) { }

        public virtual void Draw(SpriteBatch spriteBatch, Rectangle rectDestino)
        {
            if (!EstaVivo) return;
            if (EsInvulnerable && ((int)(_tiempoInvulnerable * 12)) % 2 == 0) return;

            if (TexturaSprite != null)
            {
                int frameW = TexturaSprite.Width / 4;
                int frameH = TexturaSprite.Height / 4;
                Rectangle srcRect = new Rectangle(CuadroAnimacion * frameW, (int)DireccionActual * frameH, frameW, frameH);
                spriteBatch.Draw(TexturaSprite, rectDestino, srcRect, Color.White);
            }
            else
            {
                spriteBatch.Draw(Game1.PixelBlanco, rectDestino, _colorParticipante);
            }

            // Aura de Escudo protector
            if (TiempoEscudoActivo > 0)
            {
                float pulso = 0.5f + 0.5f * (float)Math.Sin(TiempoEscudoActivo * 10f);
                Color colAura = Color.Cyan * (0.5f + 0.35f * pulso);
                Rectangle rAura = new Rectangle(rectDestino.X - 3, rectDestino.Y - 3, rectDestino.Width + 6, rectDestino.Height + 6);
                spriteBatch.Draw(Game1.PixelBlanco, new Rectangle(rAura.X, rAura.Y, rAura.Width, 3), colAura);
                spriteBatch.Draw(Game1.PixelBlanco, new Rectangle(rAura.X, rAura.Bottom - 3, rAura.Width, 3), colAura);
                spriteBatch.Draw(Game1.PixelBlanco, new Rectangle(rAura.X, rAura.Y, 3, rAura.Height), colAura);
                spriteBatch.Draw(Game1.PixelBlanco, new Rectangle(rAura.Right - 3, rAura.Y, 3, rAura.Height), colAura);
            }

            // Destello de Velocidad x2
            if (TiempoVelocidadActiva > 0)
            {
                Rectangle rPies = new Rectangle(rectDestino.X + 6, rectDestino.Bottom - 4, rectDestino.Width - 12, 3);
                spriteBatch.Draw(Game1.PixelBlanco, rPies, Color.Gold * 0.85f);
            }

            // Destello de Bomba Potenciada activa
            if (TiempoBombaPotenciadaActiva > 0)
            {
                Rectangle rCabeza = new Rectangle(rectDestino.X + 8, rectDestino.Y - 4, rectDestino.Width - 16, 3);
                spriteBatch.Draw(Game1.PixelBlanco, rCabeza, new Color(210, 60, 255) * 0.9f);
            }
        }

        public Rectangle ObtenerRectColision() => RectEn(Posicion);

        protected Rectangle RectEn(Vector2 pos) =>
            new Rectangle(
                (int)pos.X + MargenColision,
                (int)pos.Y + MargenColision,
                _tamanoCelda - MargenColision * 2,
                _tamanoCelda - MargenColision * 2);

        public int ObtenerMaxBombasActual() => MaxBombas + (TiempoColocacionRapidaActiva > 0 ? 1 : 0);

        protected bool ColocarBombaEn(Point celdaObjetivo, List<Bomba> bombas)
        {
            if (BombasPropias(bombas) >= ObtenerMaxBombasActual()) return false;

            for (int i = 0; i < bombas.Count; i++)
            {
                if (bombas[i].Celda.X == celdaObjetivo.X && bombas[i].Celda.Y == celdaObjetivo.Y) return false;
            }

            bool potenciada = TiempoBombaPotenciadaActiva > 0;
            float mecha = (TiempoColocacionRapidaActiva > 0) ? 0.85f : Bomba.TiempoMecha;

            bombas.Add(new Bomba
            {
                Celda = celdaObjetivo,
                Propietario = this,
                Rango = RangoExplosion,
                EsPotenciada = potenciada,
                Danio = potenciada ? 2 : 1,
                TiempoRestantePersonalizado = mecha
            });
            return true;
        }

        protected int BombasPropias(List<Bomba> bombas)
        {
            int count = 0;
            for (int i = 0; i < bombas.Count; i++)
            {
                if (bombas[i].Propietario == this) count++;
            }
            return count;
        }

        public bool EsColision(Vector2 nuevaPosicion, int[,] mapa, List<Bomba> bombas)
        {
            Rectangle rectNuevo = RectEn(nuevaPosicion);

            int filas = Game1.FilasMapa;
            int columnas = Game1.ColumnasMapa;

            int cIni = rectNuevo.Left / _tamanoCelda;
            int cFin = (rectNuevo.Right - 1) / _tamanoCelda;
            int fIni = rectNuevo.Top / _tamanoCelda;
            int fFin = (rectNuevo.Bottom - 1) / _tamanoCelda;

            for (int f = fIni; f <= fFin; f++)
            {
                for (int c = cIni; c <= cFin; c++)
                {
                    if (f < 0 || f >= filas || c < 0 || c >= columnas) return true;
                    if (mapa[f, c] != 0) return true;
                }
            }

            Rectangle rectActual = RectEn(Posicion);

            for (int i = 0; i < bombas.Count; i++)
            {
                Bomba b = bombas[i];
                if (b.EsTraspasablePara(this)) continue;

                Rectangle rectBomba = b.ObtenerRect(_tamanoCelda);
                if (!rectNuevo.Intersects(rectBomba)) continue;

                if (rectActual.Intersects(rectBomba))
                {
                    Rectangle antes = Rectangle.Intersect(rectActual, rectBomba);
                    Rectangle despues = Rectangle.Intersect(rectNuevo, rectBomba);
                    if (despues.Width * despues.Height <= antes.Width * antes.Height) continue;
                }

                return true;
            }

            return false;
        }
    }

    // ==========================================
    // JUGADOR CON "CORNER SLIDING"
    // ==========================================
    public class Jugador : Participante
    {
        public int NumeroJugador { get; set; } = 1;
        private KeyboardState _tecladoAnterior;

        public Jugador(Vector2 posicion, Color color, int tamanoCelda, string nombre)
            : base(posicion, color, tamanoCelda, nombre)
        {
            _speed = 125f;
            MaxBombas = 1;
            RangoExplosion = 1;
        }

        public override void Update(GameTime gameTime, int[,] mapa, List<Bomba> bombas, List<Participante> participantes, List<PowerUp> powerUps)
        {
            KeyboardState keyboardState = Keyboard.GetState();
            Vector2 input = Vector2.Zero;

            if (NumeroJugador == 1)
            {
                // =========================================================================
                // JUGADOR 1 (PLAYER 1) - CONTROLES
                // =========================================================================
                // Movimiento: ÚNICAMENTE Flechas direccionales (¡Sin letras WASD!)
                if (keyboardState.IsKeyDown(Keys.Up)) input.Y -= 1;
                if (keyboardState.IsKeyDown(Keys.Down)) input.Y += 1;
                if (keyboardState.IsKeyDown(Keys.Left)) input.X -= 1;
                if (keyboardState.IsKeyDown(Keys.Right)) input.X += 1;

                // Bombas: J y H (PC) | F y G (Arcade)
                bool bombaPC = (keyboardState.IsKeyDown(Keys.J) && _tecladoAnterior.IsKeyUp(Keys.J)) ||
                               (keyboardState.IsKeyDown(Keys.H) && _tecladoAnterior.IsKeyUp(Keys.H));
                bool bombaArcade = (keyboardState.IsKeyDown(Keys.F) && _tecladoAnterior.IsKeyUp(Keys.F)) ||
                                   (keyboardState.IsKeyDown(Keys.G) && _tecladoAnterior.IsKeyUp(Keys.G));

                if (bombaPC || bombaArcade) IntentarColocarBomba(bombas);

                // Power-Ups Jugador 1 (Invertidos: U, I, O, P en PC / Y, X, C, V en Arcade):
                // Escudo: PC [U] / Arcade [Y]
                if ((keyboardState.IsKeyDown(Keys.U) && _tecladoAnterior.IsKeyUp(Keys.U)) ||
                    (keyboardState.IsKeyDown(Keys.Y) && _tecladoAnterior.IsKeyUp(Keys.Y)))
                {
                    ActivarEscudo();
                }
                // Velocidad x2: PC [I] / Arcade [X]
                if ((keyboardState.IsKeyDown(Keys.I) && _tecladoAnterior.IsKeyUp(Keys.I)) ||
                    (keyboardState.IsKeyDown(Keys.X) && _tecladoAnterior.IsKeyUp(Keys.X)))
                {
                    ActivarVelocidad();
                }
                // Colocación Rápida: PC [O] / Arcade [C]
                if ((keyboardState.IsKeyDown(Keys.O) && _tecladoAnterior.IsKeyUp(Keys.O)) ||
                    (keyboardState.IsKeyDown(Keys.C) && _tecladoAnterior.IsKeyUp(Keys.C)))
                {
                    if (ActivarColocacionRapida())
                    {
                        Game1.O_ConsumidaPorPowerUpEsteFrame = true;
                    }
                }
                // Bomba Potenciada: PC [P] / Arcade [V]
                if ((keyboardState.IsKeyDown(Keys.P) && _tecladoAnterior.IsKeyUp(Keys.P)) ||
                    (keyboardState.IsKeyDown(Keys.V) && _tecladoAnterior.IsKeyUp(Keys.V)))
                {
                    ActivarBombaPotenciada();
                }
            }
            else if (NumeroJugador == 2)
            {
                // =========================================================================
                // JUGADOR 2 (PLAYER 2) - CONTROLES
                // =========================================================================
                // Movimiento: WASD (Arcade y Teclado)
                if (keyboardState.IsKeyDown(Keys.W)) input.Y -= 1;
                if (keyboardState.IsKeyDown(Keys.S)) input.Y += 1;
                if (keyboardState.IsKeyDown(Keys.A)) input.X -= 1;
                if (keyboardState.IsKeyDown(Keys.D)) input.X += 1;

                // Bombas: Q y ESPACIO (PC) | J y H (Arcade)
                bool bombaPC = (keyboardState.IsKeyDown(Keys.Q) && _tecladoAnterior.IsKeyUp(Keys.Q)) ||
                               (keyboardState.IsKeyDown(Keys.Space) && _tecladoAnterior.IsKeyUp(Keys.Space));
                bool bombaArcade = (keyboardState.IsKeyDown(Keys.J) && _tecladoAnterior.IsKeyUp(Keys.J)) ||
                                   (keyboardState.IsKeyDown(Keys.H) && _tecladoAnterior.IsKeyUp(Keys.H));

                if (bombaPC || bombaArcade) IntentarColocarBomba(bombas);

                // Power-Ups Jugador 2 (Invertidos: 1, 2, 3, 4 en PC / B, N, M, Espacio en Arcade):
                // Escudo: PC [1] / Arcade [B]
                if ((keyboardState.IsKeyDown(Keys.D1) && _tecladoAnterior.IsKeyUp(Keys.D1)) ||
                    (keyboardState.IsKeyDown(Keys.NumPad1) && _tecladoAnterior.IsKeyUp(Keys.NumPad1)) ||
                    (keyboardState.IsKeyDown(Keys.B) && _tecladoAnterior.IsKeyUp(Keys.B)))
                {
                    ActivarEscudo();
                }
                // Velocidad x2: PC [2] / Arcade [N]
                if ((keyboardState.IsKeyDown(Keys.D2) && _tecladoAnterior.IsKeyUp(Keys.D2)) ||
                    (keyboardState.IsKeyDown(Keys.NumPad2) && _tecladoAnterior.IsKeyUp(Keys.NumPad2)) ||
                    (keyboardState.IsKeyDown(Keys.N) && _tecladoAnterior.IsKeyUp(Keys.N)))
                {
                    ActivarVelocidad();
                }
                // Colocación Rápida: PC [3] / Arcade [M]
                if ((keyboardState.IsKeyDown(Keys.D3) && _tecladoAnterior.IsKeyUp(Keys.D3)) ||
                    (keyboardState.IsKeyDown(Keys.NumPad3) && _tecladoAnterior.IsKeyUp(Keys.NumPad3)) ||
                    (keyboardState.IsKeyDown(Keys.M) && _tecladoAnterior.IsKeyUp(Keys.M)))
                {
                    ActivarColocacionRapida();
                }
                // Bomba Potenciada: PC [4]
                if ((keyboardState.IsKeyDown(Keys.D4) && _tecladoAnterior.IsKeyUp(Keys.D4)) ||
                    (keyboardState.IsKeyDown(Keys.NumPad4) && _tecladoAnterior.IsKeyUp(Keys.NumPad4)))
                {
                    ActivarBombaPotenciada();
                }
            }

            if (input != Vector2.Zero)
            {
                SeEstaMoviendo = true;
                if (Math.Abs(input.Y) >= Math.Abs(input.X))
                {
                    if (input.Y > 0) DireccionActual = DireccionPersonaje.Abajo;
                    else if (input.Y < 0) DireccionActual = DireccionPersonaje.Arriba;
                }
                else
                {
                    if (input.X > 0) DireccionActual = DireccionPersonaje.Derecha;
                    else if (input.X < 0) DireccionActual = DireccionPersonaje.Izquierda;
                }

                float delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
                MoverConCornerSliding(input, delta, mapa, bombas);
            }
            else
            {
                SeEstaMoviendo = false;
            }

            ActualizarAnimacion((float)gameTime.ElapsedGameTime.TotalSeconds);
            _tecladoAnterior = keyboardState;
        }

        private void IntentarColocarBomba(List<Bomba> bombas) => ColocarBombaEn(Celda, bombas);

        private void MoverConCornerSliding(Vector2 input, float delta, int[,] mapa, List<Bomba> bombas)
        {
            float avance = VelocidadActual * delta;
            float slideSpeed = VelocidadActual * 0.75f * delta;
            const int ToleranciaAlineacion = 12;

            if (input.X != 0)
            {
                Vector2 targetX = new Vector2(Posicion.X + Math.Sign(input.X) * avance, Posicion.Y);
                if (!EsColision(targetX, mapa, bombas))
                {
                    Posicion = targetX;
                }
                else
                {
                    float offsetY = Posicion.Y % _tamanoCelda;
                    if (offsetY > 0 && offsetY <= ToleranciaAlineacion)
                    {
                        Vector2 slideUp = new Vector2(Posicion.X, Posicion.Y - slideSpeed);
                        if (!EsColision(slideUp, mapa, bombas)) Posicion = slideUp;
                    }
                    else if (offsetY >= _tamanoCelda - ToleranciaAlineacion)
                    {
                        Vector2 slideDown = new Vector2(Posicion.X, Posicion.Y + slideSpeed);
                        if (!EsColision(slideDown, mapa, bombas)) Posicion = slideDown;
                    }
                }
            }

            if (input.Y != 0)
            {
                Vector2 targetY = new Vector2(Posicion.X, Posicion.Y + Math.Sign(input.Y) * avance);
                if (!EsColision(targetY, mapa, bombas))
                {
                    Posicion = targetY;
                }
                else
                {
                    float offsetX = Posicion.X % _tamanoCelda;
                    if (offsetX > 0 && offsetX <= ToleranciaAlineacion)
                    {
                        Vector2 slideLeft = new Vector2(Posicion.X - slideSpeed, Posicion.Y);
                        if (!EsColision(slideLeft, mapa, bombas)) Posicion = slideLeft;
                    }
                    else if (offsetX >= _tamanoCelda - ToleranciaAlineacion)
                    {
                        Vector2 slideRight = new Vector2(Posicion.X + slideSpeed, Posicion.Y);
                        if (!EsColision(slideRight, mapa, bombas)) Posicion = slideRight;
                    }
                }
            }
        }
    }

    // ==========================================
    // BUFFER ESTÁTICO DE RUTA (0 ASIGNACIONES EN HEAP)
    // ==========================================
    public static class PathBuffer
    {
        public static readonly Point[] Queue = new Point[Game1.FilasMapa * Game1.ColumnasMapa];
        public static readonly Point[,] Prev = new Point[Game1.FilasMapa, Game1.ColumnasMapa];
        public static readonly bool[,] Visited = new bool[Game1.FilasMapa, Game1.ColumnasMapa];
        public static readonly int[,] Dist = new int[Game1.FilasMapa, Game1.ColumnasMapa];
        public static readonly List<Point> Resultado = new List<Point>(32);
        public static readonly List<Point> CeldasTemp = new List<Point>(32);
    }

    // ==========================================
    // IA ENEMIGA NIVEL EXPERTO OPTIMIZADA
    // ==========================================
    public class EnemigoIA : Participante
    {
        private static readonly Point[] Direcciones =
        {
            new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0)
        };

        private readonly Random _rng;
        private readonly PersonalidadIA _personalidad;
        private float _cooldownBomba = 0f;
        private bool _moviendo = false;
        private Point _celdaDestino;
        private Point _celdaOrigen;

        public EnemigoIA(Vector2 posicion, Color color, int tamanoCelda, string nombre, Random rng, PersonalidadIA personalidad = PersonalidadIA.Cazador)
            : base(posicion, color, tamanoCelda, nombre)
        {
            _speed = 120f;
            MaxBombas = 1;
            RangoExplosion = 1;
            _rng = rng ?? new Random();
            _personalidad = personalidad;
        }

        public override void Update(GameTime gameTime, int[,] mapa, List<Bomba> bombas, List<Participante> participantes, List<PowerUp> powerUps)
        {
            if (!EstaVivo) return;

            float delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_cooldownBomba > 0) _cooldownBomba -= delta;

            EvaluarUsoPowerUpsIA(Celda, participantes);

            if (_moviendo)
            {
                SeEstaMoviendo = true;
                int dx = _celdaDestino.X - Celda.X;
                int dy = _celdaDestino.Y - Celda.Y;
                if (dy > 0) DireccionActual = DireccionPersonaje.Abajo;
                else if (dy < 0) DireccionActual = DireccionPersonaje.Arriba;
                else if (dx > 0) DireccionActual = DireccionPersonaje.Derecha;
                else if (dx < 0) DireccionActual = DireccionPersonaje.Izquierda;

                if (Game1.MapaPeligro[_celdaDestino.Y, _celdaDestino.X] > 0 && Game1.MapaPeligro[Celda.Y, Celda.X] == 0)
                {
                    _moviendo = false;
                    SeEstaMoviendo = false;
                    Posicion = new Vector2(Celda.X * _tamanoCelda, Celda.Y * _tamanoCelda);
                }
                else if (BombaBloquea(_celdaDestino, bombas) && !ObtenerRectColision().Intersects(RectCelda(_celdaDestino)))
                {
                    Point tmp = _celdaDestino;
                    _celdaDestino = _celdaOrigen;
                    _celdaOrigen = tmp;
                }

                if (!AvanzarHacia(_celdaDestino, delta))
                {
                    ActualizarAnimacion(delta);
                    return;
                }
                _moviendo = false;
                SeEstaMoviendo = false;
            }
            else
            {
                SeEstaMoviendo = false;
            }

            ActualizarAnimacion(delta);
            TomarDecisionMaestra(mapa, bombas, participantes, powerUps);
        }

        private void EvaluarUsoPowerUpsIA(Point yo, List<Participante> participantes)
        {
            int distMinRival = int.MaxValue;
            for (int i = 0; i < participantes.Count; i++)
            {
                Participante p = participantes[i];
                if (p != this && p.EstaVivo)
                {
                    int d = DistanciaManhattan(yo, p.Celda);
                    if (d < distMinRival) distMinRival = d;
                }
            }

            if (CargasEscudo > 0 && TiempoEscudoActivo <= 0 &&
                (Game1.MapaPeligro[yo.Y, yo.X] > 0 || distMinRival <= 2))
            {
                ActivarEscudo();
            }

            if (CargasVelocidad > 0 && TiempoVelocidadActiva <= 0 &&
                (Game1.MapaPeligro[yo.Y, yo.X] > 0 || _moviendo || distMinRival <= 10))
            {
                ActivarVelocidad();
            }

            if (CargasColocacionRapida > 0 && TiempoColocacionRapidaActiva <= 0 && distMinRival <= 5)
            {
                ActivarColocacionRapida();
            }
        }

        private void TomarDecisionMaestra(int[,] mapa, List<Bomba> bombas, List<Participante> participantes, List<PowerUp> powerUps)
        {
            Point yo = Celda;

            // 1. Huida inmediata si está en zona de explosión
            if (Game1.MapaPeligro[yo.Y, yo.X] > 0)
            {
                if (BuscarRutaEscapePerfecto(yo, mapa, bombas) && PathBuffer.Resultado.Count > 0)
                {
                    IniciarMovimiento(PathBuffer.Resultado[0]);
                    return;
                }
            }

            // Buscar rivales vivos sin LINQ (priorizando el jugador humano vivo más cercano)
            Participante rivalPrincipal = null;
            int menorDistRivalSel = int.MaxValue;
            for (int i = 0; i < participantes.Count; i++)
            {
                Participante p = participantes[i];
                if (p != this && p.EstaVivo)
                {
                    int d = DistanciaManhattan(yo, p.Celda);
                    if (p is Jugador) d -= 5;
                    if (d < menorDistRivalSel)
                    {
                        menorDistRivalSel = d;
                        rivalPrincipal = p;
                    }
                }
            }
            if (rivalPrincipal == null) return;

            bool puedePonerBomba = _cooldownBomba <= 0 && BombasPropias(bombas) < ObtenerMaxBombasActual() && !HayBombaEn(yo, bombas);

            // 2. Trampa Mortal (Encierro)
            if (puedePonerBomba)
            {
                for (int i = 0; i < participantes.Count; i++)
                {
                    Participante rival = participantes[i];
                    if (rival != this && rival.EstaVivo && DistanciaManhattan(yo, rival.Celda) <= 3)
                    {
                        if (VerificarSiBombaEncierraARival(yo, rival.Celda, mapa, bombas))
                        {
                            if (BuscarRutaEscapeConBombaSimulada(yo, mapa, bombas) && PathBuffer.Resultado.Count > 0)
                            {
                                if (CargasBombaPotenciada > 0 && TiempoBombaPotenciadaActiva <= 0) ActivarBombaPotenciada();
                                if (ColocarBombaEn(yo, bombas))
                                {
                                    _cooldownBomba = (TiempoColocacionRapidaActiva > 0) ? 0.15f : 0.4f;
                                    IniciarMovimiento(PathBuffer.Resultado[0]);
                                    return;
                                }
                            }
                        }
                    }
                }
            }

            // 3. Farmear Power-Ups cercanos
            if (powerUps.Count > 0 && (_personalidad == PersonalidadIA.Estratega || _rng.NextDouble() < 0.75))
            {
                PowerUp mejorPw = null;
                int menorDist = int.MaxValue;
                for (int i = 0; i < powerUps.Count; i++)
                {
                    PowerUp pw = powerUps[i];
                    if (Game1.MapaPeligro[pw.Celda.Y, pw.Celda.X] == 0)
                    {
                        int d = DistanciaManhattan(yo, pw.Celda);
                        if (d < menorDist && d <= 7)
                        {
                            menorDist = d;
                            mejorPw = pw;
                        }
                    }
                }

                if (mejorPw != null && BuscarRutaBFS(yo, mejorPw.Celda, mapa, bombas) && PathBuffer.Resultado.Count > 0)
                {
                    IniciarMovimiento(PathBuffer.Resultado[0]);
                    return;
                }
            }

            // 4. Ataque con Cobertura en Cruz
            if (puedePonerBomba)
            {
                bool alineadoConRival = false;
                for (int i = 0; i < participantes.Count; i++)
                {
                    Participante r = participantes[i];
                    if (r != this && r.EstaVivo && EstaEnLineaDeFuego(yo, r.Celda, RangoExplosion, mapa))
                    {
                        alineadoConRival = true;
                        break;
                    }
                }

                if (alineadoConRival && BuscarRutaEscapeConBombaSimulada(yo, mapa, bombas))
                {
                    if (CargasBombaPotenciada > 0 && TiempoBombaPotenciadaActiva <= 0) ActivarBombaPotenciada();
                    if (CargasColocacionRapida > 0 && TiempoColocacionRapidaActiva <= 0) ActivarColocacionRapida();
                    if (ColocarBombaEn(yo, bombas))
                    {
                        _cooldownBomba = (TiempoColocacionRapidaActiva > 0) ? 0.15f : 0.5f;
                        IniciarMovimiento(PathBuffer.Resultado[0]);
                        return;
                    }
                }
            }

            // 5. Destrucción de bloques hacia el rival
            if (BuscarRutaDijkstra(yo, rivalPrincipal.Celda, mapa, bombas) && PathBuffer.Resultado.Count > 0)
            {
                Point siguientePaso = PathBuffer.Resultado[0];

                if (mapa[siguientePaso.Y, siguientePaso.X] == 2 && puedePonerBomba)
                {
                    if (BuscarRutaEscapeConBombaSimulada(yo, mapa, bombas) && PathBuffer.Resultado.Count > 0)
                    {
                        if (ColocarBombaEn(yo, bombas))
                        {
                            _cooldownBomba = (TiempoColocacionRapidaActiva > 0) ? 0.15f : 0.5f;
                            IniciarMovimiento(PathBuffer.Resultado[0]);
                            return;
                        }
                    }
                }
                else if (EsTransitable(siguientePaso, mapa, bombas) && Game1.MapaPeligro[siguientePaso.Y, siguientePaso.X] == 0)
                {
                    IniciarMovimiento(siguientePaso);
                    return;
                }
            }

            // 6. Patrulla segura
            Point mejorOpcion = new Point(-1, -1);
            int menorDistRival = int.MaxValue;
            for (int i = 0; i < Direcciones.Length; i++)
            {
                Point vecino = new Point(yo.X + Direcciones[i].X, yo.Y + Direcciones[i].Y);
                if (EsTransitable(vecino, mapa, bombas) && Game1.MapaPeligro[vecino.Y, vecino.X] == 0)
                {
                    int dist = DistanciaManhattan(vecino, rivalPrincipal.Celda);
                    if (dist < menorDistRival)
                    {
                        menorDistRival = dist;
                        mejorOpcion = vecino;
                    }
                }
            }

            if (mejorOpcion.X >= 0)
            {
                IniciarMovimiento(mejorOpcion);
            }
        }

        private bool HayBombaEn(Point c, List<Bomba> bombas)
        {
            for (int i = 0; i < bombas.Count; i++)
                if (bombas[i].Celda.X == c.X && bombas[i].Celda.Y == c.Y) return true;
            return false;
        }

        private bool VerificarSiBombaEncierraARival(Point celdaBomba, Point celdaRival, int[,] mapa, List<Bomba> bombas)
        {
            Bomba hipotetica = new Bomba { Celda = celdaBomba, Rango = RangoExplosion, Propietario = this };
            hipotetica.ObtenerCeldasAfectadas(mapa, PathBuffer.CeldasTemp);

            bool tocaAlRival = false;
            for (int i = 0; i < PathBuffer.CeldasTemp.Count; i++)
            {
                if (PathBuffer.CeldasTemp[i].X == celdaRival.X && PathBuffer.CeldasTemp[i].Y == celdaRival.Y)
                {
                    tocaAlRival = true;
                    break;
                }
            }
            if (!tocaAlRival) return false;

            Array.Clear(PathBuffer.Visited, 0, PathBuffer.Visited.Length);
            int head = 0, tail = 0;
            PathBuffer.Queue[tail++] = celdaRival;
            PathBuffer.Visited[celdaRival.Y, celdaRival.X] = true;

            int exploradas = 0;
            while (head < tail && exploradas < 15)
            {
                Point actual = PathBuffer.Queue[head++];
                exploradas++;

                bool enFuego = false;
                for (int i = 0; i < PathBuffer.CeldasTemp.Count; i++)
                {
                    if (PathBuffer.CeldasTemp[i].X == actual.X && PathBuffer.CeldasTemp[i].Y == actual.Y)
                    {
                        enFuego = true;
                        break;
                    }
                }

                if (!enFuego && mapa[actual.Y, actual.X] == 0 && (actual.X != celdaBomba.X || actual.Y != celdaBomba.Y))
                    return false; // El rival puede escapar

                for (int d = 0; d < Direcciones.Length; d++)
                {
                    Point v = new Point(actual.X + Direcciones[d].X, actual.Y + Direcciones[d].Y);
                    if (DentroDelMapa(v) && mapa[v.Y, v.X] == 0 &&
                        (v.X != celdaBomba.X || v.Y != celdaBomba.Y) &&
                        !HayBombaEn(v, bombas) && !PathBuffer.Visited[v.Y, v.X])
                    {
                        PathBuffer.Visited[v.Y, v.X] = true;
                        PathBuffer.Queue[tail++] = v;
                    }
                }
            }
            return true;
        }

        private bool BuscarRutaEscapePerfecto(Point inicio, int[,] mapa, List<Bomba> bombas)
        {
            Array.Clear(PathBuffer.Visited, 0, PathBuffer.Visited.Length);
            int head = 0, tail = 0;
            PathBuffer.Queue[tail++] = inicio;
            PathBuffer.Visited[inicio.Y, inicio.X] = true;

            while (head < tail)
            {
                Point actual = PathBuffer.Queue[head++];

                if ((actual.X != inicio.X || actual.Y != inicio.Y) && Game1.MapaPeligro[actual.Y, actual.X] == 0)
                {
                    int salidas = 0;
                    for (int d = 0; d < Direcciones.Length; d++)
                        if (EsTransitable(new Point(actual.X + Direcciones[d].X, actual.Y + Direcciones[d].Y), mapa, bombas))
                            salidas++;

                    if (salidas >= 1)
                    {
                        ReconstruirRuta(inicio, actual);
                        return true;
                    }
                }

                for (int d = 0; d < Direcciones.Length; d++)
                {
                    Point v = new Point(actual.X + Direcciones[d].X, actual.Y + Direcciones[d].Y);
                    if (EsTransitable(v, mapa, bombas) && !PathBuffer.Visited[v.Y, v.X])
                    {
                        PathBuffer.Visited[v.Y, v.X] = true;
                        PathBuffer.Prev[v.Y, v.X] = actual;
                        PathBuffer.Queue[tail++] = v;
                    }
                }
            }
            return false;
        }

        private bool BuscarRutaEscapeConBombaSimulada(Point celdaBomba, int[,] mapa, List<Bomba> bombas)
        {
            Bomba b = new Bomba { Celda = celdaBomba, Rango = RangoExplosion, Propietario = this };
            b.ObtenerCeldasAfectadas(mapa, PathBuffer.CeldasTemp);

            Array.Clear(PathBuffer.Visited, 0, PathBuffer.Visited.Length);
            int head = 0, tail = 0;
            PathBuffer.Queue[tail++] = celdaBomba;
            PathBuffer.Visited[celdaBomba.Y, celdaBomba.X] = true;

            while (head < tail)
            {
                Point actual = PathBuffer.Queue[head++];

                bool tocaFuego = false;
                for (int i = 0; i < PathBuffer.CeldasTemp.Count; i++)
                {
                    if (PathBuffer.CeldasTemp[i].X == actual.X && PathBuffer.CeldasTemp[i].Y == actual.Y)
                    {
                        tocaFuego = true;
                        break;
                    }
                }

                if ((actual.X != celdaBomba.X || actual.Y != celdaBomba.Y) && !tocaFuego && Game1.MapaPeligro[actual.Y, actual.X] == 0)
                {
                    ReconstruirRuta(celdaBomba, actual);
                    return true;
                }

                for (int d = 0; d < Direcciones.Length; d++)
                {
                    Point v = new Point(actual.X + Direcciones[d].X, actual.Y + Direcciones[d].Y);
                    if (EsTransitable(v, mapa, bombas) && !PathBuffer.Visited[v.Y, v.X])
                    {
                        PathBuffer.Visited[v.Y, v.X] = true;
                        PathBuffer.Prev[v.Y, v.X] = actual;
                        PathBuffer.Queue[tail++] = v;
                    }
                }
            }
            return false;
        }

        private bool EstaEnLineaDeFuego(Point origen, Point objetivo, int rango, int[,] mapa)
        {
            if (origen.X != objetivo.X && origen.Y != objetivo.Y) return false;

            int dx = Math.Sign(objetivo.X - origen.X);
            int dy = Math.Sign(objetivo.Y - origen.Y);
            int dist = Math.Max(Math.Abs(objetivo.X - origen.X), Math.Abs(objetivo.Y - origen.Y));

            if (dist > rango) return false;

            for (int i = 1; i <= dist; i++)
            {
                int cx = origen.X + dx * i;
                int cy = origen.Y + dy * i;
                if (mapa[cy, cx] != 0) return false;
            }
            return true;
        }

        private void IniciarMovimiento(Point siguiente)
        {
            _celdaOrigen = Celda;
            _celdaDestino = siguiente;
            _moviendo = true;
            SeEstaMoviendo = true;

            int dx = siguiente.X - Celda.X;
            int dy = siguiente.Y - Celda.Y;
            if (dy > 0) DireccionActual = DireccionPersonaje.Abajo;
            else if (dy < 0) DireccionActual = DireccionPersonaje.Arriba;
            else if (dx > 0) DireccionActual = DireccionPersonaje.Derecha;
            else if (dx < 0) DireccionActual = DireccionPersonaje.Izquierda;
        }

        private bool AvanzarHacia(Point celda, float delta)
        {
            Vector2 objetivo = new Vector2(celda.X * _tamanoCelda, celda.Y * _tamanoCelda);
            Vector2 diff = objetivo - Posicion;
            float distancia = diff.Length();
            float paso = VelocidadActual * delta;

            if (distancia <= paso)
            {
                Posicion = objetivo;
                return true;
            }

            Posicion += diff / distancia * paso;
            return false;
        }

        private static int DistanciaManhattan(Point a, Point b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
        private Rectangle RectCelda(Point c) => new Rectangle(c.X * _tamanoCelda, c.Y * _tamanoCelda, _tamanoCelda, _tamanoCelda);
        private static bool DentroDelMapa(Point c) => c.X >= 0 && c.X < Game1.ColumnasMapa && c.Y >= 0 && c.Y < Game1.FilasMapa;

        private bool BombaBloquea(Point c, List<Bomba> bombas)
        {
            for (int i = 0; i < bombas.Count; i++)
                if (bombas[i].Celda.X == c.X && bombas[i].Celda.Y == c.Y && !bombas[i].EsTraspasablePara(this)) return true;
            return false;
        }

        private bool EsTransitable(Point c, int[,] mapa, List<Bomba> bombas) =>
            DentroDelMapa(c) && mapa[c.Y, c.X] == 0 && !BombaBloquea(c, bombas);

        private bool BuscarRutaBFS(Point inicio, Point destino, int[,] mapa, List<Bomba> bombas)
        {
            if (inicio.X == destino.X && inicio.Y == destino.Y) return false;
            Array.Clear(PathBuffer.Visited, 0, PathBuffer.Visited.Length);
            int head = 0, tail = 0;
            PathBuffer.Queue[tail++] = inicio;
            PathBuffer.Visited[inicio.Y, inicio.X] = true;

            while (head < tail)
            {
                Point actual = PathBuffer.Queue[head++];
                if (actual.X == destino.X && actual.Y == destino.Y)
                {
                    ReconstruirRuta(inicio, destino);
                    return PathBuffer.Resultado.Count > 0;
                }

                for (int d = 0; d < Direcciones.Length; d++)
                {
                    Point v = new Point(actual.X + Direcciones[d].X, actual.Y + Direcciones[d].Y);
                    if (EsTransitable(v, mapa, bombas) && Game1.MapaPeligro[v.Y, v.X] == 0 && !PathBuffer.Visited[v.Y, v.X])
                    {
                        PathBuffer.Visited[v.Y, v.X] = true;
                        PathBuffer.Prev[v.Y, v.X] = actual;
                        PathBuffer.Queue[tail++] = v;
                    }
                }
            }
            return false;
        }

        private bool BuscarRutaDijkstra(Point inicio, Point destino, int[,] mapa, List<Bomba> bombas)
        {
            if (inicio.X == destino.X && inicio.Y == destino.Y) return false;
            int filas = Game1.FilasMapa;
            int columnas = Game1.ColumnasMapa;

            for (int f = 0; f < filas; f++)
                for (int c = 0; c < columnas; c++)
                {
                    PathBuffer.Dist[f, c] = int.MaxValue;
                    PathBuffer.Visited[f, c] = false;
                }

            PathBuffer.Dist[inicio.Y, inicio.X] = 0;

            while (true)
            {
                int mejorX = -1, mejorY = -1;
                int menor = int.MaxValue;

                for (int f = 0; f < filas; f++)
                {
                    for (int c = 0; c < columnas; c++)
                    {
                        if (!PathBuffer.Visited[f, c] && PathBuffer.Dist[f, c] < menor)
                        {
                            menor = PathBuffer.Dist[f, c];
                            mejorX = c;
                            mejorY = f;
                        }
                    }
                }

                if (mejorX < 0) return false;
                PathBuffer.Visited[mejorY, mejorX] = true;

                if (mejorX == destino.X && mejorY == destino.Y)
                {
                    ReconstruirRuta(inicio, destino);
                    return PathBuffer.Resultado.Count > 0;
                }

                for (int d = 0; d < Direcciones.Length; d++)
                {
                    int vx = mejorX + Direcciones[d].X;
                    int vy = mejorY + Direcciones[d].Y;

                    if (vx < 0 || vx >= columnas || vy < 0 || vy >= filas || PathBuffer.Visited[vy, vx]) continue;
                    if (mapa[vy, vx] == 1) continue;

                    int costo = mapa[vy, vx] == 2 ? 6 : 1;
                    if (BombaBloquea(new Point(vx, vy), bombas)) costo += 10;
                    if (Game1.MapaPeligro[vy, vx] > 0) costo += 5;

                    int nuevaDist = menor + costo;
                    if (nuevaDist < PathBuffer.Dist[vy, vx])
                    {
                        PathBuffer.Dist[vy, vx] = nuevaDist;
                        PathBuffer.Prev[vy, vx] = new Point(mejorX, mejorY);
                    }
                }
            }
        }

        private static void ReconstruirRuta(Point inicio, Point fin)
        {
            PathBuffer.Resultado.Clear();
            if (inicio.X == fin.X && inicio.Y == fin.Y) return;

            Point actual = fin;
            int maxPasos = Game1.FilasMapa * Game1.ColumnasMapa;
            int pasos = 0;
            while ((actual.X != inicio.X || actual.Y != inicio.Y) && pasos < maxPasos)
            {
                PathBuffer.Resultado.Add(actual);
                actual = PathBuffer.Prev[actual.Y, actual.X];
                pasos++;
            }
            PathBuffer.Resultado.Reverse();
        }
    }

    // ==========================================
    // FUENTE PIXEL EMBEBIDA (ZERO GC)
    // ==========================================
    public static class TextoPixel
    {
        private static readonly Dictionary<char, byte[]> Glifos = new Dictionary<char, byte[]>
        {
            {'A', new byte[]{2,5,7,5,5}}, {'B', new byte[]{6,5,6,5,6}}, {'C', new byte[]{3,4,4,4,3}},
            {'D', new byte[]{6,5,5,5,6}}, {'E', new byte[]{7,4,6,4,7}}, {'F', new byte[]{7,4,6,4,4}},
            {'G', new byte[]{3,4,5,5,3}}, {'H', new byte[]{5,5,7,5,5}}, {'I', new byte[]{7,2,2,2,7}},
            {'J', new byte[]{1,1,1,5,2}}, {'K', new byte[]{5,5,6,5,5}}, {'L', new byte[]{4,4,4,4,7}},
            {'M', new byte[]{5,7,7,5,5}}, {'N', new byte[]{6,5,5,5,5}}, {'O', new byte[]{2,5,5,5,2}},
            {'P', new byte[]{6,5,6,4,4}}, {'Q', new byte[]{2,5,5,6,3}}, {'R', new byte[]{6,5,6,5,5}},
            {'S', new byte[]{3,4,2,1,6}}, {'T', new byte[]{7,2,2,2,2}}, {'U', new byte[]{5,5,5,5,7}},
            {'V', new byte[]{5,5,5,5,2}}, {'W', new byte[]{5,5,7,7,5}}, {'X', new byte[]{5,5,2,5,5}},
            {'Y', new byte[]{5,5,2,2,2}}, {'Z', new byte[]{7,1,2,4,7}},
            {'0', new byte[]{7,5,5,5,7}}, {'1', new byte[]{2,6,2,2,7}}, {'2', new byte[]{6,1,2,4,7}},
            {'3', new byte[]{6,1,2,1,6}}, {'4', new byte[]{5,5,7,1,1}}, {'5', new byte[]{7,4,6,1,6}},
            {'6', new byte[]{3,4,7,5,7}}, {'7', new byte[]{7,1,2,2,2}}, {'8', new byte[]{7,5,7,5,7}},
            {'9', new byte[]{7,5,7,1,6}},
            {' ', new byte[]{0,0,0,0,0}}, {':', new byte[]{0,2,0,2,0}}, {'!', new byte[]{2,2,2,0,2}},
            {'.', new byte[]{0,0,0,0,2}}, {',', new byte[]{0,0,0,2,4}}, {'-', new byte[]{0,0,7,0,0}},
            {'+', new byte[]{0,2,7,2,0}}, {'/', new byte[]{1,1,2,4,4}}, {'(', new byte[]{1,2,2,2,1}},
            {')', new byte[]{4,2,2,2,4}}, {'[', new byte[]{3,2,2,2,3}}, {']', new byte[]{6,2,2,2,6}},
            {'?', new byte[]{6,1,2,0,2}}
        };

        public static void Dibujar(SpriteBatch sb, string texto, Vector2 pos, Color color, int escala)
        {
            float x = pos.X;
            float y = pos.Y;

            for (int i = 0; i < texto.Length; i++)
            {
                char original = texto[i];
                if (original == '\n')
                {
                    x = pos.X;
                    y += 7 * escala;
                    continue;
                }

                char ch = Normalizar(original);
                if (!Glifos.TryGetValue(ch, out byte[] filas)) filas = Glifos['?'];

                for (int f = 0; f < 5; f++)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        if ((filas[f] & (4 >> c)) != 0)
                        {
                            sb.Draw(Game1.PixelBlanco,
                                new Rectangle((int)x + c * escala, (int)y + f * escala, escala, escala),
                                color);
                        }
                    }
                }
                x += 4 * escala;
            }
        }

        public static Vector2 Medir(string texto, int escala)
        {
            if (string.IsNullOrEmpty(texto)) return Vector2.Zero;

            int maxLen = 0;
            int curLen = 0;
            int lineas = 1;

            for (int i = 0; i < texto.Length; i++)
            {
                if (texto[i] == '\n')
                {
                    lineas++;
                    if (curLen > maxLen) maxLen = curLen;
                    curLen = 0;
                }
                else curLen++;
            }
            if (curLen > maxLen) maxLen = curLen;

            return new Vector2(Math.Max(0, maxLen * 4 * escala - escala), lineas * 7 * escala - 2 * escala);
        }

        private static char Normalizar(char c)
        {
            c = char.ToUpperInvariant(c);
            return c switch
            {
                'Á' or 'À' or 'Ä' => 'A',
                'É' or 'È' or 'Ë' => 'E',
                'Í' or 'Ì' or 'Ï' => 'I',
                'Ó' or 'Ò' or 'Ö' => 'O',
                'Ú' or 'Ù' or 'Ü' => 'U',
                'Ñ' => 'N',
                _ => c
            };
        }
    }
}