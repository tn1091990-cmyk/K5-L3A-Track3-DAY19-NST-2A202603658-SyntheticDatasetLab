# Lab 19 · Sửa xung đột phòng học

Môi trường C# tạo tám bài toán từ thời khóa biểu giả lập cho bốn lớp, hai phòng và bốn khung giờ. Mô hình nhận lịch có xung đột và trả về lịch JSON sau khi đổi phòng đúng một buổi, giữ nguyên giờ học. Trước khi gọi mô hình, chương trình kiểm tra rằng mỗi lịch đầu vào bị từ chối và có một lịch tham chiếu hợp lệ.

## Verifier

Verifier kiểm tra định dạng JSON, mỗi lớp xuất hiện đúng một lần, giờ của từng lớp giữ nguyên, phòng thuộc H209/H210, đúng một buổi đổi phòng và không có hai buổi giao nhau trong cùng phòng. Hai buổi có thể nối tiếp tại cùng một mốc giờ. Mô hình chỉ nhận đề bài và lịch cần sửa.

Lệnh `check` chạy chín ca. Hai lịch đúng được chấp nhận, kể cả khi đổi thứ tự dòng. Bảy ca sai bị từ chối, gồm lịch còn xung đột, thiếu lớp, đổi giờ, phòng lạ, khóa JSON lặp, ghép hai đáp án và đổi nhiều phòng dù lịch đã hết xung đột.

## Sinh và lọc dữ liệu

- Chạy ngày **03/12/2026** bằng **Gemma 4 E4B IT Q8_0**, llama.cpp **b12175 Vulkan** trên Windows. Nhiệt độ 0,4, tối đa 3.072 token mỗi lượt, context 12.288 token, ba slot, seed 1901–1916.
- **16 lượt trên 8 bài toán: 16 PASS, 0 FAIL, 0 lỗi máy chủ. Loại 8 bản trùng và giữ 8 mẫu.**
- [data/attempts.jsonl](data/attempts.jsonl) lưu đề, phản hồi gốc, seed và lý do chấm. [data/dataset.jsonl](data/dataset.jsonl) lưu cặp hội thoại đã qua verifier. Đáp án được sắp xếp theo mã lớp rồi loại trùng trong từng task.
- Kiểm tra độc lập lại toàn bộ mẫu giữ và đối chiếu thủ công ba mẫu đầu. Ví dụ `repair-01` chỉ chuyển L2B từ H209 sang H210, giải quyết hai cặp trùng giờ.
- Chạy thử ban đầu với context 4.096 token có 15 lỗi máy chủ và một PASS. Toàn bộ lượt thử cấu hình đó được tách khỏi số liệu và dataset của lần chạy chính. [Nhật ký chạy thử](data-initial/attempts.jsonl).

## Chạy lại

Cần .NET 10 SDK và llama.cpp. Sửa đường dẫn chương trình và tệp GGUF trong [appsettings.json](SchedulingLab/appsettings.json) nếu chạy trên máy khác. Trong thư mục chứa README, chạy:

```powershell
dotnet run --project SchedulingLab -- check
dotnet run --project SchedulingLab -- batch data-repro 2
Get-Content data/attempts.jsonl -Encoding UTF8 | ForEach-Object { ConvertFrom-Json $_ } | Group-Object status
(Get-Content data/dataset.jsonl -Encoding UTF8 | Measure-Object -Line).Lines
```

**Giới hạn**. Các bài toán chỉ thay đổi cách gán lớp và phòng trên một bộ bốn khung giờ, với một lần đổi phòng. Dataset nhỏ và chưa có tập đánh giá độc lập. Mô hình được dùng để sinh câu trả lời. Codex hỗ trợ viết mã, kiểm thử và soạn tài liệu.
