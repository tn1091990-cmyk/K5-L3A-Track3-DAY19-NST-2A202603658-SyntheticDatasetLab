using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;

record LlamaSettings(
    string ExecutablePath, string ModelPath, string BaseUrl, string ModelAlias,
    bool StartServer, int StartupTimeoutSeconds, int RequestTimeoutSeconds,
    int ContextSize, string GpuLayers, string Reasoning, int MaxTokens);

static class LlamaServer
{
    public static Task<string> CompleteAsync(
        LlamaSettings settings, string prompt, CancellationToken cancellation) =>
        WithSessionAsync(settings, client => RequestAsync(client, settings, prompt, null, cancellation), cancellation);

    public static async Task<T> WithSessionAsync<T>(
        LlamaSettings settings, Func<HttpClient, Task<T>> action, CancellationToken cancellation)
    {
        var address = new Uri(settings.BaseUrl);
        if (!address.IsLoopback)
            throw new InvalidDataException("BaseUrl phải trỏ đến llama.cpp trên máy này.");

        using var client = new HttpClient { BaseAddress = address, Timeout = Timeout.InfiniteTimeSpan };
        using var server = settings.StartServer ? Start(settings, address) : null;
        try
        {
            using var startup = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            startup.CancelAfter(TimeSpan.FromSeconds(settings.StartupTimeoutSeconds));
            try
            {
                await WaitUntilReadyAsync(client, server, startup.Token);
            }
            catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
            {
                throw new TimeoutException($"llama.cpp chưa sẵn sàng tại {address}.");
            }

            return await action(client);
        }
        finally
        {
            if (server is { HasExited: false })
            {
                server.Kill();
                await server.WaitForExitAsync();
            }
        }
    }

    public static async Task<string> RequestAsync(HttpClient client, LlamaSettings settings,
        string prompt, int? seed, CancellationToken cancellation)
    {
        var payload = new
        {
            model = settings.ModelAlias,
            messages = new[] { new { role = "user", content = prompt } },
            max_tokens = settings.MaxTokens,
            temperature = 0.4,
            seed = seed ?? -1,
            stream = false
        };

        using var request = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        request.CancelAfter(TimeSpan.FromSeconds(settings.RequestTimeoutSeconds));
        Console.Error.WriteLine("Đang chờ phản hồi từ mô hình...");
        try
        {
            using var response = await client.PostAsJsonAsync("v1/chat/completions", payload, request.Token);
            var body = await response.Content.ReadAsStringAsync(request.Token);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"llama.cpp trả về HTTP {(int)response.StatusCode}: {body}");

            using var completion = JsonDocument.Parse(body);
            return completion.RootElement.GetProperty("choices")[0].GetProperty("message")
                .GetProperty("content").GetString() ?? string.Empty;
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new TimeoutException("Quá thời gian chờ phản hồi từ mô hình.");
        }
    }

    private static Process Start(LlamaSettings settings, Uri address)
    {
        if (!File.Exists(settings.ExecutablePath))
            throw new FileNotFoundException($"Không tìm thấy llama-server: {settings.ExecutablePath}");
        if (!File.Exists(settings.ModelPath))
            throw new FileNotFoundException($"Không tìm thấy mô hình: {settings.ModelPath}");

        using var probe = new TcpClient();
        try
        {
            probe.Connect(address.Host, address.Port);
        }
        catch (SocketException error) when (error.SocketErrorCode == SocketError.ConnectionRefused)
        {
            return Launch(settings, address);
        }

        throw new InvalidOperationException(
            $"Cổng {address.Port} đang được sử dụng. Đổi cổng hoặc đặt StartServer thành false nếu llama.cpp đã chạy.");
    }

    private static Process Launch(LlamaSettings settings, Uri address)
    {
        var command = new ProcessStartInfo(settings.ExecutablePath)
        {
            WorkingDirectory = Path.GetDirectoryName(settings.ExecutablePath)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        string[] arguments =
        [
            "--model", settings.ModelPath, "--alias", settings.ModelAlias,
            "--host", address.Host, "--port", address.Port.ToString(CultureInfo.InvariantCulture),
            "--ctx-size", settings.ContextSize.ToString(CultureInfo.InvariantCulture),
            "--n-gpu-layers", settings.GpuLayers, "--reasoning", settings.Reasoning, "--parallel", "3"
        ];
        foreach (var argument in arguments)
            command.ArgumentList.Add(argument);

        Console.Error.WriteLine($"Đang khởi động llama.cpp tại {address}...");
        var process = new Process { StartInfo = command };
        process.OutputDataReceived += (_, entry) => { if (entry.Data is { } line) Console.Error.WriteLine(line); };
        process.ErrorDataReceived += (_, entry) => { if (entry.Data is { } line) Console.Error.WriteLine(line); };
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private static async Task WaitUntilReadyAsync(HttpClient client, Process? server, CancellationToken cancellation)
    {
        while (true)
        {
            if (server is { HasExited: true })
                throw new InvalidOperationException($"llama-server đã dừng với mã {server.ExitCode}.");

            try
            {
                using var health = await client.GetAsync("health", cancellation);
                if (health.IsSuccessStatusCode)
                    return;
            }
            catch (HttpRequestException)
            {
                // During startup there may be no listener yet.
            }

            await Task.Delay(TimeSpan.FromSeconds(1), cancellation);
        }
    }
}
