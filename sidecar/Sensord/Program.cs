using System.Text.Json;
using Sensord;

// Compute Accountability sensor daemon ("sensord").
// Polls hardware once per second and writes a single JSON line per tick to stdout,
// which the Tauri host reads and forwards to the UI. Diagnostics go to stderr so
// they never corrupt the stdout data stream.

var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never,
};

ISensorProvider provider;
try
{
    provider = new WindowsLhmProvider();
}
catch (Exception ex)
{
    Console.Error.WriteLine($"sensord: failed to initialize sensor provider: {ex}");
    return 1;
}

// Exit promptly if the parent process goes away: when the host closes our stdin
// pipe, the read returns 0 (EOF) and we terminate so no orphan process lingers.
_ = Task.Run(() =>
{
    try
    {
        using Stream stdin = Console.OpenStandardInput();
        var buffer = new byte[16];
        while (stdin.Read(buffer, 0, buffer.Length) > 0)
        {
            // Ignore any input; we only care about EOF.
        }
    }
    catch
    {
        // Treat any stdin failure as a signal to shut down.
    }

    Environment.Exit(0);
});

using (provider)
{
    while (true)
    {
        try
        {
            Snapshot snapshot = provider.Read();
            string line = JsonSerializer.Serialize(snapshot, jsonOptions);
            Console.Out.WriteLine(line);
            Console.Out.Flush();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"sensord: poll error: {ex.Message}");
        }

        Thread.Sleep(1000);
    }
}
