namespace TedorBox.Core;

public enum BlockId : byte
{
    Air,
    Grass,
    Dirt,
    Stone,
    Sand,
    Wood,
    Leaves,
    Water
}

public sealed class VoxelWorld
{
    public const int Width = 64;
    public const int Height = 32;
    public const int Depth = 64;
    private readonly BlockId[,,] _blocks = new BlockId[Width, Height, Depth];

    public VoxelWorld(int seed = 0x5442)
    {
        Generate(seed);
    }

    public BlockId Get(int x, int y, int z)
    {
        if ((uint)x >= Width || (uint)y >= Height || (uint)z >= Depth) return BlockId.Air;
        return _blocks[x, y, z];
    }

    public bool Set(int x, int y, int z, BlockId block)
    {
        if ((uint)x >= Width || (uint)y >= Height || (uint)z >= Depth || y == 0) return false;
        _blocks[x, y, z] = block;
        return true;
    }

    public bool IsSolid(int x, int y, int z)
    {
        BlockId block = Get(x, y, z);
        return block is not (BlockId.Air or BlockId.Water);
    }

    public int SurfaceY(int x, int z)
    {
        x = Math.Clamp(x, 0, Width - 1);
        z = Math.Clamp(z, 0, Depth - 1);
        for (int y = Height - 1; y >= 0; y--)
            if (IsSolid(x, y, z)) return y;
        return 0;
    }

    private void Generate(int seed)
    {
        var random = new Random(seed);
        for (int x = 0; x < Width; x++)
        for (int z = 0; z < Depth; z++)
        {
            double wave = Math.Sin((x + seed % 19) * 0.13) * 2.7 + Math.Cos((z - seed % 23) * 0.11) * 2.4;
            double ridge = Math.Sin((x + z) * 0.045) * 2.0;
            int surface = Math.Clamp(11 + (int)Math.Round(wave + ridge), 5, Height - 7);

            for (int y = 0; y <= surface; y++)
            {
                _blocks[x, y, z] = y == surface ? BlockId.Grass : y >= surface - 3 ? BlockId.Dirt : BlockId.Stone;
            }

            const int sea = 9;
            if (surface < sea)
            {
                _blocks[x, surface, z] = BlockId.Sand;
                for (int y = surface + 1; y <= sea; y++) _blocks[x, y, z] = BlockId.Water;
            }
        }

        for (int i = 0; i < 55; i++)
        {
            int x = random.Next(3, Width - 3);
            int z = random.Next(3, Depth - 3);
            int y = SurfaceY(x, z);
            if (Get(x, y, z) != BlockId.Grass || y < 10) continue;
            int trunk = random.Next(3, 6);
            for (int t = 1; t <= trunk && y + t < Height - 1; t++) _blocks[x, y + t, z] = BlockId.Wood;
            int crownY = y + trunk;
            for (int dx = -2; dx <= 2; dx++)
            for (int dz = -2; dz <= 2; dz++)
            for (int dy = -1; dy <= 2; dy++)
            {
                if (Math.Abs(dx) + Math.Abs(dz) + Math.Abs(dy) > 4) continue;
                int bx = x + dx, by = crownY + dy, bz = z + dz;
                if ((uint)bx < Width && (uint)by < Height && (uint)bz < Depth && _blocks[bx, by, bz] == BlockId.Air)
                    _blocks[bx, by, bz] = BlockId.Leaves;
            }
        }
    }
}
