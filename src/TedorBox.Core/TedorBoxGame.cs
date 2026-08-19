using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using TedorBox.Pack;

namespace TedorBox.Core;

public sealed class TedorBoxGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly VoxelWorld _world = new();
    private readonly Dictionary<int, Vector2> _touchPrevious = new();
    private readonly BlockId[] _palette = [BlockId.Grass, BlockId.Dirt, BlockId.Stone, BlockId.Sand, BlockId.Wood, BlockId.Leaves];
    private BasicEffect? _effect;
    private SpriteBatch? _spriteBatch;
    private Texture2D? _pixel;
    private Texture2D? _atlas;
    private VertexPositionColorTexture[] _vertices = [];
    private Vector3 _position;
    private Vector3 _velocity;
    private float _yaw;
    private float _pitch;
    private MouseState _lastMouse;
    private KeyboardState _lastKeyboard;
    private int _selected;

    public TedorBoxGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
            SynchronizeWithVerticalRetrace = true
        };
        Window.Title = "TedorBox";
        IsMouseVisible = false;
    }

    protected override void Initialize()
    {
        _position = new Vector3(VoxelWorld.Width / 2f, _world.SurfaceY(VoxelWorld.Width / 2, VoxelWorld.Depth / 2) + 1.05f, VoxelWorld.Depth / 2f);
        TouchPanel.EnabledGestures = GestureType.Tap | GestureType.DoubleTap;
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _effect = new BasicEffect(GraphicsDevice)
        {
            VertexColorEnabled = true,
            TextureEnabled = false,
            LightingEnabled = false,
            FogEnabled = true,
            FogStart = 36,
            FogEnd = 76,
            FogColor = new Vector3(0.53f, 0.72f, 0.92f)
        };
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
        TryLoadTextureAtlas();
        RebuildMesh();
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = Math.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 0.05f);
        KeyboardState keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape)) Exit();

        float forwardInput = Axis(keyboard, Keys.W, Keys.S);
        float rightInput = Axis(keyboard, Keys.D, Keys.A);
        HandleTouch(ref forwardInput, ref rightInput);
        HandleMouseLook();
        HandlePalette(keyboard);

        Vector3 flatForward = Vector3.Normalize(new Vector3(MathF.Sin(_yaw), 0, MathF.Cos(_yaw)));
        Vector3 flatRight = new(flatForward.Z, 0, -flatForward.X);
        Vector3 wish = flatForward * forwardInput + flatRight * rightInput;
        if (wish.LengthSquared() > 1) wish.Normalize();
        wish *= keyboard.IsKeyDown(Keys.LeftShift) ? 7.5f : 5f;

        bool grounded = !CanOccupy(_position + new Vector3(0, -0.06f, 0));
        if (grounded && keyboard.IsKeyDown(Keys.Space) && !_lastKeyboard.IsKeyDown(Keys.Space)) _velocity.Y = 8.2f;
        _velocity.Y -= 22f * dt;
        _velocity.X = wish.X;
        _velocity.Z = wish.Z;
        MoveWithCollisions(_velocity * dt);
        if (_position.Y < -8) Respawn();

        MouseState mouse = Mouse.GetState();
        if (mouse.LeftButton == ButtonState.Pressed && _lastMouse.LeftButton == ButtonState.Released) BreakBlock();
        if (mouse.RightButton == ButtonState.Pressed && _lastMouse.RightButton == ButtonState.Released) PlaceBlock();
        _lastMouse = mouse;
        _lastKeyboard = keyboard;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(135, 190, 235));
        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullNone;
        GraphicsDevice.SamplerStates[0] = SamplerState.PointClamp;

        if (_effect is not null && _vertices.Length > 0)
        {
            float aspect = Math.Max(0.01f, GraphicsDevice.Viewport.AspectRatio);
            _effect.View = Matrix.CreateLookAt(CameraPosition, CameraPosition + LookDirection, Vector3.Up);
            _effect.Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(70), aspect, 0.05f, 120f);
            _effect.World = Matrix.Identity;
            _effect.Texture = _atlas;
            _effect.TextureEnabled = _atlas is not null;
            foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, _vertices, 0, _vertices.Length / 3);
            }
        }

        DrawHud();
        base.Draw(gameTime);
    }

    private void HandleMouseLook()
    {
        if (OperatingSystem.IsAndroid() || !IsActive) return;
        int cx = Window.ClientBounds.Width / 2;
        int cy = Window.ClientBounds.Height / 2;
        MouseState mouse = Mouse.GetState();
        int dx = mouse.X - cx;
        int dy = mouse.Y - cy;
        if (Math.Abs(dx) < 500 && Math.Abs(dy) < 500)
        {
            _yaw -= dx * 0.0026f;
            _pitch -= dy * 0.0026f;
            _pitch = Math.Clamp(_pitch, -1.52f, 1.52f);
        }
        Mouse.SetPosition(cx, cy);
    }

    private void HandleTouch(ref float forward, ref float right)
    {
        int width = Math.Max(1, GraphicsDevice.Viewport.Width);
        int height = Math.Max(1, GraphicsDevice.Viewport.Height);
        var state = TouchPanel.GetState();
        var active = new HashSet<int>();
        foreach (TouchLocation touch in state)
        {
            active.Add(touch.Id);
            Vector2 pos = touch.Position;
            if (pos.X < width * 0.48f)
            {
                Vector2 center = new(width * 0.22f, height * 0.72f);
                Vector2 delta = (pos - center) / new Vector2(width * 0.18f, height * 0.18f);
                right += Math.Clamp(delta.X, -1f, 1f);
                forward += Math.Clamp(-delta.Y, -1f, 1f);
            }
            else if (_touchPrevious.TryGetValue(touch.Id, out Vector2 previous))
            {
                Vector2 delta = pos - previous;
                _yaw -= delta.X * 0.005f;
                _pitch -= delta.Y * 0.005f;
                _pitch = Math.Clamp(_pitch, -1.52f, 1.52f);
            }
            _touchPrevious[touch.Id] = pos;
        }
        foreach (int id in _touchPrevious.Keys.Where(id => !active.Contains(id)).ToArray()) _touchPrevious.Remove(id);

        while (TouchPanel.IsGestureAvailable)
        {
            GestureSample gesture = TouchPanel.ReadGesture();
            if (gesture.Position.X < width * 0.48f) continue;
            if (gesture.GestureType == GestureType.Tap) BreakBlock();
            else if (gesture.GestureType == GestureType.DoubleTap) PlaceBlock();
        }
    }

    private void HandlePalette(KeyboardState keyboard)
    {
        Keys[] keys = [Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6];
        for (int i = 0; i < keys.Length; i++) if (keyboard.IsKeyDown(keys[i])) _selected = i;
    }

    private void MoveWithCollisions(Vector3 delta)
    {
        Vector3 next = _position;
        next.X += delta.X;
        if (CanOccupy(next)) _position.X = next.X; else _velocity.X = 0;
        next = _position; next.Z += delta.Z;
        if (CanOccupy(next)) _position.Z = next.Z; else _velocity.Z = 0;
        next = _position; next.Y += delta.Y;
        if (CanOccupy(next)) _position.Y = next.Y; else _velocity.Y = 0;
    }

    private bool CanOccupy(Vector3 pos)
    {
        const float radius = 0.30f;
        const float height = 1.78f;
        int minX = (int)MathF.Floor(pos.X - radius), maxX = (int)MathF.Floor(pos.X + radius);
        int minY = (int)MathF.Floor(pos.Y), maxY = (int)MathF.Floor(pos.Y + height);
        int minZ = (int)MathF.Floor(pos.Z - radius), maxZ = (int)MathF.Floor(pos.Z + radius);
        for (int x = minX; x <= maxX; x++)
        for (int y = minY; y <= maxY; y++)
        for (int z = minZ; z <= maxZ; z++)
            if (_world.IsSolid(x, y, z)) return false;
        return true;
    }

    private void BreakBlock()
    {
        if (!Raycast(out Point3 hit, out _)) return;
        if (_world.Set(hit.X, hit.Y, hit.Z, BlockId.Air)) RebuildMesh();
    }

    private void PlaceBlock()
    {
        if (!Raycast(out _, out Point3 place)) return;
        if (_world.Set(place.X, place.Y, place.Z, _palette[_selected])) RebuildMesh();
    }

    private bool Raycast(out Point3 hit, out Point3 previous)
    {
        Vector3 origin = CameraPosition;
        Vector3 direction = LookDirection;
        previous = new Point3((int)MathF.Floor(origin.X), (int)MathF.Floor(origin.Y), (int)MathF.Floor(origin.Z));
        for (float d = 0; d <= 6f; d += 0.05f)
        {
            Vector3 p = origin + direction * d;
            var cell = new Point3((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y), (int)MathF.Floor(p.Z));
            if (cell != previous && _world.Get(cell.X, cell.Y, cell.Z) != BlockId.Air && _world.Get(cell.X, cell.Y, cell.Z) != BlockId.Water)
            {
                hit = cell;
                return true;
            }
            if (cell != previous) previous = cell;
        }
        hit = default;
        return false;
    }

    private Vector3 CameraPosition => _position + new Vector3(0, 1.62f, 0);
    private Vector3 LookDirection => Vector3.Normalize(new Vector3(MathF.Cos(_pitch) * MathF.Sin(_yaw), MathF.Sin(_pitch), MathF.Cos(_pitch) * MathF.Cos(_yaw)));

    private void Respawn()
    {
        int x = VoxelWorld.Width / 2, z = VoxelWorld.Depth / 2;
        _position = new Vector3(x + 0.5f, _world.SurfaceY(x, z) + 1.05f, z + 0.5f);
        _velocity = Vector3.Zero;
    }

    private void TryLoadTextureAtlas()
    {
        try
        {
            using Stream packStream = TitleContainer.OpenStream("TedorBox.pk");
            PkArchive pack = PkArchive.Load(packStream);
            byte[] zipBytes = pack.GetBytes("base/base-assets.zip");
            using var zipMemory = new MemoryStream(zipBytes, writable: false);
            using var zip = new ZipArchive(zipMemory, ZipArchiveMode.Read);
            ZipArchiveEntry? terrain = zip.Entries.FirstOrDefault(e => e.FullName.EndsWith("terrain.png", StringComparison.OrdinalIgnoreCase));
            if (terrain is null) return;
            using Stream image = terrain.Open();
            _atlas = Texture2D.FromStream(GraphicsDevice, image);
        }
        catch
        {
            _atlas = null;
        }
    }

    private void RebuildMesh()
    {
        var vertices = new List<VertexPositionColorTexture>(180_000);
        for (int x = 0; x < VoxelWorld.Width; x++)
        for (int y = 0; y < VoxelWorld.Height; y++)
        for (int z = 0; z < VoxelWorld.Depth; z++)
        {
            BlockId block = _world.Get(x, y, z);
            if (block == BlockId.Air) continue;
            for (int face = 0; face < Faces.Length; face++)
            {
                Point3 n = FaceNormals[face];
                if (_world.Get(x + n.X, y + n.Y, z + n.Z) != BlockId.Air) continue;
                AddFace(vertices, x, y, z, block, face);
            }
        }
        _vertices = vertices.ToArray();
    }

    private void AddFace(List<VertexPositionColorTexture> list, int x, int y, int z, BlockId block, int face)
    {
        Vector3[] corners = Faces[face];
        int tile = TileFor(block, face);
        const float tiles = 16f;
        float u0 = (tile % 16) / tiles, v0 = (tile / 16) / tiles;
        float u1 = u0 + 1f / tiles, v1 = v0 + 1f / tiles;
        Vector2[] uv = [new(u0, v1), new(u0, v0), new(u1, v0), new(u1, v1)];
        int[] order = [0, 1, 2, 0, 2, 3];
        Color color = _atlas is null ? BlockColor(block) : Color.White;
        Vector3 offset = new(x, y, z);
        foreach (int i in order) list.Add(new VertexPositionColorTexture(offset + corners[i], color, uv[i]));
    }

    private void DrawHud()
    {
        if (_spriteBatch is null || _pixel is null) return;
        int w = GraphicsDevice.Viewport.Width, h = GraphicsDevice.Viewport.Height;
        _spriteBatch.Begin();
        _spriteBatch.Draw(_pixel, new Rectangle(w / 2 - 8, h / 2, 17, 2), Color.White);
        _spriteBatch.Draw(_pixel, new Rectangle(w / 2, h / 2 - 8, 2, 17), Color.White);
        int total = _palette.Length * 34;
        int start = w / 2 - total / 2;
        for (int i = 0; i < _palette.Length; i++)
        {
            Rectangle rect = new(start + i * 34, h - 46, 30, 30);
            _spriteBatch.Draw(_pixel, rect, BlockColor(_palette[i]));
            if (i == _selected)
            {
                _spriteBatch.Draw(_pixel, new Rectangle(rect.X - 2, rect.Y - 2, rect.Width + 4, 2), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(rect.X - 2, rect.Bottom, rect.Width + 4, 2), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(rect.X - 2, rect.Y, 2, rect.Height), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(rect.Right, rect.Y, 2, rect.Height), Color.White);
            }
        }
        _spriteBatch.End();
    }

    private static float Axis(KeyboardState state, Keys positive, Keys negative) => (state.IsKeyDown(positive) ? 1f : 0f) - (state.IsKeyDown(negative) ? 1f : 0f);

    private static int TileFor(BlockId block, int face) => block switch
    {
        BlockId.Grass when face == 2 => 0,
        BlockId.Grass when face == 3 => 2,
        BlockId.Grass => 3,
        BlockId.Dirt => 2,
        BlockId.Stone => 1,
        BlockId.Sand => 18,
        BlockId.Wood when face is 2 or 3 => 21,
        BlockId.Wood => 20,
        BlockId.Leaves => 22,
        BlockId.Water => 14,
        _ => 0
    };

    private static Color BlockColor(BlockId block) => block switch
    {
        BlockId.Grass => new Color(92, 156, 67),
        BlockId.Dirt => new Color(128, 91, 57),
        BlockId.Stone => new Color(125, 125, 125),
        BlockId.Sand => new Color(218, 207, 146),
        BlockId.Wood => new Color(126, 92, 53),
        BlockId.Leaves => new Color(67, 132, 58),
        BlockId.Water => new Color(64, 116, 210),
        _ => Color.White
    };

    private static readonly Point3[] FaceNormals =
    [
        new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1)
    ];

    private static readonly Vector3[][] Faces =
    [
        [new(1,0,0), new(1,1,0), new(1,1,1), new(1,0,1)],
        [new(0,0,1), new(0,1,1), new(0,1,0), new(0,0,0)],
        [new(0,1,1), new(1,1,1), new(1,1,0), new(0,1,0)],
        [new(0,0,0), new(1,0,0), new(1,0,1), new(0,0,1)],
        [new(1,0,1), new(1,1,1), new(0,1,1), new(0,0,1)],
        [new(0,0,0), new(0,1,0), new(1,1,0), new(1,0,0)]
    ];

    private readonly record struct Point3(int X, int Y, int Z);
}
