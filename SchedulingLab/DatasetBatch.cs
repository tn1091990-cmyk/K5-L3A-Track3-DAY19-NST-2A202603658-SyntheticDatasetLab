using System.Text.Encodings.Web;
using System.Text.Json;

static class DatasetBatch
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static async Task<int> RunAsync(SchedulingTask baseline, LlamaSettings settings,
        string directory, int attemptsPerTask, CancellationToken cancellation)
    {
        var tasks = CreateTasks(baseline);
        foreach (var task in tasks)
        {
            var verifier = new ScheduleVerifier(task);
            if (verifier.Verify(JsonSerializer.Serialize(task.Input)).Passed ||
                !verifier.Verify(JsonSerializer.Serialize(task.Reference)).Passed)
                throw new InvalidDataException("Task phải có xung đột và có lời giải tham chiếu hợp lệ.");
        }

        Directory.CreateDirectory(directory);
        var rawPath = Path.Combine(directory, "attempts.jsonl");
        var filteredPath = Path.Combine(directory, "dataset.jsonl");
        if (File.Exists(rawPath) || File.Exists(filteredPath))
            throw new IOException("Thư mục đã có kết quả. Hãy dùng thư mục khác.");

        await using var raw = new StreamWriter(new FileStream(rawPath, FileMode.CreateNew)) { AutoFlush = true };
        await using var filtered = new StreamWriter(new FileStream(filteredPath, FileMode.CreateNew)) { AutoFlush = true };
        var seen = new HashSet<(string TaskId, string Answer)>();
        var jobs = tasks.SelectMany((task, index) => Enumerable.Range(1, attemptsPerTask)
            .Select(attempt => (Task: task, TaskId: $"repair-{index + 1:D2}", Attempt: attempt,
                Seed: 1900 + index * attemptsPerTask + attempt)));
        var total = 0;
        var passed = 0;
        var errors = 0;

        return await LlamaServer.WithSessionAsync(settings, async client =>
        {
            foreach (var group in jobs.Chunk(3))
            {
                var results = await Task.WhenAll(group.Select(async job =>
                {
                    try
                    {
                        var response = await LlamaServer.RequestAsync(
                            client, settings, job.Task.Prompt, job.Seed, cancellation);
                        var verdict = new ScheduleVerifier(job.Task).Verify(response);
                        return (Job: job, Response: response, Status: verdict.Passed ? "PASS" : "FAIL", verdict.Reason);
                    }
                    catch (Exception error) when (error is HttpRequestException or TimeoutException or JsonException)
                    {
                        return (Job: job, Response: "", Status: "ERROR", Reason: error.Message);
                    }
                }));

                foreach (var result in results)
                {
                    var job = result.Job;
                    await raw.WriteLineAsync(JsonSerializer.Serialize(new
                    {
                        job.TaskId, job.Attempt, job.Seed, model = settings.ModelAlias,
                        prompt = job.Task.Prompt, result.Response, result.Status, result.Reason
                    }, Json));
                    total++;
                    Console.WriteLine($"{job.TaskId}/{job.Attempt} {result.Status} · {result.Reason}");
                    if (result.Status == "ERROR")
                        errors++;
                    if (result.Status != "PASS")
                        continue;

                    passed++;
                    var lectures = JsonSerializer.Deserialize<Lecture[]>(result.Response)!
                        .OrderBy(lecture => lecture.Class, StringComparer.Ordinal);
                    var canonical = JsonSerializer.Serialize(lectures, Json);
                    if (seen.Add((job.TaskId, canonical)))
                    {
                        await filtered.WriteLineAsync(JsonSerializer.Serialize(new
                        {
                            job.TaskId, job.Attempt,
                            messages = new[]
                            {
                                new { role = "user", content = job.Task.Prompt },
                                new { role = "assistant", content = canonical }
                            }
                        }, Json));
                    }
                }
            }

            Console.WriteLine($"Tổng lượt: {total} · PASS: {passed} · FAIL: {total - passed - errors} · ERROR: {errors} · Giữ: {seen.Count}");
            return seen.Count == 0 || errors > 0 ? 1 : 0;
        }, cancellation);
    }

    private static SchedulingTask[] CreateTasks(SchedulingTask baseline)
    {
        var rows = baseline.Reference.OrderBy(lecture => lecture.Start, StringComparer.Ordinal).ToArray();
        var rooms = rows.Select(lecture => lecture.Room).Distinct().ToArray();
        var body = baseline.Prompt[..baseline.Prompt.IndexOf("\n|", StringComparison.Ordinal)];
        var variants = new List<SchedulingTask> { baseline };

        // Rotate class labels through the fixed slots and mirror the room assignments.
        for (int variant = 1; variant < 8; variant++)
        {
            var shift = variant % rows.Length;
            var swapRooms = variant >= rows.Length;
            var reference = rows.Select((lecture, index) => lecture with
            {
                Class = rows[(index + shift) % rows.Length].Class,
                Room = swapRooms ? rooms.Single(room => room != lecture.Room) : lecture.Room
            }).OrderBy(lecture => lecture.Class, StringComparer.Ordinal).ToArray();

            var conflictStart = swapRooms ? rows[2].Start : rows[1].Start;
            var input = reference.Select(lecture => lecture.Start == conflictStart
                ? lecture with { Room = rooms.Single(room => room != lecture.Room) }
                : lecture).ToArray();
            var table = string.Join("\n", input.Select(lecture =>
                $"| {lecture.Class} | {lecture.Room} | {lecture.Start} | {lecture.End} |"));
            variants.Add(new SchedulingTask(reference, input,
                $"{body}\n| Lớp | Phòng | Bắt đầu | Kết thúc |\n| --- | --- | --- | --- |\n{table}"));
        }

        return variants.ToArray();
    }
}
