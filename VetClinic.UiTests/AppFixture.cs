using System.Diagnostics;
using System.Net;

namespace VetClinic.UiTests;

public class AppFixture : IDisposable
{
    public const string BaseUrl = "http://localhost:5099";

    private readonly Process _process;
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"vetclinic-ui-{Guid.NewGuid():N}.db");

    public AppFixture()
    {
        var webProject = FindWebProject();
        var psi = new ProcessStartInfo("dotnet", $"run --project \"{webProject}\" --no-launch-profile --urls {BaseUrl}")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        psi.Environment["ConnectionStrings__Default"] = $"Data Source={_dbPath}";
        psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";

        _process = Process.Start(psi) ?? throw new InvalidOperationException("Не вдалося запустити застосунок");
        _process.OutputDataReceived += (_, _) => { };
        _process.ErrorDataReceived += (_, _) => { };
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        WaitUntilReady();
    }

    private static string FindWebProject()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "VetClinic.Web", "VetClinic.Web.csproj");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Не знайдено VetClinic.Web.csproj");
    }

    private void WaitUntilReady()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var deadline = DateTime.UtcNow.AddSeconds(90);
        while (DateTime.UtcNow < deadline)
        {
            if (_process.HasExited) throw new InvalidOperationException("Застосунок завершився під час запуску");
            try
            {
                if (http.GetAsync(BaseUrl).GetAwaiter().GetResult().StatusCode == HttpStatusCode.OK) return;
            }
            catch (Exception) {  }
            Thread.Sleep(500);
        }
        throw new TimeoutException("Застосунок не запустився за 90 секунд");
    }

    public void Dispose()
    {
        try { if (!_process.HasExited) _process.Kill(entireProcessTree: true); } catch (Exception) { }
        _process.Dispose();
        try { File.Delete(_dbPath); } catch (Exception) { }
    }
}
