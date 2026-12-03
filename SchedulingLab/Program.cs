using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
try
{
    var task = SchedulingTask.Load(Path.Combine(AppContext.BaseDirectory, "TIMETABLE.md"));
    var verifier = new ScheduleVerifier(task);

    if (args is ["prompt"])
    {
        Console.WriteLine(task.Prompt);
        return 0;
    }

    if (args is ["check"])
    {
        var reference = JsonSerializer.Serialize(task.Reference);
        var cases = new (string Name, string Output, bool Expected)[]
        {
            ("Lịch có xung đột", JsonSerializer.Serialize(task.Input), false),
            ("Lịch tham chiếu", reference, true),
            ("Lịch tham chiếu đảo thứ tự dòng", JsonSerializer.Serialize(task.Reference.Reverse()), true),
            ("Thiếu một lớp", JsonSerializer.Serialize(task.Reference.Skip(1)), false),
            ("Đổi giờ học", reference.Replace("08:00", "08:01"), false),
            ("Dùng phòng lạ", reference.Replace("H210", "H999"), false),
            ("Lặp khóa class trong JSON", reference.Replace("\"class\":\"L2A\"", "\"class\":\"L2A\",\"class\":\"L2A\""), false),
            ("Hai đáp án ghép lại", reference + reference, false),
            ("Lịch hết xung đột nhưng đổi nhiều phòng", reference.Replace("H209", "TMP").Replace("H210", "H209").Replace("TMP", "H210"), false)
        };
        var allAsExpected = true;
        foreach (var test in cases)
        {
            var verdict = verifier.Verify(test.Output);
            Console.WriteLine($"{test.Name}: {verdict}");
            allAsExpected &= verdict.Passed == test.Expected;
        }
        return allAsExpected ? 0 : 1;
    }

    if (args is ["verify", var path])
        return PrintVerdict(verifier.Verify(await File.ReadAllTextAsync(path)));

    var batch = args is ["batch", _, _];
    if (!batch && args is not (["run"] or []))
    {
        Console.Error.WriteLine("Cách dùng: SchedulingLab [run | prompt | check | verify <file.json> | batch <folder> <attempts-per-task>]");
        return 2;
    }

    var config = JsonSerializer.Deserialize<LlamaSettings>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")))
        ?? throw new InvalidDataException("appsettings.json không có cấu hình.");
    using var cancellation = new CancellationTokenSource();
    Console.CancelKeyPress += (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellation.Cancel();
    };

    if (batch)
    {
        if (!int.TryParse(args[2], out var attempts) || attempts < 1)
            throw new ArgumentException("Số lượt mỗi task phải là số nguyên dương.");
        return await DatasetBatch.RunAsync(task, config, args[1], attempts, cancellation.Token);
    }

    var response = await LlamaServer.CompleteAsync(config, task.Prompt, cancellation.Token);
    Console.WriteLine(response);
    return PrintVerdict(verifier.Verify(response));
}
catch (Exception error)
{
    Console.Error.WriteLine($"Lỗi: {error.Message}");
    return 2;
}

static int PrintVerdict(Verdict verdict)
{
    Console.WriteLine(verdict);
    return verdict.Passed ? 0 : 1;
}
