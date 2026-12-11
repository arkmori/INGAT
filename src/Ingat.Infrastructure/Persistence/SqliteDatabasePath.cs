namespace Ingat.Infrastructure.Persistence;

public static class SqliteDatabasePath
{
    public static string GetPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var applicationDirectory = Path.Combine(localAppData, "INGAT");

        Directory.CreateDirectory(applicationDirectory);

        return Path.Combine(applicationDirectory, "ingat_data.db");
    }

    public static string GetConnectionString() => $"Data Source={GetPath()}";
}