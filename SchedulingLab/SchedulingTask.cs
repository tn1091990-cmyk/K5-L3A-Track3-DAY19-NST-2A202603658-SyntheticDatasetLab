using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

record Lecture(
    [property: JsonPropertyName("class"), JsonRequired] string Class,
    [property: JsonPropertyName("room"), JsonRequired] string Room,
    [property: JsonPropertyName("start"), JsonRequired] string Start,
    [property: JsonPropertyName("end"), JsonRequired] string End);

record SchedulingTask(Lecture[] Reference, Lecture[] Input, string Prompt)
{
    public static SchedulingTask Load(string path)
    {
        var sections = File.ReadAllText(path).ReplaceLineEndings("\n").Split("\n## ");
        var reference = sections.Single(section => section.StartsWith("Thời khóa biểu tham chiếu\n"));
        var rules = sections.Single(section => section.StartsWith("Quy tắc xếp lịch\n"));
        var task = sections.Single(section => section.StartsWith("Bài toán:"));
        return new(ReadTable(reference), ReadTable(task),
            rules[(rules.IndexOf('\n') + 1)..].Trim() + "\n\n" +
            task[(task.IndexOf('\n') + 1)..].Trim().Replace("> ", ""));
    }

    private static Lecture[] ReadTable(string section) => section.Split('\n')
        .Where(line => line.StartsWith('|'))
        .Skip(2)
        .Select(line =>
        {
            var cells = line.Trim('|').Split('|', StringSplitOptions.TrimEntries);
            if (cells.Length != 4)
                throw new InvalidDataException("Mỗi dòng thời khóa biểu phải có bốn cột.");
            return new Lecture(cells[0], cells[1], cells[2], cells[3]);
        })
        .ToArray();
}

record Verdict(bool Passed, string Reason)
{
    public override string ToString() => $"{(Passed ? "PASS" : "FAIL")} · {Reason}";
}

class ScheduleVerifier(SchedulingTask task)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false
    };

    public Verdict Verify(string output)
    {
        Lecture[]? lectures;
        try
        {
            lectures = JsonSerializer.Deserialize<Lecture[]>(output, JsonOptions);
        }
        catch (JsonException)
        {
            return new(false, "Cần một mảng JSON hợp lệ với các trường class, room, start và end.");
        }

        if (lectures is null || lectures.Any(lecture => lecture is null))
            return new(false, "Mỗi phần tử phải là một buổi học.");

        if (!lectures.Select(lecture => lecture.Class).Order(StringComparer.Ordinal)
                .SequenceEqual(task.Input.Select(lecture => lecture.Class).Order(StringComparer.Ordinal)))
            return new(false, "Mỗi lớp trong lịch đầu vào phải xuất hiện đúng một lần.");

        var rooms = task.Reference.Select(lecture => lecture.Room).ToHashSet();
        var original = task.Input.ToDictionary(lecture => lecture.Class);
        foreach (var lecture in lectures)
        {
            if (!rooms.Contains(lecture.Room))
                return new(false, $"Phòng không hợp lệ cho lớp {lecture.Class}.");

            var before = original[lecture.Class];
            if (lecture.Start != before.Start || lecture.End != before.End)
                return new(false, $"Giờ học của lớp {lecture.Class} phải được giữ nguyên.");
        }

        foreach (var room in lectures.GroupBy(lecture => lecture.Room))
        {
            var ordered = room.OrderBy(lecture => ParseTime(lecture.Start)).ToArray();
            for (int i = 1; i < ordered.Length; i++)
            {
                if (ParseTime(ordered[i].Start) < ParseTime(ordered[i - 1].End))
                    return new(false, $"Trùng phòng {room.Key}: {ordered[i - 1].Class} và {ordered[i].Class}.");
            }
        }

        if (lectures.Count(lecture => lecture.Room != original[lecture.Class].Room) != 1)
            return new(false, "Phải đổi phòng của đúng một buổi học.");

        return new(true, "Đã sửa xung đột và giữ nguyên giờ học của mọi lớp.");
    }

    private static TimeOnly ParseTime(string value) =>
        TimeOnly.ParseExact(value, "HH:mm", CultureInfo.InvariantCulture);
}
