# Team

LAB 19 · Dataset từ environment của bạn. Nhóm 1–3 người · 105 phút trong buổi · nộp 12:45–13:00.

Hai phần: **environment** (task + verifier) và **dataset** (sinh → chấm → lọc). Nộp ba thứ: code, dataset, README một trang. Cách chấm: [RUBRIC.md](RUBRIC.md).

## Thông tin nhóm

- Tên nhóm (`TenNhom`, không dấu, không khoảng trắng): `NST`
- Lớp: `L3A`
- Nơi nộp (repo, notebook hoặc thư mục; hình thức tự do, miễn người khác mở ra và hiểu được): https://github.com/tn1091990-cmyk/K5-L3A-Track3-DAY19-NST-2A202603658-SyntheticDatasetLab
- Task nhóm chọn: Xếp lịch học cho 4 lớp với 2 phòng và 4 time slot

## Thành viên

Họ tên đầy đủ và MSSV của mọi thành viên. Nhóm một người chỉ điền dòng 1; nhóm hai người để trống dòng 3.

Vai do nhóm tự chia theo hai phần của lab:

- **Environment:** task, `reset` / action / `step`, chỗ model làm việc.
- **Verifier:** code trả PASS hoặc FAIL kèm lý do, và một ca đã thử lừa verifier (kết quả, và cách vá nếu lách được).
- **Dataset và README:** số lượt sinh, số giữ, vài mẫu bị loại kèm lý do, giới hạn còn thiếu.

| STT | Họ và tên | MSSV | Vai |
| --: | --------- | ---- | --- |
|   1 | Nguyễn Sơn Tùng | 2A202603658 | All |
|   2 |           |      |     |
|   3 |           |      |     |

## Cá nhân

Mỗi thành viên tự viết một mục bên dưới (chép mẫu, đổi tiêu đề thành họ tên không dấu và MSSV, ví dụ `## NguyenVanAn-20241234`).

## Nguyễn Sơn Tùng-2A202603658

### Phần việc phụ trách

- Phần 1 — Chọn bài toán sửa xung đột phòng học, xác định bốn lớp, hai phòng và bốn khung giờ. Môi trường và verifier nằm trong `TIMETABLE.md`, `SchedulingLab/SchedulingTask.cs` và `SchedulingLab/Program.cs`.
- Phần 2 — Chạy Gemma qua llama.cpp để sinh, chấm và lọc dữ liệu. Mã chạy theo lô nằm trong `SchedulingLab/DatasetBatch.cs`. Kết quả nằm trong `data/attempts.jsonl` và `data/dataset.jsonl`.

### Đóng góp cụ thể

Mô hình nhận thời khóa biểu có xung đột và phải đổi phòng của đúng một buổi học. Verifier kiểm tra JSON, mỗi lớp xuất hiện đúng một lần, giờ học được giữ nguyên, phòng thuộc H209 hoặc H210 và không còn hai buổi học trùng giờ trong cùng phòng.

Một ca thử đưa vào lịch đã hết xung đột nhưng đổi phòng nhiều hơn một buổi. Verifier trả `FAIL` với lý do phải đổi phòng của đúng một buổi. Ca này bị chặn nên không cần vá. Tổng cộng có chín ca kiểm thử verifier cho kết quả như mong đợi.

Lần chạy chính sinh 16 câu trả lời trên 8 bài toán. Cả 16 câu trả lời đều `PASS`. Sau khi loại 8 bản trùng trong từng bài toán, dataset còn 8 mẫu. Lần chạy thử với context nhỏ hơn có 15 lỗi máy chủ và 1 `PASS`, được ghi riêng và không tính vào kết quả chính.

Có sử dụng Codex để hỗ trợ viết mã C#, chạy kiểm thử, sinh và kiểm tra dataset, và soạn README.

### Bằng chứng

- `TIMETABLE.md` chứa lịch tham chiếu và một đề bài mẫu.
- `data/attempts.jsonl` chứa phản hồi gốc và kết quả chấm của 16 lượt chính.
- `data/dataset.jsonl` chứa 8 mẫu sau lọc.
- `SUBMISSION.md` ghi cấu hình, kết quả và giới hạn. Trong ZIP, tệp này có tên `README.md`.

Chạy từ thư mục gốc để kiểm tra verifier và đếm lại số lượt sinh, số lượt giữ và số lượt loại:

```powershell
dotnet run --project SchedulingLab -- check

$attempts = @(Get-Content data/attempts.jsonl -Encoding UTF8 |
    ForEach-Object { ConvertFrom-Json $_ })
$kept = @(Get-Content data/dataset.jsonl -Encoding UTF8).Count
$attempts | Group-Object status | Select-Object Name, Count
"Sinh: $($attempts.Count), giữ: $kept, loại: $($attempts.Count - $kept)"
```

Chưa chạy huấn luyện mô hình và chưa đánh giá trên tập dữ liệu độc lập.