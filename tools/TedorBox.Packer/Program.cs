using TedorBox.Pack;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: TedorBox.Packer <asset-directory> <output.pk>");
    return 2;
}

try
{
    PkArchive.PackDirectory(args[0], args[1]);
    Console.WriteLine($"Packed '{args[0]}' -> '{args[1]}'.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex);
    return 1;
}
